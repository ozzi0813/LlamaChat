using BlazorFrontend.Models;
using Microsoft.AspNetCore.Components.Forms;

namespace BlazorFrontend.Services
{
    public interface IUserProfileService
    {
        Task<ApiResponse> UpdateLlamaIdAsync(string llamaId);
        Task<UpdateProfileResponse> UpdateProfileAsync(UpdateProfileRequest model);
        Task<AvatarResponse> UploadAvatarAsync(IBrowserFile file);
        Task<AvatarResponse> RemoveAvatarAsync();
        string GetAvatarUrl(string? avatarPath);
        Task<UserSearchResult?> GetUserByLlamaIdAsync(string llamaId);
        Task<List<UserSearchResult>> SearchUsersAsync(string searchTerm);
        Task<UserProfileResponse> GetUserProfileAsync(string userId);
    }
}