using Microsoft.JSInterop;
using System.Net.Http.Headers;
using System.Text.Json;

namespace BlazorFrontend.Services
{
    public abstract class BaseApiService
    {
        private readonly HttpClient _httpClient;
        private readonly IJSRuntime _jsRuntime;
        private readonly ILogger _logger;
        private readonly string _tokenStorageKey = "authToken";

        protected BaseApiService(HttpClient httpClient, IJSRuntime jsRuntime, ILogger logger)
        {
            _httpClient = httpClient;
            _jsRuntime = jsRuntime;
            _logger = logger;
        }

        protected async Task<bool> AddAuthHeaderAsync()
        {
            try
            {
                var token = await _jsRuntime.InvokeAsync<string>("localStorage.getItem", _tokenStorageKey);
                if (string.IsNullOrEmpty(token))
                {
                    _logger.LogWarning("Auth token not found in storage.");
                    ClearAuthHeader();
                    return false;
                }

                _httpClient.DefaultRequestHeaders.Remove("Authorization");
                _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to add auth header");
                ClearAuthHeader();
                return false;
            }
        }

        protected void ClearAuthHeader()
        {
            _httpClient.DefaultRequestHeaders.Remove("Authorization");
        }

        protected static T? ParseJson<T>(string json)
        {
            try
            {
                return JsonSerializer.Deserialize<T>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
            }
            catch (Exception)
            {
                return default;
            }
        }
    }
}