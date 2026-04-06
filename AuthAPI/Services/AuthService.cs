using AuthAPI.Models;
using AuthAPI.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace AuthAPI.Services
{
    public class AuthService : IAuthService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IConfiguration _configuration;

        public AuthService(UserManager<ApplicationUser> userManager, IConfiguration configuration)
        {
            _userManager = userManager;
            _configuration = configuration;
        }

        public async Task<AuthResponseDto> RegisterAsync(RegisterModel model)
        {
            try
            {
                var existingUser = await _userManager.FindByEmailAsync(model.Email);
                if (existingUser != null)
                {
                    return new AuthResponseDto { Success = false, Message = "Користувач з таким email вже існує" };
                }

                if (!string.IsNullOrEmpty(model.LlamaId))
                {
                    var existingLlamaId = await _userManager.Users
                        .FirstOrDefaultAsync(u => u.LlamaId == model.LlamaId);
                    if (existingLlamaId != null)
                    {
                        return new AuthResponseDto { Success = false, Message = "Цей LlamaId вже зайнятий" };
                    }
                }

                var user = new ApplicationUser
                {
                    FirstName = model.FirstName?.Trim() ?? string.Empty,
                    LastName = model.LastName?.Trim() ?? string.Empty,
                    UserName = model.Email,
                    Email = model.Email,
                    LlamaId = model.LlamaId?.Trim() ?? string.Empty,
                    PhoneNumber = model.PhoneNumber?.Trim() ?? string.Empty
                };

                var result = await _userManager.CreateAsync(user, model.Password);

                if (result.Succeeded)
                {
                    var token = GenerateJwtToken(user);
                    return new AuthResponseDto
                    {
                        Success = true,
                        Token = token,
                        Message = "Реєстрація успішна",
                        User = MapUserToDto(user)
                    };
                }

                return new AuthResponseDto
                {
                    Success = false,
                    Message = string.Join(", ", result.Errors.Select(e => e.Description))
                };
            }
            catch (Exception ex)
            {
                return new AuthResponseDto { Success = false, Message = $"Помилка сервера: {ex.Message}" };
            }
        }

        public async Task<AuthResponseDto> LoginAsync(LoginModel model)
        {
            try
            {
                var user = await _userManager.FindByEmailAsync(model.Email);
                if (user == null)
                {
                    return new AuthResponseDto { Success = false, Message = "Невірний email або пароль" };
                }

                var passwordValid = await _userManager.CheckPasswordAsync(user, model.Password);
                if (!passwordValid)
                {
                    return new AuthResponseDto { Success = false, Message = "Невірний email або пароль" };
                }

                var token = GenerateJwtToken(user);

                return new AuthResponseDto
                {
                    Success = true,
                    Token = token,
                    Message = "Вхід успішний",
                    User = MapUserToDto(user)
                };
            }
            catch (Exception ex)
            {
                return new AuthResponseDto { Success = false, Message = $"Помилка сервера: {ex.Message}" };
            }
        }

        private string GenerateJwtToken(ApplicationUser user)
        {
            var jwtSettings = _configuration.GetSection("JwtSettings");
            var secret = jwtSettings["Secret"];
            if (string.IsNullOrEmpty(secret))
                throw new ArgumentException("JWT Secret is not configured");

            var issuer = jwtSettings["Issuer"] ?? "AuthAPI";
            var audience = jwtSettings["Audience"] ?? "BlazorFrontend";
            var expirationHours = jwtSettings.GetValue<int>("ExpirationHours", 24);
            var key = Encoding.ASCII.GetBytes(secret);
            var tokenHandler = new JwtSecurityTokenHandler();

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id ?? string.Empty),
                new Claim(ClaimTypes.Email, user.Email ?? string.Empty),
                new Claim(ClaimTypes.Name, user.UserName ?? string.Empty),
                new Claim("firstName", user.FirstName ?? string.Empty),
                new Claim("lastName", user.LastName ?? string.Empty),
                new Claim("llamaId", user.LlamaId ?? string.Empty),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.UtcNow.AddHours(expirationHours),
                Issuer = issuer,
                Audience = audience,
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(key),
                    SecurityAlgorithms.HmacSha256Signature)
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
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
    }
}