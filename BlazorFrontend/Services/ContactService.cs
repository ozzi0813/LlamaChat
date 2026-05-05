using System.Net.Http.Json;
using Microsoft.JSInterop;
using Microsoft.Extensions.Logging;
using BlazorFrontend.Models;

namespace BlazorFrontend.Services
{
    public class ContactService : BaseApiService, IContactService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<ContactService> _logger;

        public ContactService(HttpClient httpClient, IJSRuntime jsRuntime, ILogger<ContactService> logger)
            : base(httpClient, jsRuntime, logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task<ApiResponse<ContactResponse>> AddContactAsync(AddContactRequest request)
        {
            try
            {
                if (!await AddAuthHeaderAsync())
                    return new ApiResponse<ContactResponse> { Success = false, Message = "Не вдалося авторизуватися" };

                var response = await _httpClient.PostAsJsonAsync("api/contact/add", request);

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<ApiResponse<ContactResponse>>();
                    return result ?? new ApiResponse<ContactResponse> { Success = false, Message = "Помилка десеріалізації" };
                }
                else
                {
                    var error = await response.Content.ReadFromJsonAsync<ApiResponse<ContactResponse>>();
                    return error ?? new ApiResponse<ContactResponse> { Success = false, Message = $"Помилка: {response.StatusCode}" };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "AddContact exception");
                return new ApiResponse<ContactResponse> { Success = false, Message = $"Помилка: {ex.Message}" };
            }
        }

        public async Task<List<ContactResponse>> GetMyContactsAsync()
        {
            try
            {
                if (!await AddAuthHeaderAsync())
                    return new List<ContactResponse>();

                var response = await _httpClient.GetAsync("api/contact/my-contacts");

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<ApiResponse<List<ContactResponse>>>();
                    return result?.Data ?? new List<ContactResponse>();
                }

                return new List<ContactResponse>();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetMyContacts exception");
                return new List<ContactResponse>();
            }
        }

        public async Task<ApiResponse<object>> RemoveContactAsync(string contactUserId)
        {
            try
            {
                if (!await AddAuthHeaderAsync())
                    return new ApiResponse<object> { Success = false, Message = "Не вдалося авторизуватися" };

                var response = await _httpClient.DeleteAsync($"api/contact/remove/{contactUserId}");

                var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
                return result ?? new ApiResponse<object> { Success = response.IsSuccessStatusCode, Message = response.IsSuccessStatusCode ? "Видалено" : "Помилка" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "RemoveContact exception");
                return new ApiResponse<object> { Success = false, Message = $"Помилка: {ex.Message}" };
            }
        }

        public async Task<List<UserDto>> SearchUsersAsync(string searchTerm)
        {
            try
            {
                if (!await AddAuthHeaderAsync())
                    return new List<UserDto>();

                var response = await _httpClient.GetAsync($"api/contact/search-users?searchTerm={Uri.EscapeDataString(searchTerm)}");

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
    }
}