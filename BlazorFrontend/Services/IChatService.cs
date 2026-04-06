using BlazorFrontend.Models;

namespace BlazorFrontend.Services
{
    public interface IChatService
    {
        Task<List<UserSearchResponse>> SearchUsersAsync(string searchTerm, int chatId);
        Task<List<UserSearchResponse>> SearchUsersForTaggingAsync(string searchTerm, int chatId);
        Task<ApiResponse> AddUserToChatAsync(AddUserToChatRequest request);
        Task<ApiResponse> RemoveUserFromChatAsync(int chatId, string userId);
        Task<List<ChatUserDetail>> GetChatUsersAsync(int chatId);
        Task<ApiResponse> CreateChatAsync(CreateChatRequest request);
        Task<List<ChatResponse>> GetMyChatsAsync();
        Task<List<ChatMessageResponse>> GetChatMessagesAsync(int chatId);
        Task<ApiResponse> SendMessageAsync(SendMessageRequest request);
        Task<ApiResponse> SendImageAsync(int chatId, Stream fileStream, string fileName, string? caption, List<string>? taggedLlamaIds);
        Task<ApiResponse> MarkMessagesAsReadAsync(int chatId);
        Task<ApiResponse> DeleteChatAsync(int chatId);
        Task<ApiResponse> LeaveChatAsync(int chatId);
        Task<ApiResponse> DeleteMessageAsync(DeleteMessageRequest request);
        Task<ApiResponse> UpdateChatSettingsAsync(int chatId, UpdateChatRequest request);
        Task<WallpaperUploadResponse> UploadChatWallpaperAsync(int chatId, Stream fileStream, string fileName);
        Task<ApiResponse> RemoveChatWallpaperAsync(int chatId);
    }
}