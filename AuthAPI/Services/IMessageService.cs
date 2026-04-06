using AuthAPI.Models;

namespace AuthAPI.Services
{
    public interface IMessageService
    {
        Task<ApiResponse<List<ChatMessageResponse>>> GetChatMessagesAsync(int chatId, string currentUserId);
        Task<ApiResponse<ChatMessageResponse>> SendTextMessageAsync(int chatId, string content, List<string>? taggedLlamaIds, string currentUserId);
        Task<ApiResponse<ChatMessageResponse>> SendImageMessageAsync(int chatId, IFormFile imageFile, string? caption, List<string>? taggedLlamaIds, string currentUserId);
        Task<ApiResponse<ChatMessageResponse>> DeleteMessageAsync(int messageId, bool deleteForEveryone, string currentUserId);
        Task<ApiResponse<object>> MarkMessagesAsReadAsync(int chatId, string currentUserId);
        Task<ApiResponse<List<UserSearchDto>>> SearchUsersForTaggingAsync(int chatId, string searchTerm, string currentUserId);
        Task<ApiResponse<object>> CheckMessageStateAsync(int messageId, string currentUserId);
    }
}