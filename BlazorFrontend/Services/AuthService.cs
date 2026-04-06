using System.Net.Http.Json;
using BlazorFrontend.Models;
using Microsoft.JSInterop;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Components;
using System.Text.Json;
using Microsoft.AspNetCore.Components.Forms;

namespace BlazorFrontend.Services
{
    public class AuthService : IAuthService, IDisposable
    {
        private readonly HttpClient _httpClient;
        private readonly IJSRuntime _jsRuntime;
        private readonly ILogger<AuthService> _logger;
        private readonly NavigationManager _navigationManager;

        public bool IsAuthenticated { get; private set; }
        public UserInfo? CurrentUser { get; private set; }
        public event Action? OnAuthStateChanged;

        private string? _authToken;
        private bool _isInitialized = false;
        private readonly SemaphoreSlim _authLock = new(1, 1);
        private volatile bool _disposed = false;

        public AuthService(HttpClient httpClient, IJSRuntime jsRuntime, ILogger<AuthService> logger, NavigationManager navigationManager)
        {
            _httpClient = httpClient;
            _jsRuntime = jsRuntime;
            _logger = logger;
            _navigationManager = navigationManager;
        }

        public string? GetToken() => _authToken;

        public async Task InitializeAuthStateAsync()
        {
            if (_disposed) return;

            try
            {
                await _authLock.WaitAsync();
            }
            catch (ObjectDisposedException)
            {
                return;
            }

            try
            {
                if (_isInitialized) return;

                var token = await GetTokenFromStorage();
                if (string.IsNullOrEmpty(token))
                {
                    await ClearAuthData();
                    _isInitialized = true;
                    return;
                }

                _authToken = token;
                SetAuthHeader(token);

                var isValid = await ValidateTokenAsync();
                if (isValid)
                {
                    IsAuthenticated = true;
                    await LoadCurrentUser();
                }
                else
                {
                    await ClearAuthData();
                }

                NotifyAuthStateChanged();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Auth initialization failed");
                await ClearAuthData();
            }
            finally
            {
                _isInitialized = true;
                if (!_disposed) _authLock.Release();
            }
        }

        public async Task<AuthResponse> LoginAsync(LoginRequest model)
        {
            if (_disposed) return new AuthResponse { Success = false, Message = "Service disposed" };

            try
            {
                await _authLock.WaitAsync();
            }
            catch (ObjectDisposedException)
            {
                return new AuthResponse { Success = false, Message = "Service disposed" };
            }

            try
            {
                ClearAuthHeader();
                var response = await _httpClient.PostAsJsonAsync("api/auth/login", model);
                var responseContent = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var result = ParseJson<AuthResponse>(responseContent);
                    if (result?.Success == true && !string.IsNullOrEmpty(result.Token) && result.User != null)
                    {
                        await SaveAuthData(result.Token, result.User);
                        return result;
                    }
                }

                return ParseJson<AuthResponse>(responseContent) ?? new AuthResponse { Success = false, Message = "Login failed" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Login error");
                return new AuthResponse { Success = false, Message = $"Network error: {ex.Message}" };
            }
            finally
            {
                if (!_disposed) _authLock.Release();
            }
        }

        public async Task<AuthResponse> RegisterAsync(RegisterRequest model)
        {
            if (_disposed) return new AuthResponse { Success = false, Message = "Service disposed" };

            try
            {
                await _authLock.WaitAsync();
            }
            catch (ObjectDisposedException)
            {
                return new AuthResponse { Success = false, Message = "Service disposed" };
            }

            try
            {
                ClearAuthHeader();
                var response = await _httpClient.PostAsJsonAsync("api/auth/register", model);
                var responseContent = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var result = ParseJson<AuthResponse>(responseContent);
                    if (result?.Success == true && !string.IsNullOrEmpty(result.Token) && result.User != null)
                    {
                        await SaveAuthData(result.Token, result.User);
                        return result;
                    }
                }

                return ParseJson<AuthResponse>(responseContent) ?? new AuthResponse { Success = false, Message = "Registration failed" };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Registration error");
                return new AuthResponse { Success = false, Message = $"Network error: {ex.Message}" };
            }
            finally
            {
                if (!_disposed) _authLock.Release();
            }
        }

        public async Task LogoutAsync()
        {
            if (_disposed) return;

            try
            {
                await _authLock.WaitAsync();
            }
            catch (ObjectDisposedException) { return; }

            try
            {
                await ClearAuthData();
                _navigationManager.NavigateTo("/login", true);
            }
            finally
            {
                if (!_disposed) _authLock.Release();
            }
        }

        public async Task<string?> GetCurrentUserId()
        {
            var user = await GetCurrentUser();
            return user?.Id;
        }

        public async Task<UserInfo?> GetCurrentUser()
        {
            if (CurrentUser != null) return CurrentUser;
            await LoadCurrentUser();
            return CurrentUser;
        }

        public async Task<bool> ValidateTokenAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync("api/user/current-user");
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Token validation failed");
                return false;
            }
        }

        public async Task<bool> EnsureInitializedAsync()
        {
            if (!_isInitialized)
                await InitializeAuthStateAsync();
            return IsAuthenticated;
        }

        public async Task ReloadUserAsync()
        {
            try
            {
                await LoadCurrentUser();
                NotifyAuthStateChanged();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to reload user");
            }
        }

        private async Task LoadCurrentUser()
        {
            try
            {
                var response = await _httpClient.GetAsync("api/user/current-user");
                var responseContent = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    using var document = JsonDocument.Parse(responseContent);
                    var root = document.RootElement;

                    if (root.TryGetProperty("success", out var successElement) && successElement.GetBoolean())
                    {
                        if (root.TryGetProperty("data", out var dataElement))
                        {
                            var user = ParseJson<UserInfo>(dataElement.ToString());
                            if (user != null) { CurrentUser = user; return; }
                        }
                        if (root.TryGetProperty("user", out var userElement))
                        {
                            var user = ParseJson<UserInfo>(userElement.ToString());
                            if (user != null) { CurrentUser = user; return; }
                        }
                    }
                }
                CurrentUser = null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load current user");
                CurrentUser = null;
            }
        }

        private async Task SaveAuthData(string token, UserInfo user)
        {
            if (_disposed) return;
            try
            {
                await _jsRuntime.InvokeVoidAsync("localStorage.setItem", "authToken", token);
                _authToken = token;
                SetAuthHeader(token);
                IsAuthenticated = true;
                CurrentUser = user;
                NotifyAuthStateChanged();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving auth data");
            }
        }

        private async Task ClearAuthData()
        {
            if (_disposed) return;
            try
            {
                await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", "authToken");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error removing token from storage");
            }

            ClearAuthHeader();
            _authToken = null;
            IsAuthenticated = false;
            CurrentUser = null;
            NotifyAuthStateChanged();
        }

        private async Task<string?> GetTokenFromStorage()
        {
            try
            {
                return await _jsRuntime.InvokeAsync<string>("localStorage.getItem", "authToken");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error reading token from storage");
                return null;
            }
        }

        private void SetAuthHeader(string token)
        {
            _httpClient.DefaultRequestHeaders.Remove("Authorization");
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        private void ClearAuthHeader()
        {
            _httpClient.DefaultRequestHeaders.Remove("Authorization");
        }

        private void NotifyAuthStateChanged()
        {
            if (_disposed) return;
            try
            {
                OnAuthStateChanged?.Invoke();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error in auth state change notification");
            }
        }

        private static T? ParseJson<T>(string json)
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

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            try
            {
                _authLock?.Dispose();
            }
            catch { }
        }
    }
}