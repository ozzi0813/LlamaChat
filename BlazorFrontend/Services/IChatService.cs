using BlazorFrontend.Models;

namespace BlazorFrontend.Services
{
    public interface IChatService
    {
        Task<List<UserDto>> SearchUsersAsync(string searchTerm, int chatId);
        Task<List<UserDto>> SearchUsersForTaggingAsync(string searchTerm, int chatId);
        Task<ApiResponse<object>> AddUserToChatAsync(AddUserToChatRequest request);
        Task<ApiResponse<object>> RemoveUserFromChatAsync(int chatId, string userId);
        Task<List<UserDto>> GetChatUsersAsync(int chatId);
        Task<ApiResponse<ChatResponse>> CreateChatAsync(CreateChatRequest request);
        Task<List<ChatResponse>> GetMyChatsAsync();
        Task<List<ChatMessageResponse>> GetChatMessagesAsync(int chatId);
        Task<ApiResponse<object>> SendMessageAsync(SendMessageRequest request);
        Task<ApiResponse<ChatMessageResponse>> SendImageAsync(int chatId, Stream fileStream, string fileName, string? caption, List<string>? taggedLlamaIds);
        Task<ApiResponse<object>> MarkMessagesAsReadAsync(int chatId);
        Task<ApiResponse<object>> DeleteChatAsync(int chatId);
        Task<ApiResponse<object>> LeaveChatAsync(int chatId);
        Task<ApiResponse<ChatMessageResponse>> DeleteMessageAsync(DeleteMessageRequest request);
        Task<ApiResponse<object>> UpdateChatSettingsAsync(int chatId, UpdateChatRequest request);
        Task<WallpaperUploadResponse> UploadChatWallpaperAsync(int chatId, Stream fileStream, string fileName);
        Task<ApiResponse<object>> RemoveChatWallpaperAsync(int chatId);
    }
}