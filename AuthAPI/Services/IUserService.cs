using AuthAPI.Models;

namespace AuthAPI.Services
{
    public interface IUserService
    {
        Task<ApiResponse<UserDto>> GetCurrentUserAsync(string userId);
        Task<ApiResponse<UserProfileDto>> GetUserProfileAsync(string userId);
        Task<ApiResponse<UserDto>> UpdateProfileAsync(string userId, UpdateProfileModel model);
        Task<ApiResponse<object>> UpdateLlamaIdAsync(string userId, UpdateLlamaIdModel model);
        Task<ApiResponse<List<UserSearchDto>>> SearchUsersAsync(string currentUserId, string searchTerm);
        Task<ApiResponse<UserSearchDto>> GetUserByLlamaIdAsync(string currentUserId, string llamaId);
    }
}