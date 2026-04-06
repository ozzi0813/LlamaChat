using AuthAPI.Models;
using AuthAPI.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AuthAPI.Services
{
    public class UserService : IUserService
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public UserService(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        public async Task<ApiResponse<UserDto>> GetCurrentUserAsync(string userId)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                {
                    return new ApiResponse<UserDto> { Success = false, Message = "Користувач не знайдений" };
                }

                return new ApiResponse<UserDto>
                {
                    Success = true,
                    Message = "Користувач знайдений",
                    Data = MapUserToDto(user)
                };
            }
            catch (Exception ex)
            {
                return new ApiResponse<UserDto> { Success = false, Message = $"Помилка сервера: {ex.Message}" };
            }
        }

        public async Task<ApiResponse<UserProfileDto>> GetUserProfileAsync(string userId)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                {
                    return new ApiResponse<UserProfileDto> { Success = false, Message = "Користувача не знайдено" };
                }

                return new ApiResponse<UserProfileDto>
                {
                    Success = true,
                    Data = MapUserToProfileDto(user),
                    Message = "Профіль знайдено"
                };
            }
            catch (Exception ex)
            {
                return new ApiResponse<UserProfileDto> { Success = false, Message = $"Помилка сервера: {ex.Message}" };
            }
        }

        public async Task<ApiResponse<UserDto>> UpdateProfileAsync(string userId, UpdateProfileModel model)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                {
                    return new ApiResponse<UserDto> { Success = false, Message = "Користувач не знайдений" };
                }

                if (!string.IsNullOrEmpty(model.FirstName))
                    user.FirstName = model.FirstName.Trim();

                if (!string.IsNullOrEmpty(model.LastName))
                    user.LastName = model.LastName.Trim();

                if (!string.IsNullOrEmpty(model.PhoneNumber))
                    user.PhoneNumber = model.PhoneNumber.Trim();

                if (model.Bio != null)
                    user.Bio = model.Bio.Trim();

                var result = await _userManager.UpdateAsync(user);

                if (result.Succeeded)
                {
                    return new ApiResponse<UserDto>
                    {
                        Success = true,
                        Message = "Профіль успішно оновлено",
                        Data = MapUserToDto(user)
                    };
                }

                return new ApiResponse<UserDto> { Success = false, Message = "Помилка при оновленні профілю" };
            }
            catch (Exception ex)
            {
                return new ApiResponse<UserDto> { Success = false, Message = $"Помилка сервера: {ex.Message}" };
            }
        }

        public async Task<ApiResponse<object>> UpdateLlamaIdAsync(string userId, UpdateLlamaIdModel model)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                {
                    return new ApiResponse<object> { Success = false, Message = "Користувач не знайдений" };
                }

                if (string.IsNullOrWhiteSpace(model.LlamaId))
                {
                    return new ApiResponse<object> { Success = false, Message = "LlamaId не може бути порожнім" };
                }

                var existingUser = await _userManager.Users
                    .FirstOrDefaultAsync(u => u.LlamaId == model.LlamaId && u.Id != user.Id);
                if (existingUser != null)
                {
                    return new ApiResponse<object> { Success = false, Message = "Цей LlamaId вже зайнятий" };
                }

                user.LlamaId = model.LlamaId.Trim();
                var result = await _userManager.UpdateAsync(user);

                if (result.Succeeded)
                {
                    return new ApiResponse<object>
                    {
                        Success = true,
                        Message = "LlamaId успішно оновлено",
                        Data = new { llamaId = user.LlamaId ?? string.Empty }
                    };
                }

                return new ApiResponse<object> { Success = false, Message = "Помилка при оновленні LlamaId" };
            }
            catch (Exception ex)
            {
                return new ApiResponse<object> { Success = false, Message = $"Помилка сервера: {ex.Message}" };
            }
        }

        public async Task<ApiResponse<List<UserSearchDto>>> SearchUsersAsync(string currentUserId, string searchTerm)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(searchTerm) || searchTerm.Length < 2)
                {
                    return new ApiResponse<List<UserSearchDto>> { Success = true, Data = new List<UserSearchDto>() };
                }

                var users = await _userManager.Users
                    .Where(u => u.Id != currentUserId &&
                               (u.Email != null && u.Email.Contains(searchTerm) ||
                                u.FirstName != null && u.FirstName.Contains(searchTerm) ||
                                u.LastName != null && u.LastName.Contains(searchTerm) ||
                                u.LlamaId != null && u.LlamaId.Contains(searchTerm)))
                    .Select(u => new UserSearchDto
                    {
                        Id = u.Id ?? string.Empty,
                        Email = u.Email ?? string.Empty,
                        FirstName = u.FirstName ?? string.Empty,
                        LastName = u.LastName ?? string.Empty,
                        UserName = u.UserName ?? string.Empty,
                        LlamaId = u.LlamaId ?? string.Empty,
                        PhoneNumber = u.PhoneNumber ?? string.Empty,
                        Bio = u.Bio ?? string.Empty,
                        AvatarPath = u.AvatarPath
                    })
                    .Take(10)
                    .ToListAsync();

                return new ApiResponse<List<UserSearchDto>> { Success = true, Data = users };
            }
            catch (Exception ex)
            {
                return new ApiResponse<List<UserSearchDto>> { Success = false, Message = $"Помилка пошуку: {ex.Message}" };
            }
        }

        public async Task<ApiResponse<UserSearchDto>> GetUserByLlamaIdAsync(string currentUserId, string llamaId)
        {
            try
            {
                var user = await _userManager.Users
                    .Where(u => u.LlamaId == llamaId && u.Id != currentUserId)
                    .Select(u => new UserSearchDto
                    {
                        Id = u.Id ?? string.Empty,
                        Email = u.Email ?? string.Empty,
                        FirstName = u.FirstName ?? string.Empty,
                        LastName = u.LastName ?? string.Empty,
                        UserName = u.UserName ?? string.Empty,
                        LlamaId = u.LlamaId ?? string.Empty,
                        PhoneNumber = u.PhoneNumber ?? string.Empty,
                        Bio = u.Bio ?? string.Empty,
                        AvatarPath = u.AvatarPath
                    })
                    .FirstOrDefaultAsync();

                if (user == null)
                {
                    return new ApiResponse<UserSearchDto> { Success = false, Message = "Користувача з таким LlamaId не знайдено" };
                }

                return new ApiResponse<UserSearchDto> { Success = true, Data = user };
            }
            catch (Exception ex)
            {
                return new ApiResponse<UserSearchDto> { Success = false, Message = $"Помилка пошуку: {ex.Message}" };
            }
        }

        private UserDto MapUserToDto(ApplicationUser user)
        {
            return new UserDto
            {
                Id = user.Id ?? string.Empty,
                Email = user.Email ?? string.Empty,
                FirstName = user.FirstName ?? string.Empty,
                LastName = user.LastName ?? string.Empty,
                LlamaId = user.LlamaId ?? string.Empty,
                PhoneNumber = user.PhoneNumber ?? string.Empty,
                Bio = user.Bio ?? string.Empty,
                AvatarPath = user.AvatarPath
            };
        }

        private UserProfileDto MapUserToProfileDto(ApplicationUser user)
        {
            return new UserProfileDto
            {
                Id = user.Id ?? string.Empty,
                Email = user.Email ?? string.Empty,
                FirstName = user.FirstName ?? string.Empty,
                LastName = user.LastName ?? string.Empty,
                LlamaId = user.LlamaId ?? string.Empty,
                PhoneNumber = user.PhoneNumber ?? string.Empty,
                Bio = user.Bio ?? string.Empty,
                AvatarPath = user.AvatarPath
            };
        }
    }
}