using AuthAPI.Models;

namespace AuthAPI.Services
{
    public interface IChatService
    {
        Task<ApiResponse<List<ChatResponse>>> GetMyChatsAsync(string currentUserId);
        Task<ApiResponse<ChatResponse>> CreateChatAsync(string currentUserId, CreateChatRequest request);
        Task<ApiResponse<object>> DeleteChatAsync(int chatId, string currentUserId);
        Task<ApiResponse<object>> LeaveChatAsync(int chatId, string currentUserId);
        Task<ApiResponse<List<UserSearchDto>>> SearchUsersAsync(int chatId, string searchTerm, string currentUserId);
        Task<ApiResponse<object>> AddUserToChatAsync(int chatId, string userIdToAdd, string currentUserId);
        Task<ApiResponse<object>> RemoveUserFromChatAsync(int chatId, string userIdToRemove, string currentUserId);
        Task<ApiResponse<List<ChatUserResponse>>> GetChatUsersAsync(int chatId, string currentUserId);
        Task<ApiResponse<object>> UpdateChatSettingsAsync(int chatId, UpdateChatRequest request, string currentUserId);
        Task<ApiResponse<WallpaperUploadResponse>> UploadWallpaperAsync(int chatId, IFormFile wallpaperFile, string currentUserId);
        Task<ApiResponse<WallpaperUploadResponse>> RemoveWallpaperAsync(int chatId, string currentUserId);
    }
}