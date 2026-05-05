using BlazorFrontend.Models;
using Microsoft.AspNetCore.Components.Forms;

namespace BlazorFrontend.Services
{
    public interface IUserProfileService
    {
        Task<ApiResponse<object>> UpdateLlamaIdAsync(string llamaId);
        Task<UpdateProfileResponse> UpdateProfileAsync(UpdateProfileRequest model);
        Task<AvatarResponse> UploadAvatarAsync(IBrowserFile file);
        Task<AvatarResponse> RemoveAvatarAsync();
        string GetAvatarUrl(string? avatarPath);
        Task<UserDto?> GetUserByLlamaIdAsync(string llamaId);
        Task<List<UserDto>> SearchUsersAsync(string searchTerm);
        Task<ApiResponse<UserDto>> GetUserProfileAsync(string userId);
    }
}