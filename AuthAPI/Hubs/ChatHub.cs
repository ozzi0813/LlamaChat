using Microsoft.AspNetCore.SignalR;
using AuthAPI.Models;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;
using AuthAPI.Services;

namespace AuthAPI.Hubs
{
    public class ChatHub : Hub
    {
        private readonly IMessageService _messageService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<ChatHub> _logger;

        public ChatHub(IMessageService messageService,
                       UserManager<ApplicationUser> userManager,
                       ILogger<ChatHub> logger)
        {
            _messageService = messageService;
            _userManager = userManager;
            _logger = logger;
        }

        private async Task<ApplicationUser?> GetCurrentUserAsync()
        {
            try
            {
                if (Context.User?.Identity?.IsAuthenticated == true)
                {
                    return await _userManager.GetUserAsync(Context.User);
                }
                _logger.LogWarning("GetCurrentUserAsync failed: User is not authenticated.");
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting current user in Hub");
                return null;
            }
        }

        public async Task SendMessage(int chatId, string content, List<string>? taggedLlamaIds = null)
        {
            var user = await GetCurrentUserAsync();
            if (user == null)
            {
                await Clients.Caller.SendAsync("ReceiveError", " ористувач не знайдений або не авторизований");
                return;
            }

            var result = await _messageService.SendTextMessageAsync(chatId, content, taggedLlamaIds, user.Id);

            if (!result.Success)
            {
                await Clients.Caller.SendAsync("ReceiveError", result.Message);
            }
        }

        public async Task DeleteMessage(int messageId, bool deleteForEveryone)
        {
            var user = await GetCurrentUserAsync();
            if (user == null)
            {
                await Clients.Caller.SendAsync("ReceiveError", " ористувач не знайдений або не авторизований");
                return;
            }

            var result = await _messageService.DeleteMessageAsync(messageId, deleteForEveryone, user.Id);

            if (!result.Success)
            {
                await Clients.Caller.SendAsync("ReceiveError", result.Message);
            }
        }

        public async Task JoinChat(int chatId)
        {
            try
            {
                var user = await GetCurrentUserAsync();
                if (user == null)
                {
                    _logger.LogWarning("User not found when trying to join chat {ChatId}", chatId);
                    return;
                }

                await Groups.AddToGroupAsync(Context.ConnectionId, $"chat_{chatId}");
                _logger.LogInformation("User {UserId} connection {ConnectionId} joined chat {ChatId}", user.Id, Context.ConnectionId, chatId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error joining chat {ChatId}", chatId);
            }
        }

        public async Task LeaveChat(int chatId)
        {
            try
            {
                var user = await GetCurrentUserAsync();
                if (user != null)
                {
                    await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"chat_{chatId}");
                    _logger.LogInformation("User {UserId} connection {ConnectionId} left chat {ChatId}", user.Id, Context.ConnectionId, chatId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error leaving chat {ChatId}", chatId);
            }
        }

        public async Task StartTyping(int chatId)
        {
            try
            {
                var user = await GetCurrentUserAsync();
                if (user != null)
                {
                    await Clients.OthersInGroup($"chat_{chatId}")
                        .SendAsync("UserTyping", new
                        {
                            userId = user.Id,
                            userName = $"{user.FirstName} {user.LastName}",
                            chatId = chatId
                        });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in StartTyping for chat {ChatId}", chatId);
            }
        }

        public async Task StopTyping(int chatId)
        {
            try
            {
                var user = await GetCurrentUserAsync();
                if (user != null)
                {
                    await Clients.OthersInGroup($"chat_{chatId}")
                        .SendAsync("UserStoppedTyping", new
                        {
                            userId = user.Id,
                            chatId = chatId
                        });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in StopTyping for chat {ChatId}", chatId);
            }
        }

        public override async Task OnConnectedAsync()
        {
            var user = await GetCurrentUserAsync();
            if (user != null)
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, $"user_{user.Id}");
                _logger.LogInformation("Client connected: {ConnectionId}, User: {UserId}", Context.ConnectionId, user.Id);
            }
            else
            {
                _logger.LogWarning("Client connected: {ConnectionId}, but user is not authenticated.", Context.ConnectionId);
            }
            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var user = await GetCurrentUserAsync();
            if (user != null)
            {
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"user_{user.Id}");
                _logger.LogInformation("Client disconnected: {ConnectionId}, User: {UserId}", Context.ConnectionId, user.Id);
            }
            else
            {
                _logger.LogWarning("Client disconnected: {ConnectionId}, user was not authenticated.", Context.ConnectionId);
            }
            await base.OnDisconnectedAsync(exception);
        }
    }
}