using BlazorFrontend.Models;

namespace BlazorFrontend.Services
{
    public interface IAuthService
    {
        bool IsAuthenticated { get; }
        UserDto? CurrentUser { get; }
        event Action? OnAuthStateChanged;

        Task InitializeAuthStateAsync();
        Task<AuthResponseDto> LoginAsync(LoginRequest model);
        Task<AuthResponseDto> RegisterAsync(RegisterRequest model);
        Task LogoutAsync();
        Task<string?> GetCurrentUserId();
        Task<UserDto?> GetCurrentUser();
        Task<bool> ValidateTokenAsync();
        Task<bool> EnsureInitializedAsync();
        Task ReloadUserAsync();
        string? GetToken();
    }
}