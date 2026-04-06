using AuthAPI.Data;
using AuthAPI.Hubs;
using AuthAPI.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace AuthAPI.Services
{
    public class MessageService : IMessageService
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IFileService _fileService;
        private readonly IHubContext<ChatHub> _hubContext;
        private readonly ILogger<MessageService> _logger;

        public MessageService(ApplicationDbContext context,
                              UserManager<ApplicationUser> userManager,
                              IFileService fileService,
                              IHubContext<ChatHub> hubContext,
                              ILogger<MessageService> logger)
        {
            _context = context;
            _userManager = userManager;
            _fileService = fileService;
            _hubContext = hubContext;
            _logger = logger;
        }

        private async Task<bool> IsUserInChat(int chatId, string userId)
        {
            if (string.IsNullOrEmpty(userId)) return false;
            return await _context.ChatUsers.AnyAsync(cu => cu.ChatId == chatId && cu.UserId == userId);
        }

        public async Task<ApiResponse<List<ChatMessageResponse>>> GetChatMessagesAsync(int chatId, string currentUserId)
        {
            try
            {
                if (!await IsUserInChat(chatId, currentUserId))
                    return new ApiResponse<List<ChatMessageResponse>> { Success = false, Message = "Ви не є учасником цього чату" };

                var messages = await _context.ChatMessages
                    .Where(m => m.ChatId == chatId)
                    .Include(m => m.User)
                    .OrderBy(m => m.SentAt)
                    .ToListAsync();

                var response = new List<ChatMessageResponse>();
                foreach (var message in messages)
                {
                    response.Add(await MapMessageToResponse(message, currentUserId));
                }

                return new ApiResponse<List<ChatMessageResponse>> { Success = true, Data = response };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting messages for chat {ChatId}", chatId);
                return new ApiResponse<List<ChatMessageResponse>> { Success = false, Message = "Помилка сервера" };
            }
        }

        public async Task<ApiResponse<ChatMessageResponse>> SendTextMessageAsync(int chatId, string content, List<string>? taggedLlamaIds, string currentUserId)
        {
            try
            {
                if (!await IsUserInChat(chatId, currentUserId))
                    return new ApiResponse<ChatMessageResponse> { Success = false, Message = "Ви не є учасником цього чату" };

                var user = await _userManager.FindByIdAsync(currentUserId);
                if (user == null)
                    return new ApiResponse<ChatMessageResponse> { Success = false, Message = "Користувач не знайдений" };

                var (taggedUserIds, taggedUsersInfo) = await ProcessTags(taggedLlamaIds);

                var message = new ChatMessage
                {
                    ChatId = chatId,
                    UserId = currentUserId,
                    Content = content.Trim(),
                    SentAt = DateTime.UtcNow,
                    ImageUrl = null,
                    TaggedUsers = taggedUserIds != null ? JsonSerializer.Serialize(taggedUserIds) : null,
                    TaggedLlamaIds = taggedLlamaIds != null ? JsonSerializer.Serialize(taggedLlamaIds) : null
                };

                _context.ChatMessages.Add(message);
                await _context.SaveChangesAsync();
                await MarkMessagesAsReadAsync(chatId, currentUserId);

                await _context.Entry(message).Reference(m => m.User).LoadAsync();
                var messageResponse = await MapMessageToResponse(message, currentUserId, taggedUsersInfo);

                await _hubContext.Clients.Group($"chat_{chatId}").SendAsync("ReceiveMessage", messageResponse);
                await NotifyChatListUpdate(chatId);

                return new ApiResponse<ChatMessageResponse> { Success = true, Data = messageResponse };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending text message to chat {ChatId}", chatId);
                return new ApiResponse<ChatMessageResponse> { Success = false, Message = "Помилка сервера" };
            }
        }

        public async Task<ApiResponse<ChatMessageResponse>> SendImageMessageAsync(int chatId, IFormFile imageFile, string? caption, List<string>? taggedLlamaIds, string currentUserId)
        {
            try
            {
                if (!await IsUserInChat(chatId, currentUserId))
                    return new ApiResponse<ChatMessageResponse> { Success = false, Message = "Ви не є учасником цього чату" };

                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
                var saveResult = await _fileService.SaveFileAsync(imageFile, "chat-images", allowedExtensions, 15);
                if (!saveResult.Success || string.IsNullOrEmpty(saveResult.RelativePath))
                    return new ApiResponse<ChatMessageResponse> { Success = false, Message = saveResult.Message };

                var (taggedUserIds, taggedUsersInfo) = await ProcessTags(taggedLlamaIds);

                var message = new ChatMessage
                {
                    ChatId = chatId,
                    UserId = currentUserId,
                    Content = caption?.Trim() ?? string.Empty,
                    ImageUrl = saveResult.RelativePath,
                    SentAt = DateTime.UtcNow,
                    TaggedUsers = taggedUserIds != null ? JsonSerializer.Serialize(taggedUserIds) : null,
                    TaggedLlamaIds = taggedLlamaIds != null ? JsonSerializer.Serialize(taggedLlamaIds) : null
                };

                _context.ChatMessages.Add(message);
                await _context.SaveChangesAsync();
                await MarkMessagesAsReadAsync(chatId, currentUserId);

                await _context.Entry(message).Reference(m => m.User).LoadAsync();
                var messageResponse = await MapMessageToResponse(message, currentUserId, taggedUsersInfo);

                await _hubContext.Clients.Group($"chat_{chatId}").SendAsync("ReceiveMessage", messageResponse);
                await NotifyChatListUpdate(chatId);

                return new ApiResponse<ChatMessageResponse> { Success = true, Data = messageResponse };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending image message to chat {ChatId}", chatId);
                return new ApiResponse<ChatMessageResponse> { Success = false, Message = "Помилка сервера" };
            }
        }

        public async Task<ApiResponse<ChatMessageResponse>> DeleteMessageAsync(int messageId, bool deleteForEveryone, string currentUserId)
        {
            try
            {
                var message = await _context.ChatMessages
                    .Include(m => m.Chat).ThenInclude(c => c.ChatUsers)
                    .Include(m => m.User)
                    .FirstOrDefaultAsync(m => m.Id == messageId);

                if (message == null)
                    return new ApiResponse<ChatMessageResponse> { Success = false, Message = "Повідомлення не знайдено" };

                if (message.Chat.ChatUsers.All(cu => cu.UserId != currentUserId))
                    return new ApiResponse<ChatMessageResponse> { Success = false, Message = "Ви не є учасником цього чату" };

                bool isMessageOwner = message.UserId == currentUserId;

                if (deleteForEveryone)
                {
                    if (!isMessageOwner)
                        return new ApiResponse<ChatMessageResponse> { Success = false, Message = "Ви можете видаляти для всіх тільки свої повідомлення" };

                    message.IsDeleted = true;
                    message.DeletedForUsers = null;
                }
                else
                {
                    var deletedForUsers = new List<string>();
                    if (!string.IsNullOrEmpty(message.DeletedForUsers))
                    {
                        deletedForUsers = JsonSerializer.Deserialize<List<string>>(message.DeletedForUsers) ?? new List<string>();
                    }
                    if (!deletedForUsers.Contains(currentUserId))
                    {
                        deletedForUsers.Add(currentUserId);
                    }
                    message.DeletedForUsers = JsonSerializer.Serialize(deletedForUsers);
                }

                await _context.SaveChangesAsync();

                var messageResponse = await MapMessageToResponse(message, currentUserId);
                messageResponse.DeletedForMe = true;
                if (message.IsDeleted) messageResponse.Content = "Це повідомлення було видалено";

                if (deleteForEveryone)
                {
                    await _hubContext.Clients.Group($"chat_{message.ChatId}").SendAsync("MessageDeleted", messageResponse);
                }
                else
                {
                    await _hubContext.Clients.Group($"user_{currentUserId}").SendAsync("MessageDeleted", messageResponse);
                }
                await NotifyChatListUpdate(message.ChatId);

                return new ApiResponse<ChatMessageResponse> { Success = true, Message = "Повідомлення видалено", Data = messageResponse };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting message {MessageId}", messageId);
                return new ApiResponse<ChatMessageResponse> { Success = false, Message = "Помилка сервера" };
            }
        }

        public async Task<ApiResponse<object>> MarkMessagesAsReadAsync(int chatId, string currentUserId)
        {
            try
            {
                var chatUser = await _context.ChatUsers
                    .FirstOrDefaultAsync(cu => cu.ChatId == chatId && cu.UserId == currentUserId);

                if (chatUser != null)
                {
                    var lastMessageId = await _context.ChatMessages
                        .Where(m => m.ChatId == chatId)
                        .OrderByDescending(m => m.Id)
                        .Select(m => m.Id)
                        .FirstOrDefaultAsync();

                    if (lastMessageId > 0)
                    {
                        chatUser.LastReadMessageId = lastMessageId;
                        await _context.SaveChangesAsync();
                    }
                }
                return new ApiResponse<object> { Success = true, Message = "Повідомлення позначено як прочитані" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking messages as read for chat {ChatId}", chatId);
                return new ApiResponse<object> { Success = false, Message = "Помилка сервера" };
            }
        }

        public async Task<ApiResponse<List<UserSearchDto>>> SearchUsersForTaggingAsync(int chatId, string searchTerm, string currentUserId)
        {
            try
            {
                if (!await IsUserInChat(chatId, currentUserId))
                    return new ApiResponse<List<UserSearchDto>> { Success = false, Message = "Доступ заборонено" };

                if (string.IsNullOrWhiteSpace(searchTerm))
                    return new ApiResponse<List<UserSearchDto>> { Success = true, Data = new List<UserSearchDto>() };

                var users = await _context.ChatUsers
                    .Where(cu => cu.ChatId == chatId)
                    .Include(cu => cu.User)
                    .Where(cu =>
                        (cu.User.LlamaId != null && cu.User.LlamaId.Contains(searchTerm)) ||
                        (cu.User.FirstName != null && cu.User.FirstName.Contains(searchTerm)) ||
                        (cu.User.LastName != null && cu.User.LastName.Contains(searchTerm)) ||
                        (cu.User.Email != null && cu.User.Email.Contains(searchTerm))
                    )
                    .OrderBy(cu => cu.User.FirstName)
                    .ThenBy(cu => cu.User.LastName)
                    .Select(cu => new UserSearchDto
                    {
                        Id = cu.User.Id,
                        Email = cu.User.Email ?? string.Empty,
                        FirstName = cu.User.FirstName ?? string.Empty,
                        LastName = cu.User.LastName ?? string.Empty,
                        LlamaId = cu.User.LlamaId ?? string.Empty,
                        AvatarPath = cu.User.AvatarPath,
                        Bio = cu.User.Bio ?? string.Empty,
                        PhoneNumber = cu.User.PhoneNumber ?? string.Empty,
                        UserName = cu.User.UserName ?? string.Empty
                    })
                    .Take(10)
                    .ToListAsync();

                return new ApiResponse<List<UserSearchDto>> { Success = true, Data = users };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching users for tagging in chat {ChatId}", chatId);
                return new ApiResponse<List<UserSearchDto>> { Success = false, Message = "Помилка пошуку" };
            }
        }

        public async Task<ApiResponse<object>> CheckMessageStateAsync(int messageId, string currentUserId)
        {
            try
            {
                var message = await _context.ChatMessages
                    .FirstOrDefaultAsync(m => m.Id == messageId);

                if (message == null)
                    return new ApiResponse<object> { Success = false, Message = "Повідомлення не знайдено" };

                var stateInfo = new
                {
                    messageId = message.Id,
                    isDeleted = message.IsDeleted,
                    deletedForMe = !ShouldShowMessageForUser(message, currentUserId)
                };
                return new ApiResponse<object> { Success = true, Data = stateInfo };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking message state for {MessageId}", messageId);
                return new ApiResponse<object> { Success = false, Message = "Помилка сервера" };
            }
        }

        private async Task<(List<string>? UserIds, List<TaggedUserInfo>? UserInfo)> ProcessTags(List<string>? taggedLlamaIds)
        {
            if (taggedLlamaIds == null || !taggedLlamaIds.Any())
                return (null, null);

            var taggedUserIds = new List<string>();
            var taggedUsersInfo = new List<TaggedUserInfo>();

            foreach (var llamaId in taggedLlamaIds)
            {
                var user = await _userManager.Users.FirstOrDefaultAsync(u => u.LlamaId == llamaId);
                if (user != null)
                {
                    taggedUserIds.Add(user.Id);
                    taggedUsersInfo.Add(new TaggedUserInfo
                    {
                        UserId = user.Id,
                        LlamaId = user.LlamaId ?? string.Empty,
                        FirstName = user.FirstName ?? string.Empty,
                        LastName = user.LastName ?? string.Empty,
                        Email = user.Email ?? string.Empty
                    });
                }
            }
            return (taggedUserIds, taggedUsersInfo);
        }

        private async Task NotifyChatListUpdate(int chatId)
        {
            var chatUserIds = await _context.ChatUsers
                .Where(cu => cu.ChatId == chatId)
                .Select(cu => cu.UserId)
                .ToListAsync();

            foreach (var userId in chatUserIds)
            {
                await _hubContext.Clients.Group($"user_{userId}").SendAsync("UpdateChatList");
            }
        }

        private bool ShouldShowMessageForUser(ChatMessage message, string userId)
        {
            if (message.IsDeleted) return false;
            if (!string.IsNullOrEmpty(message.DeletedForUsers))
            {
                try
                {
                    var deletedFor = JsonSerializer.Deserialize<List<string>>(message.DeletedForUsers);
                    return deletedFor == null || !deletedFor.Contains(userId);
                }
                catch { return false; }
            }
            return true;
        }

        private async Task<ChatMessageResponse> MapMessageToResponse(ChatMessage message, string currentUserId, List<TaggedUserInfo>? taggedUsersInfo = null)
        {
            if (taggedUsersInfo == null)
            {
                var (ids, info) = await ProcessTags(JsonSerializer.Deserialize<List<string>>(message.TaggedLlamaIds ?? "[]"));
                taggedUsersInfo = info ?? new List<TaggedUserInfo>();
            }
            bool shouldShow = ShouldShowMessageForUser(message, currentUserId);

            return new ChatMessageResponse
            {
                Id = message.Id,
                Content = shouldShow ? message.Content : "Це повідомлення було видалено",
                ImageUrl = shouldShow ? message.ImageUrl : null,
                SentAt = message.SentAt,
                UserId = message.UserId,
                UserFirstName = message.User?.FirstName ?? string.Empty,
                UserLastName = message.User?.LastName ?? string.Empty,
                ChatId = message.ChatId,
                IsDeleted = message.IsDeleted,
                DeletedForMe = !shouldShow,
                TaggedUsersInfo = taggedUsersInfo,
                TaggedLlamaIds = JsonSerializer.Deserialize<List<string>>(message.TaggedLlamaIds ?? "[]") ?? new List<string>(),
                TaggedUsers = JsonSerializer.Deserialize<List<string>>(message.TaggedUsers ?? "[]") ?? new List<string>(),
            };
        }
    }
}