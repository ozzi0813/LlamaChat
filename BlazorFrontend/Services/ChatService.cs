using BlazorFrontend.Models;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.JSInterop;
using Microsoft.Extensions.Logging;

namespace BlazorFrontend.Services
{
    public class ChatService : BaseApiService, IChatService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<ChatService> _logger;

        public ChatService(HttpClient httpClient, IJSRuntime jsRuntime, ILogger<ChatService> logger)
            : base(httpClient, jsRuntime, logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task<ApiResponse<object>> UpdateChatSettingsAsync(int chatId, UpdateChatRequest request)
        {
            try
            {
                if (!await AddAuthHeaderAsync())
                    return new ApiResponse<object> { Success = false, Message = "Не вдалося авторизуватися" };

                var response = await _httpClient.PutAsJsonAsync($"api/chat/{chatId}/settings", request);

                var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
                return result ?? new ApiResponse<object> { Success = response.IsSuccessStatusCode, Message = response.IsSuccessStatusCode ? "Оновлено" : "Помилка" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "UpdateChatSettings exception");
                return new ApiResponse<object> { Success = false, Message = $"Помилка: {ex.Message}" };
            }
        }

        public async Task<WallpaperUploadResponse> UploadChatWallpaperAsync(int chatId, Stream fileStream, string fileName)
        {
            try
            {
                if (!await AddAuthHeaderAsync())
                    return new WallpaperUploadResponse { Success = false, Message = "Не вдалося авторизуватися" };

                using var content = new MultipartFormDataContent();
                using var fileContent = new StreamContent(fileStream);
                fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
                content.Add(fileContent, "wallpaperFile", fileName);

                var response = await _httpClient.PostAsync($"api/chat/{chatId}/upload-wallpaper", content);

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<ApiResponse<WallpaperUploadResponse>>();
                    return result?.Data ?? new WallpaperUploadResponse { Success = false, Message = "Помилка обробки відповіді" };
                }
                else
                {
                    var errorResult = await response.Content.ReadFromJsonAsync<ApiResponse<WallpaperUploadResponse>>();
                    return new WallpaperUploadResponse { Success = false, Message = errorResult?.Message ?? $"Помилка: {response.StatusCode}" };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "UploadChatWallpaper exception");
                return new WallpaperUploadResponse { Success = false, Message = $"Помилка: {ex.Message}" };
            }
        }

        public async Task<ApiResponse<object>> RemoveChatWallpaperAsync(int chatId)
        {
            try
            {
                if (!await AddAuthHeaderAsync())
                    return new ApiResponse<object> { Success = false, Message = "Не вдалося авторизуватися" };

                var response = await _httpClient.DeleteAsync($"api/chat/{chatId}/remove-wallpaper");

                var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
                return result ?? new ApiResponse<object> { Success = response.IsSuccessStatusCode, Message = response.IsSuccessStatusCode ? "Видалено" : "Помилка" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "RemoveChatWallpaper exception");
                return new ApiResponse<object> { Success = false, Message = $"Помилка: {ex.Message}" };
            }
        }

        public async Task<List<UserDto>> SearchUsersAsync(string searchTerm, int chatId)
        {
            try
            {
                if (!await AddAuthHeaderAsync())
                    return new List<UserDto>();

                var response = await _httpClient.GetAsync($"api/chat/search-users?searchTerm={Uri.EscapeDataString(searchTerm)}&chatId={chatId}");

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<ApiResponse<List<UserDto>>>();
                    return result?.Data ?? new List<UserDto>();
                }
                return new List<UserDto>();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SearchUsers exception");
                return new List<UserDto>();
            }
        }

        public async Task<List<UserDto>> SearchUsersForTaggingAsync(string searchTerm, int chatId)
        {
            try
            {
                if (!await AddAuthHeaderAsync())
                    return new List<UserDto>();

                var response = await _httpClient.GetAsync($"api/chat/search-users-for-tagging?searchTerm={Uri.EscapeDataString(searchTerm)}&chatId={chatId}");

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<ApiResponse<List<UserDto>>>();
                    return result?.Data ?? new List<UserDto>();
                }
                return new List<UserDto>();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SearchUsersForTagging exception");
                return new List<UserDto>();
            }
        }

        public Task<ApiResponse<object>> SendMessageAsync(SendMessageRequest request)
        {
            _logger.LogWarning("HTTP SendMessageAsync is deprecated and was not executed. Use SignalRChatService.SendMessage instead.");
            return Task.FromResult(new ApiResponse<object> { Success = true, Message = "Відправлено через SignalR" });
        }

        public async Task<ApiResponse<ChatMessageResponse>> SendImageAsync(int chatId, Stream fileStream, string fileName, string? caption, List<string>? taggedLlamaIds)
        {
            try
            {
                if (!await AddAuthHeaderAsync())
                    return new ApiResponse<ChatMessageResponse> { Success = false, Message = "Не вдалося авторизуватися" };

                using var content = new MultipartFormDataContent();

                using var fileContent = new StreamContent(fileStream);
                fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
                content.Add(fileContent, "imageFile", fileName);
                content.Add(new StringContent(chatId.ToString()), "chatId");

                if (!string.IsNullOrEmpty(caption))
                {
                    content.Add(new StringContent(caption), "caption");
                }

                if (taggedLlamaIds != null)
                {
                    foreach (var tagId in taggedLlamaIds)
                    {
                        content.Add(new StringContent(tagId), "taggedLlamaIds");
                    }
                }

                var response = await _httpClient.PostAsync("api/chat/send-image", content);

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<ApiResponse<ChatMessageResponse>>();
                    return result ?? new ApiResponse<ChatMessageResponse> { Success = false, Message = "Помилка десеріалізації" };
                }
                else
                {
                    var error = await response.Content.ReadFromJsonAsync<ApiResponse<ChatMessageResponse>>();
                    return error ?? new ApiResponse<ChatMessageResponse> { Success = false, Message = $"Помилка: {response.StatusCode}" };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SendImageAsync exception");
                return new ApiResponse<ChatMessageResponse> { Success = false, Message = $"Помилка: {ex.Message}" };
            }
        }

        public async Task<List<UserDto>> GetChatUsersAsync(int chatId)
        {
            try
            {
                if (!await AddAuthHeaderAsync())
                    return new List<UserDto>();

                var response = await _httpClient.GetAsync($"api/chat/{chatId}/users");

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<ApiResponse<List<UserDto>>>();
                    return result?.Data ?? new List<UserDto>();
                }
                return new List<UserDto>();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetChatUsers exception");
                return new List<UserDto>();
            }
        }

        public async Task<List<ChatResponse>> GetMyChatsAsync()
        {
            try
            {
                if (!await AddAuthHeaderAsync())
                    return new List<ChatResponse>();

                var response = await _httpClient.GetAsync("api/chat/my-chats");

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<ApiResponse<List<ChatResponse>>>();
                    return result?.Data ?? new List<ChatResponse>();
                }
                else
                {
                    _logger.LogError("Failed to get my chats. Status: {StatusCode}", response.StatusCode);
                    return new List<ChatResponse>();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetMyChats exception");
                return new List<ChatResponse>();
            }
        }

        public async Task<List<ChatMessageResponse>> GetChatMessagesAsync(int chatId)
        {
            try
            {
                if (!await AddAuthHeaderAsync())
                    return new List<ChatMessageResponse>();

                var response = await _httpClient.GetAsync($"api/chat/{chatId}/messages");

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<ApiResponse<List<ChatMessageResponse>>>();
                    return result?.Data ?? new List<ChatMessageResponse>();
                }

                return new List<ChatMessageResponse>();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetChatMessages exception");
                return new List<ChatMessageResponse>();
            }
        }

        public async Task<ApiResponse<object>> AddUserToChatAsync(AddUserToChatRequest request)
        {
            try
            {
                if (!await AddAuthHeaderAsync())
                    return new ApiResponse<object> { Success = false, Message = "Не вдалося авторизуватися" };

                var response = await _httpClient.PostAsJsonAsync("api/chat/add-user", request);

                var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
                return result ?? new ApiResponse<object> { Success = response.IsSuccessStatusCode, Message = response.IsSuccessStatusCode ? "Додано" : "Помилка" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "AddUserToChat exception");
                return new ApiResponse<object> { Success = false, Message = $"Помилка: {ex.Message}" };
            }
        }

        public async Task<ApiResponse<object>> RemoveUserFromChatAsync(int chatId, string userId)
        {
            try
            {
                if (!await AddAuthHeaderAsync())
                    return new ApiResponse<object> { Success = false, Message = "Не вдалося авторизуватися" };

                var response = await _httpClient.DeleteAsync($"api/chat/remove-user?chatId={chatId}&userId={Uri.EscapeDataString(userId)}");

                var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
                return result ?? new ApiResponse<object> { Success = response.IsSuccessStatusCode, Message = response.IsSuccessStatusCode ? "Видалено" : "Помилка" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "RemoveUserFromChat exception");
                return new ApiResponse<object> { Success = false, Message = $"Помилка: {ex.Message}" };
            }
        }

        public async Task<ApiResponse<ChatResponse>> CreateChatAsync(CreateChatRequest request)
        {
            try
            {
                if (!await AddAuthHeaderAsync())
                    return new ApiResponse<ChatResponse> { Success = false, Message = "Не вдалося авторизуватися" };

                var response = await _httpClient.PostAsJsonAsync("api/chat/create", request);

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<ApiResponse<ChatResponse>>();
                    return result ?? new ApiResponse<ChatResponse> { Success = false, Message = "Помилка десеріалізації" };
                }
                else
                {
                    var error = await response.Content.ReadFromJsonAsync<ApiResponse<ChatResponse>>();
                    return error ?? new ApiResponse<ChatResponse> { Success = false, Message = $"Помилка: {response.StatusCode}" };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CreateChat exception");
                return new ApiResponse<ChatResponse> { Success = false, Message = $"Помилка: {ex.Message}" };
            }
        }

        public async Task<ApiResponse<ChatMessageResponse>> DeleteMessageAsync(DeleteMessageRequest request)
        {
            try
            {
                if (!await AddAuthHeaderAsync())
                    return new ApiResponse<ChatMessageResponse> { Success = false, Message = "Не вдалося авторизуватися" };

                var response = await _httpClient.PostAsJsonAsync("api/chat/delete-message", request);

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<ApiResponse<ChatMessageResponse>>();
                    return result ?? new ApiResponse<ChatMessageResponse> { Success = false, Message = "Помилка десеріалізації" };
                }
                else
                {
                    var error = await response.Content.ReadFromJsonAsync<ApiResponse<ChatMessageResponse>>();
                    return error ?? new ApiResponse<ChatMessageResponse> { Success = false, Message = $"Помилка: {response.StatusCode}" };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "DeleteMessage exception");
                return new ApiResponse<ChatMessageResponse> { Success = false, Message = $"Помилка: {ex.Message}" };
            }
        }

        public async Task<ApiResponse<object>> MarkMessagesAsReadAsync(int chatId)
        {
            try
            {
                if (!await AddAuthHeaderAsync())
                    return new ApiResponse<object> { Success = false, Message = "Не вдалося авторизуватися" };

                var response = await _httpClient.PostAsync($"api/chat/{chatId}/mark-as-read", null);

                var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
                return result ?? new ApiResponse<object> { Success = response.IsSuccessStatusCode, Message = response.IsSuccessStatusCode ? "Прочитано" : "Помилка" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "MarkMessagesAsRead exception");
                return new ApiResponse<object> { Success = false, Message = $"Помилка: {ex.Message}" };
            }
        }

        public async Task<ApiResponse<object>> DeleteChatAsync(int chatId)
        {
            try
            {
                if (!await AddAuthHeaderAsync())
                    return new ApiResponse<object> { Success = false, Message = "Не вдалося авторизуватися" };

                var response = await _httpClient.DeleteAsync($"api/chat/{chatId}");

                var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
                return result ?? new ApiResponse<object> { Success = response.IsSuccessStatusCode, Message = response.IsSuccessStatusCode ? "Видалено" : "Помилка" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "DeleteChat exception");
                return new ApiResponse<object> { Success = false, Message = $"Помилка: {ex.Message}" };
            }
        }

        public async Task<ApiResponse<object>> LeaveChatAsync(int chatId)
        {
            try
            {
                if (!await AddAuthHeaderAsync())
                    return new ApiResponse<object> { Success = false, Message = "Не вдалося авторизуватися" };

                var response = await _httpClient.DeleteAsync($"api/chat/leave-chat/{chatId}");

                var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
                return result ?? new ApiResponse<object> { Success = response.IsSuccessStatusCode, Message = response.IsSuccessStatusCode ? "Ви покинули чат" : "Помилка" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "LeaveChat exception");
                return new ApiResponse<object> { Success = false, Message = $"Помилка: {ex.Message}" };
            }
        }
    }
}