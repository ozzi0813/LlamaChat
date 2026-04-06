using AuthAPI.Models;

namespace AuthAPI.Services
{
    public interface IAvatarService
    {
        Task<AvatarResponse> UploadAvatarAsync(string currentUserId, IFormFile avatarFile);
        Task<AvatarResponse> RemoveAvatarAsync(string currentUserId);
    }
}