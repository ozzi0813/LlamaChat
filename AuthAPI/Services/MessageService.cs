using AuthAPI.Data;
using AuthAPI.Hubs;
using AuthAPI.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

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
                    .Include(m => m.Tags).ThenInclude(t => t.TaggedUser)
                    .Include(m => m.HiddenFor)
                    .OrderBy(m => m.SentAt)
                    .ToListAsync();

                var response = new List<ChatMessageResponse>();
                foreach (var message in messages)
                {
                    response.Add(MapMessageToResponse(message, currentUserId));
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

                var message = new ChatMessage
                {
                    ChatId = chatId,
                    UserId = currentUserId,
                    Content = content.Trim(),
                    SentAt = DateTime.UtcNow,
                    ImageUrl = null,
                    Tags = new List<MessageTag>()
                };

                if (taggedLlamaIds != null && taggedLlamaIds.Any())
                {
                    // Виправлено: додано перевірку u.LlamaId != null
                    var taggedUsers = await _userManager.Users
                        .Where(u => u.LlamaId != null && taggedLlamaIds.Contains(u.LlamaId))
                        .ToListAsync();

                    foreach (var tu in taggedUsers)
                    {
                        message.Tags.Add(new MessageTag { TaggedUserId = tu.Id });
                    }
                }

                _context.ChatMessages.Add(message);
                await _context.SaveChangesAsync();
                await MarkMessagesAsReadAsync(chatId, currentUserId);

                await _context.Entry(message).Reference(m => m.User).LoadAsync();
                foreach (var tag in message.Tags)
                {
                    await _context.Entry(tag).Reference(t => t.TaggedUser).LoadAsync();
                }

                var messageResponse = MapMessageToResponse(message, currentUserId);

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

                var message = new ChatMessage
                {
                    ChatId = chatId,
                    UserId = currentUserId,
                    Content = caption?.Trim() ?? string.Empty,
                    ImageUrl = saveResult.RelativePath,
                    SentAt = DateTime.UtcNow,
                    Tags = new List<MessageTag>()
                };

                if (taggedLlamaIds != null && taggedLlamaIds.Any())
                {
                    // Виправлено: додано перевірку u.LlamaId != null
                    var taggedUsers = await _userManager.Users
                        .Where(u => u.LlamaId != null && taggedLlamaIds.Contains(u.LlamaId))
                        .ToListAsync();

                    foreach (var tu in taggedUsers)
                    {
                        message.Tags.Add(new MessageTag { TaggedUserId = tu.Id });
                    }
                }

                _context.ChatMessages.Add(message);
                await _context.SaveChangesAsync();
                await MarkMessagesAsReadAsync(chatId, currentUserId);

                await _context.Entry(message).Reference(m => m.User).LoadAsync();
                foreach (var tag in message.Tags)
                {
                    await _context.Entry(tag).Reference(t => t.TaggedUser).LoadAsync();
                }

                var messageResponse = MapMessageToResponse(message, currentUserId);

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
                    .Include(m => m.Tags).ThenInclude(t => t.TaggedUser)
                    .Include(m => m.HiddenFor)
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

                    // Виправлено: використовуємо універсальний метод видалення
                    _context.RemoveRange(message.HiddenFor);
                }
                else
                {
                    if (!message.HiddenFor.Any(h => h.UserId == currentUserId))
                    {
                        message.HiddenFor.Add(new HiddenMessage { UserId = currentUserId, HiddenAt = DateTime.UtcNow });
                    }
                }

                await _context.SaveChangesAsync();

                var messageResponse = MapMessageToResponse(message, currentUserId);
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
                    .Include(m => m.HiddenFor)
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

            if (message.HiddenFor != null && message.HiddenFor.Any(h => h.UserId == userId))
            {
                return false;
            }
            return true;
        }

        private ChatMessageResponse MapMessageToResponse(ChatMessage message, string currentUserId)
        {
            bool shouldShow = ShouldShowMessageForUser(message, currentUserId);

            var taggedUsersInfo = new List<TaggedUserInfo>();
            var taggedLlamaIds = new List<string>();

            if (message.Tags != null)
            {
                foreach (var tag in message.Tags)
                {
                    if (tag.TaggedUser != null)
                    {
                        taggedLlamaIds.Add(tag.TaggedUser.LlamaId ?? string.Empty);
                        taggedUsersInfo.Add(new TaggedUserInfo
                        {
                            UserId = tag.TaggedUser.Id,
                            LlamaId = tag.TaggedUser.LlamaId ?? string.Empty,
                            FirstName = tag.TaggedUser.FirstName ?? string.Empty,
                            LastName = tag.TaggedUser.LastName ?? string.Empty,
                            Email = tag.TaggedUser.Email ?? string.Empty
                        });
                    }
                }
            }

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
                TaggedLlamaIds = taggedLlamaIds,
                TaggedUsers = new List<string>()
            };
        }
    }
}