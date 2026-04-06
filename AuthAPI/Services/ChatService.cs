using AuthAPI.Data;
using AuthAPI.Hubs;
using AuthAPI.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace AuthAPI.Services
{
    public class ChatService : IChatService
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IFileService _fileService;
        private readonly IHubContext<ChatHub> _hubContext;
        private readonly ILogger<ChatService> _logger;

        public ChatService(ApplicationDbContext context,
                           UserManager<ApplicationUser> userManager,
                           IFileService fileService,
                           IHubContext<ChatHub> hubContext,
                           ILogger<ChatService> logger)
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

        public async Task<ApiResponse<List<ChatResponse>>> GetMyChatsAsync(string currentUserId)
        {
            try
            {
                var userChats = await _context.ChatUsers
                    .Where(cu => cu.UserId == currentUserId)
                    .Include(cu => cu.Chat)
                        .ThenInclude(c => c.ChatUsers)
                            .ThenInclude(cu => cu.User)
                    .Include(cu => cu.Chat)
                        .ThenInclude(c => c.Messages)
                            .ThenInclude(m => m.User)
                    .AsSplitQuery()
                    .Select(cu => new { cu.Chat, cu.LastReadMessageId })
                    .ToListAsync();

                var result = new List<ChatResponse>();

                foreach (var userChat in userChats)
                {
                    var chat = userChat.Chat;
                    var allMessages = chat.Messages.ToList();
                    var visibleMessages = allMessages
                        .Where(m => ShouldShowMessageForUser(m, currentUserId))
                        .ToList();

                    var lastMessage = visibleMessages.OrderByDescending(m => m.SentAt).FirstOrDefault();

                    int unreadCount = visibleMessages
                        .Where(m => (!userChat.LastReadMessageId.HasValue || m.Id > userChat.LastReadMessageId.Value) && m.UserId != currentUserId)
                        .Count();

                    result.Add(new ChatResponse
                    {
                        Id = chat.Id,
                        Name = chat.Name,
                        Description = chat.Description,
                        WallpaperPath = chat.WallpaperPath,
                        CreatedAt = chat.CreatedAt,
                        Users = chat.ChatUsers.Select(cu => new ChatUserResponse
                        {
                            UserId = cu.User.Id,
                            FirstName = cu.User.FirstName ?? string.Empty,
                            LastName = cu.User.LastName ?? string.Empty,
                            Email = cu.User.Email ?? string.Empty,
                            JoinedAt = cu.JoinedAt,
                            IsCurrentUser = cu.UserId == currentUserId
                        }).ToList(),
                        LastMessage = lastMessage != null ? await MapMessageToResponse(lastMessage, currentUserId) : null,
                        UnreadMessagesCount = unreadCount
                    });
                }

                var sortedResult = result.OrderByDescending(c => c.LastMessage?.SentAt ?? c.CreatedAt).ToList();
                return new ApiResponse<List<ChatResponse>> { Success = true, Data = sortedResult };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user {UserId} chats", currentUserId);
                return new ApiResponse<List<ChatResponse>> { Success = false, Message = "Помилка сервера при отриманні чатів" };
            }
        }

        public async Task<ApiResponse<ChatResponse>> CreateChatAsync(string currentUserId, CreateChatRequest request)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.Name))
                    return new ApiResponse<ChatResponse> { Success = false, Message = "Назва чату обов'язкова" };

                var chat = new Chat
                {
                    Name = request.Name.Trim(),
                    Description = request.Description?.Trim(),
                    CreatedAt = DateTime.UtcNow
                };
                _context.Chats.Add(chat);
                await _context.SaveChangesAsync();

                var chatUsers = new List<ChatUser> { new ChatUser { ChatId = chat.Id, UserId = currentUserId, JoinedAt = DateTime.UtcNow } };

                if (request.UserIds != null)
                {
                    var validUserIds = request.UserIds
                        .Where(id => !string.IsNullOrEmpty(id) && id != currentUserId)
                        .Distinct()
                        .ToList();

                    if (validUserIds.Any())
                    {
                        var existingUserIds = await _context.Users
                            .Where(u => validUserIds.Contains(u.Id))
                            .Select(u => u.Id)
                            .ToListAsync();

                        foreach (var userId in existingUserIds)
                        {
                            chatUsers.Add(new ChatUser { ChatId = chat.Id, UserId = userId, JoinedAt = DateTime.UtcNow });
                        }
                    }
                }
                _context.ChatUsers.AddRange(chatUsers);
                await _context.SaveChangesAsync();

                var chatResponse = new ChatResponse { Id = chat.Id, Name = chat.Name, Description = chat.Description };
                return new ApiResponse<ChatResponse> { Success = true, Message = "Чат успішно створено", Data = chatResponse };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating chat by user {UserId}", currentUserId);
                return new ApiResponse<ChatResponse> { Success = false, Message = "Помилка сервера при створенні чату" };
            }
        }

        public async Task<ApiResponse<object>> DeleteChatAsync(int chatId, string currentUserId)
        {
            try
            {
                if (!await IsUserInChat(chatId, currentUserId))
                    return new ApiResponse<object> { Success = false, Message = "Ви не є учасником цього чату" };

                var chat = await _context.Chats.FindAsync(chatId);
                if (chat == null)
                    return new ApiResponse<object> { Success = false, Message = "Чат не знайдено" };

                var wallpaperPath = chat.WallpaperPath;
                var imageMessages = await _context.ChatMessages
                    .Where(m => m.ChatId == chatId && !string.IsNullOrEmpty(m.ImageUrl))
                    .Select(m => m.ImageUrl)
                    .ToListAsync();

                _context.Chats.Remove(chat);
                await _context.SaveChangesAsync();

                _fileService.DeleteFile(wallpaperPath);
                foreach (var img in imageMessages)
                {
                    if (img != null) _fileService.DeleteFile(img);
                }

                return new ApiResponse<object> { Success = true, Message = "Чат успішно видалено" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting chat {ChatId} by user {UserId}", chatId, currentUserId);
                return new ApiResponse<object> { Success = false, Message = "Помилка сервера при видаленні чату" };
            }
        }

        public async Task<ApiResponse<object>> LeaveChatAsync(int chatId, string currentUserId)
        {
            try
            {
                var chatUser = await _context.ChatUsers
                    .FirstOrDefaultAsync(cu => cu.ChatId == chatId && cu.UserId == currentUserId);

                if (chatUser == null)
                    return new ApiResponse<object> { Success = false, Message = "Ви не є учасником цього чату" };

                _context.ChatUsers.Remove(chatUser);
                await _context.SaveChangesAsync();

                return new ApiResponse<object> { Success = true, Message = "Ви успішно покинули чат" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error leaving chat {ChatId} by user {UserId}", chatId, currentUserId);
                return new ApiResponse<object> { Success = false, Message = "Помилка сервера" };
            }
        }

        public async Task<ApiResponse<List<UserSearchDto>>> SearchUsersAsync(int chatId, string searchTerm, string currentUserId)
        {
            try
            {
                if (!await IsUserInChat(chatId, currentUserId))
                    return new ApiResponse<List<UserSearchDto>> { Success = false, Message = "Доступ заборонено" };

                if (string.IsNullOrWhiteSpace(searchTerm) || searchTerm.Length < 2)
                    return new ApiResponse<List<UserSearchDto>> { Success = true, Data = new List<UserSearchDto>() };

                var existingUserIds = await _context.ChatUsers
                    .Where(cu => cu.ChatId == chatId)
                    .Select(cu => cu.UserId)
                    .ToListAsync();

                var users = await _userManager.Users
                    .Where(u => !existingUserIds.Contains(u.Id) &&
                               ((u.Email != null && u.Email.Contains(searchTerm)) ||
                                 (u.FirstName != null && u.FirstName.Contains(searchTerm)) ||
                                 (u.LastName != null && u.LastName.Contains(searchTerm)) ||
                                 (u.LlamaId != null && u.LlamaId.Contains(searchTerm))))
                    .OrderBy(u => u.FirstName)
                    .ThenBy(u => u.LastName)
                    .Select(u => new UserSearchDto
                    {
                        Id = u.Id,
                        Email = u.Email ?? string.Empty,
                        FirstName = u.FirstName ?? string.Empty,
                        LastName = u.LastName ?? string.Empty,
                        LlamaId = u.LlamaId ?? string.Empty,
                        AvatarPath = u.AvatarPath,
                        Bio = u.Bio ?? string.Empty,
                        PhoneNumber = u.PhoneNumber ?? string.Empty,
                        UserName = u.UserName ?? string.Empty
                    })
                    .Take(10).ToListAsync();

                return new ApiResponse<List<UserSearchDto>> { Success = true, Data = users };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching users for chat {ChatId}", chatId);
                return new ApiResponse<List<UserSearchDto>> { Success = false, Message = "Помилка сервера при пошуку" };
            }
        }

        public async Task<ApiResponse<object>> AddUserToChatAsync(int chatId, string userIdToAdd, string currentUserId)
        {
            try
            {
                if (!await IsUserInChat(chatId, currentUserId))
                    return new ApiResponse<object> { Success = false, Message = "Ви не можете додавати учасників у цей чат" };

                if (await IsUserInChat(chatId, userIdToAdd))
                    return new ApiResponse<object> { Success = false, Message = "Користувач вже є в чаті" };

                var user = await _userManager.FindByIdAsync(userIdToAdd);
                if (user == null)
                    return new ApiResponse<object> { Success = false, Message = "Користувач не знайдений" };

                _context.ChatUsers.Add(new ChatUser { ChatId = chatId, UserId = userIdToAdd, JoinedAt = DateTime.UtcNow });
                await _context.SaveChangesAsync();

                return new ApiResponse<object> { Success = true, Message = "Користувача успішно додано" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding user {UserIdToAdd} to chat {ChatId}", userIdToAdd, chatId);
                return new ApiResponse<object> { Success = false, Message = "Помилка сервера" };
            }
        }

        public async Task<ApiResponse<object>> RemoveUserFromChatAsync(int chatId, string userIdToRemove, string currentUserId)
        {
            try
            {
                if (!await IsUserInChat(chatId, currentUserId))
                    return new ApiResponse<object> { Success = false, Message = "Ви не є учасником цього чату" };

                if (userIdToRemove == currentUserId)
                    return new ApiResponse<object> { Success = false, Message = "Ви не можете видалити себе з чату" };

                var chatUser = await _context.ChatUsers
                    .FirstOrDefaultAsync(cu => cu.ChatId == chatId && cu.UserId == userIdToRemove);

                if (chatUser == null)
                    return new ApiResponse<object> { Success = false, Message = "Користувач не знайдений в чаті" };

                _context.ChatUsers.Remove(chatUser);
                await _context.SaveChangesAsync();

                return new ApiResponse<object> { Success = true, Message = "Користувача успішно видалено з чату" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing user {UserIdToRemove} from chat {ChatId}", userIdToRemove, chatId);
                return new ApiResponse<object> { Success = false, Message = "Помилка сервера" };
            }
        }

        public async Task<ApiResponse<List<ChatUserResponse>>> GetChatUsersAsync(int chatId, string currentUserId)
        {
            try
            {
                if (!await IsUserInChat(chatId, currentUserId))
                    return new ApiResponse<List<ChatUserResponse>> { Success = false, Message = "Ви не є учасником цього чату" };

                var users = await _context.ChatUsers
                    .Where(cu => cu.ChatId == chatId)
                    .Include(cu => cu.User)
                    .OrderBy(cu => cu.User.FirstName)
                    .ThenBy(cu => cu.User.LastName)
                    .Select(cu => new ChatUserResponse
                    {
                        UserId = cu.User.Id,
                        FirstName = cu.User.FirstName ?? string.Empty,
                        LastName = cu.User.LastName ?? string.Empty,
                        Email = cu.User.Email ?? string.Empty,
                        JoinedAt = cu.JoinedAt,
                        IsCurrentUser = cu.UserId == currentUserId
                    })
                    .ToListAsync();

                return new ApiResponse<List<ChatUserResponse>> { Success = true, Data = users };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting users for chat {ChatId}", chatId);
                return new ApiResponse<List<ChatUserResponse>> { Success = false, Message = "Помилка сервера" };
            }
        }

        public async Task<ApiResponse<object>> UpdateChatSettingsAsync(int chatId, UpdateChatRequest request, string currentUserId)
        {
            try
            {
                if (!await IsUserInChat(chatId, currentUserId))
                    return new ApiResponse<object> { Success = false, Message = "Ви не є учасником цього чату" };

                var chat = await _context.Chats.FindAsync(chatId);
                if (chat == null)
                    return new ApiResponse<object> { Success = false, Message = "Чат не знайдено" };

                if (!string.IsNullOrWhiteSpace(request.Name))
                    chat.Name = request.Name.Trim();
                if (request.Description != null)
                    chat.Description = request.Description.Trim();

                await _context.SaveChangesAsync();

                var settingsResponse = new { chatId, name = chat.Name, description = chat.Description };
                await _hubContext.Clients.Group($"chat_{chatId}").SendAsync("ChatSettingsUpdated", settingsResponse);

                await NotifyChatListUpdate(chatId);

                return new ApiResponse<object> { Success = true, Message = "Налаштування оновлено" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating settings for chat {ChatId}", chatId);
                return new ApiResponse<object> { Success = false, Message = "Помилка сервера" };
            }
        }

        public async Task<ApiResponse<WallpaperUploadResponse>> UploadWallpaperAsync(int chatId, IFormFile wallpaperFile, string currentUserId)
        {
            try
            {
                if (!await IsUserInChat(chatId, currentUserId))
                    return new ApiResponse<WallpaperUploadResponse> { Success = false, Message = "Доступ заборонено" };

                var chat = await _context.Chats.FindAsync(chatId);
                if (chat == null)
                    return new ApiResponse<WallpaperUploadResponse> { Success = false, Message = "Чат не знайдено" };

                _fileService.DeleteFile(chat.WallpaperPath);

                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
                var saveResult = await _fileService.SaveFileAsync(wallpaperFile, "chat-wallpapers", allowedExtensions, 10);

                if (!saveResult.Success || string.IsNullOrEmpty(saveResult.RelativePath))
                    return new ApiResponse<WallpaperUploadResponse> { Success = false, Message = saveResult.Message };

                chat.WallpaperPath = saveResult.RelativePath;
                await _context.SaveChangesAsync();

                var response = new WallpaperUploadResponse { Success = true, Message = "Заставку оновлено", WallpaperPath = chat.WallpaperPath };

                var broadcastData = new { chatId, wallpaperPath = chat.WallpaperPath, updatedBy = currentUserId };
                await _hubContext.Clients.Group($"chat_{chatId}").SendAsync("ChatWallpaperUpdated", broadcastData);
                await NotifyChatListUpdate(chatId);

                return new ApiResponse<WallpaperUploadResponse> { Data = response, Success = true };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading wallpaper for chat {ChatId}", chatId);
                return new ApiResponse<WallpaperUploadResponse> { Success = false, Message = "Помилка сервера" };
            }
        }

        public async Task<ApiResponse<WallpaperUploadResponse>> RemoveWallpaperAsync(int chatId, string currentUserId)
        {
            try
            {
                if (!await IsUserInChat(chatId, currentUserId))
                    return new ApiResponse<WallpaperUploadResponse> { Success = false, Message = "Доступ заборонено" };

                var chat = await _context.Chats.FindAsync(chatId);
                if (chat == null)
                    return new ApiResponse<WallpaperUploadResponse> { Success = false, Message = "Чат не знайдено" };

                _fileService.DeleteFile(chat.WallpaperPath);
                chat.WallpaperPath = null;
                await _context.SaveChangesAsync();

                var response = new WallpaperUploadResponse { Success = true, Message = "Заставку видалено" };

                var broadcastData = new { chatId, wallpaperPath = (string?)null, updatedBy = currentUserId };
                await _hubContext.Clients.Group($"chat_{chatId}").SendAsync("ChatWallpaperUpdated", broadcastData);
                await NotifyChatListUpdate(chatId);

                return new ApiResponse<WallpaperUploadResponse> { Data = response, Success = true };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing wallpaper for chat {ChatId}", chatId);
                return new ApiResponse<WallpaperUploadResponse> { Success = false, Message = "Помилка сервера" };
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

            if (!string.IsNullOrEmpty(message.DeletedForUsers))
            {
                try
                {
                    var deletedForUsers = JsonSerializer.Deserialize<List<string>>(message.DeletedForUsers);
                    if (deletedForUsers != null && deletedForUsers.Contains(userId))
                    {
                        return false;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error deserializing DeletedForUsers for message {MessageId}", message.Id);
                    return false;
                }
            }
            return true;
        }

        private async Task<List<TaggedUserInfo>> GetTaggedUsersInfo(ChatMessage message)
        {
            var taggedLlamaIds = new List<string>();
            if (!string.IsNullOrEmpty(message.TaggedLlamaIds))
            {
                try
                {
                    taggedLlamaIds = JsonSerializer.Deserialize<List<string>>(message.TaggedLlamaIds) ?? new List<string>();
                }
                catch { }
            }

            var taggedUsersInfo = new List<TaggedUserInfo>();

            if (taggedLlamaIds.Any())
            {
                var users = await _context.Users
                    .Where(u => taggedLlamaIds.Contains(u.LlamaId))
                    .ToListAsync();

                foreach (var user in users)
                {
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

            return taggedUsersInfo;
        }

        private async Task<ChatMessageResponse> MapMessageToResponse(ChatMessage message, string currentUserId)
        {
            var taggedUsersInfo = await GetTaggedUsersInfo(message);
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