using AuthAPI.Models;
using Microsoft.AspNetCore.Identity;

namespace AuthAPI.Services
{
    public class AvatarService : IAvatarService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IFileService _fileService;
        private readonly ILogger<AvatarService> _logger;

        public AvatarService(UserManager<ApplicationUser> userManager, IFileService fileService, ILogger<AvatarService> logger)
        {
            _userManager = userManager;
            _fileService = fileService;
            _logger = logger;
        }

        public async Task<AvatarResponse> UploadAvatarAsync(string currentUserId, IFormFile avatarFile)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(currentUserId);
                if (user == null)
                {
                    return new AvatarResponse { Success = false, Message = "Користувач не знайдений" };
                }

                _fileService.DeleteFile(user.AvatarPath);

                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
                var saveResult = await _fileService.SaveFileAsync(avatarFile, "avatars", allowedExtensions, 5);

                if (!saveResult.Success)
                {
                    return new AvatarResponse { Success = false, Message = saveResult.Message };
                }

                user.AvatarPath = saveResult.RelativePath;
                var result = await _userManager.UpdateAsync(user);

                if (result.Succeeded)
                {
                    _logger.LogInformation("Avatar uploaded for user {UserId}", user.Id);
                    return new AvatarResponse
                    {
                        Success = true,
                        Message = "Аватар успішно оновлено",
                        AvatarPath = user.AvatarPath
                    };
                }

                return new AvatarResponse { Success = false, Message = "Помилка при оновленні профілю" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading avatar for user {UserId}", currentUserId);
                return new AvatarResponse { Success = false, Message = $"Помилка сервера: {ex.Message}" };
            }
        }

        public async Task<AvatarResponse> RemoveAvatarAsync(string currentUserId)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(currentUserId);
                if (user == null)
                {
                    return new AvatarResponse { Success = false, Message = "Користувач не знайдений" };
                }

                _fileService.DeleteFile(user.AvatarPath);

                user.AvatarPath = null;
                var result = await _userManager.UpdateAsync(user);

                if (result.Succeeded)
                {
                    return new AvatarResponse { Success = true, Message = "Аватар успішно видалено" };
                }

                return new AvatarResponse { Success = false, Message = "Помилка при видаленні аватара" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing avatar for user {UserId}", currentUserId);
                return new AvatarResponse { Success = false, Message = $"Помилка сервера: {ex.Message}" };
            }
        }
    }
}