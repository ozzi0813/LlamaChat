using AuthAPI.Models;

namespace AuthAPI.Services
{
    public interface IAuthService
    {
        Task<AuthResponseDto> RegisterAsync(RegisterModel model);
        Task<AuthResponseDto> LoginAsync(LoginModel model);
    }
}