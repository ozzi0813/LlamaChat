using BlazorFrontend.Models;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using System.Net.Http.Json;

namespace BlazorFrontend.Services
{
    public class UserProfileService : BaseApiService, IUserProfileService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<UserProfileService> _logger;

        public UserProfileService(HttpClient httpClient, IJSRuntime jsRuntime, ILogger<UserProfileService> logger)
            : base(httpClient, jsRuntime, logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task<ApiResponse<object>> UpdateLlamaIdAsync(string llamaId)
        {
            try
            {
                if (!await AddAuthHeaderAsync())
                    return new ApiResponse<object> { Success = false, Message = "Authentication required" };

                var request = new { llamaId };
                var response = await _httpClient.PutAsJsonAsync("api/user/update-llamaid", request);

                var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
                return result ?? new ApiResponse<object>
                {
                    Success = response.IsSuccessStatusCode,
                    Message = response.IsSuccessStatusCode ? "Оновлено" : "Помилка оновлення"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "UpdateLlamaId error");
                return new ApiResponse<object> { Success = false, Message = $"Помилка мережі: {ex.Message}" };
            }
        }

        public async Task<UpdateProfileResponse> UpdateProfileAsync(UpdateProfileRequest model)
        {
            try
            {
                if (!await AddAuthHeaderAsync())
                    return new UpdateProfileResponse { Success = false, Message = "Authentication required" };

                var response = await _httpClient.PutAsJsonAsync("api/user/update-profile", model);

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<ApiResponse<UserDto>>();
                    if (result?.Success == true && result.Data != null)
                    {
                        return new UpdateProfileResponse
                        {
                            Success = true,
                            Message = result.Message ?? "Профіль оновлено",
                            User = result.Data
                        };
                    }
                    return new UpdateProfileResponse
                    {
                        Success = false,
                        Message = result?.Message ?? "Помилка оновлення профілю"
                    };
                }

                var error = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
                return new UpdateProfileResponse
                {
                    Success = false,
                    Message = error?.Message ?? $"Помилка: {response.StatusCode}"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "UpdateProfile error");
                return new UpdateProfileResponse { Success = false, Message = $"Помилка мережі: {ex.Message}" };
            }
        }

        public async Task<List<UserDto>> SearchUsersAsync(string searchTerm)
        {
            try
            {
                if (!await AddAuthHeaderAsync())
                    return new List<UserDto>();

                var response = await _httpClient.GetAsync($"api/user/search-users?searchTerm={Uri.EscapeDataString(searchTerm)}");

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<ApiResponse<List<UserDto>>>();
                    return result?.Data ?? new List<UserDto>();
                }
                return new List<UserDto>();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SearchUsers error");
                return new List<UserDto>();
            }
        }

        public async Task<UserDto?> GetUserByLlamaIdAsync(string llamaId)
        {
            try
            {
                if (!await AddAuthHeaderAsync())
                    return null;

                var response = await _httpClient.GetAsync($"api/user/user-by-llamaid/{Uri.EscapeDataString(llamaId)}");

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<ApiResponse<UserDto>>();
                    return result?.Data;
                }
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetUserByLlamaId error");
                return null;
            }
        }

        public async Task<AvatarResponse> UploadAvatarAsync(IBrowserFile file)
        {
            try
            {
                if (!await AddAuthHeaderAsync())
                    return new AvatarResponse { Success = false, Message = "Authentication required" };

                using var content = new MultipartFormDataContent();
                using var fileContent = new StreamContent(file.OpenReadStream(maxAllowedSize: 5 * 1024 * 1024));
                fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(file.ContentType);
                content.Add(fileContent, "avatarFile", file.Name);

                var response = await _httpClient.PostAsync("api/avatar/upload", content);

                var result = await response.Content.ReadFromJsonAsync<AvatarResponse>();
                return result ?? new AvatarResponse
                {
                    Success = response.IsSuccessStatusCode,
                    Message = response.IsSuccessStatusCode ? "Завантажено" : "Помилка завантаження"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "UploadAvatar error");
                return new AvatarResponse { Success = false, Message = $"Помилка мережі: {ex.Message}" };
            }
        }

        public async Task<AvatarResponse> RemoveAvatarAsync()
        {
            try
            {
                if (!await AddAuthHeaderAsync())
                    return new AvatarResponse { Success = false, Message = "Authentication required" };

                var response = await _httpClient.DeleteAsync("api/avatar/remove");

                var result = await response.Content.ReadFromJsonAsync<AvatarResponse>();
                return result ?? new AvatarResponse
                {
                    Success = response.IsSuccessStatusCode,
                    Message = response.IsSuccessStatusCode ? "Видалено" : "Помилка видалення"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "RemoveAvatar error");
                return new AvatarResponse { Success = false, Message = $"Помилка мережі: {ex.Message}" };
            }
        }

        public string GetAvatarUrl(string? avatarPath)
        {
            if (string.IsNullOrEmpty(avatarPath))
                return "/images/default-avatar.png";

            if (avatarPath.StartsWith("http"))
                return avatarPath;

            var fileName = Path.GetFileName(avatarPath);
            if (string.IsNullOrEmpty(fileName))
                return "/images/default-avatar.png";

            var baseUrl = _httpClient.BaseAddress?.ToString().TrimEnd('/') ?? "http://localhost:5000";
            return $"{baseUrl}/api/avatar/{fileName}";
        }

        public async Task<ApiResponse<UserDto>> GetUserProfileAsync(string userId)
        {
            try
            {
                if (!await AddAuthHeaderAsync())
                    return new ApiResponse<UserDto> { Success = false, Message = "Не вдалося авторизуватися" };

                var response = await _httpClient.GetAsync($"api/user/profile/{userId}");

                if (response.IsSuccessStatusCode)
                {
                    var apiResponse = await response.Content.ReadFromJsonAsync<ApiResponse<UserDto>>();
                    if (apiResponse?.Success == true && apiResponse.Data != null)
                    {
                        return apiResponse;
                    }
                    return new ApiResponse<UserDto>
                    {
                        Success = false,
                        Message = apiResponse?.Message ?? "Не вдалося отримати профіль"
                    };
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    _logger.LogError("GetUserProfile error: {StatusCode} - {ErrorContent}", response.StatusCode, errorContent);
                    return new ApiResponse<UserDto>
                    {
                        Success = false,
                        Message = $"Помилка сервера: {response.StatusCode}"
                    };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetUserProfile exception");
                return new ApiResponse<UserDto> { Success = false, Message = $"Помилка: {ex.Message}" };
            }
        }
    }
}