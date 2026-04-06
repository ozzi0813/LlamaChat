using Microsoft.AspNetCore.Components.Forms;

namespace BlazorFrontend.Models
{
    public class LoginRequest
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class RegisterRequest
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string ConfirmPassword { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
    }

    public class AuthResponse
    {
        public bool Success { get; set; }
        public string? Token { get; set; }
        public UserInfo? User { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    public class ApiResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    public class UserInfo
    {
        public string? Id { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? LlamaId { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Bio { get; set; }
        public string? AvatarPath { get; set; }
    }

    public class UserSearchResult
    {
        public string Id { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? LlamaId { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Bio { get; set; }
        public string? AvatarPath { get; set; }
    }

    public class UpdateProfileRequest
    {
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Bio { get; set; }
    }

    public class UpdateProfileResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public UserInfo? User { get; set; }
    }

    public class AvatarUploadRequest
    {
        public IBrowserFile? AvatarFile { get; set; }
    }

    public class AvatarResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? AvatarPath { get; set; }
    }

    public class AuthUserSearchResponse
    {
        public bool Success { get; set; }
        public List<UserSearchResult> Users { get; set; } = new List<UserSearchResult>();
        public string Message { get; set; } = string.Empty;
    }

    public class AuthUserResponse
    {
        public bool Success { get; set; }
        public UserSearchResult? User { get; set; }
        public string Message { get; set; } = string.Empty;
    }
}