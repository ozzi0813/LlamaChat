using System.Net.Http.Json;
using Microsoft.JSInterop;
using Microsoft.Extensions.Logging;
using BlazorFrontend.Models;
using System.Text.Json;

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

        public async Task<ApiResponse> AddContactAsync(AddContactRequest request)
        {
            try
            {
                if (!await AddAuthHeaderAsync())
                    return new ApiResponse { Success = false, Message = "Не вдалося авторизуватися" };

                var response = await _httpClient.PostAsJsonAsync("api/contact/add", request);

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<ApiResponse<ContactResponse>>();
                    if (result == null) return new ApiResponse { Success = false, Message = "Помилка десеріалізації" };
                    return new ApiResponse { Success = result.Success, Message = result.Message };
                }
                else
                {
                    var error = await response.Content.ReadFromJsonAsync<ApiResponse>();
                    return error ?? new ApiResponse { Success = false, Message = $"Помилка: {response.StatusCode}" };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "AddContact exception");
                return new ApiResponse { Success = false, Message = $"Помилка: {ex.Message}" };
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

        public async Task<ApiResponse> RemoveContactAsync(string contactUserId)
        {
            try
            {
                if (!await AddAuthHeaderAsync())
                    return new ApiResponse { Success = false, Message = "Не вдалося авторизуватися" };

                var response = await _httpClient.DeleteAsync($"api/contact/remove/{contactUserId}");

                var result = await response.Content.ReadFromJsonAsync<ApiResponse>();
                return result ?? new ApiResponse { Success = response.IsSuccessStatusCode, Message = response.IsSuccessStatusCode ? "Видалено" : "Помилка" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "RemoveContact exception");
                return new ApiResponse { Success = false, Message = $"Помилка: {ex.Message}" };
            }
        }

        public async Task<List<ContactSearchResponse>> SearchUsersAsync(string searchTerm)
        {
            try
            {
                if (!await AddAuthHeaderAsync())
                    return new List<ContactSearchResponse>();

                var response = await _httpClient.GetAsync($"api/contact/search-users?searchTerm={Uri.EscapeDataString(searchTerm)}");

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<ApiResponse<List<ContactSearchResponse>>>();
                    return result?.Data ?? new List<ContactSearchResponse>();
                }

                return new List<ContactSearchResponse>();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SearchUsers exception");
                return new List<ContactSearchResponse>();
            }
        }
    }
}