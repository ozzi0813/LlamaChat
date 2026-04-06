using BlazorFrontend.Models;
using Microsoft.AspNetCore.Components.Forms;

namespace BlazorFrontend.Services
{
    public interface IAuthService
    {
        bool IsAuthenticated { get; }
        UserInfo? CurrentUser { get; }
        event Action? OnAuthStateChanged;

        Task InitializeAuthStateAsync();
        Task<AuthResponse> LoginAsync(LoginRequest model);
        Task<AuthResponse> RegisterAsync(RegisterRequest model);
        Task LogoutAsync();
        Task<string?> GetCurrentUserId();
        Task<UserInfo?> GetCurrentUser();
        Task<bool> ValidateTokenAsync();
        Task<bool> EnsureInitializedAsync();
        Task ReloadUserAsync();
        string? GetToken();
    }
}