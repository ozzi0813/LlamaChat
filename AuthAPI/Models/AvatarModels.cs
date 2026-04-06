namespace AuthAPI.Models
{
    public class SetAvatarRequest
    {
        public IFormFile? AvatarFile { get; set; }
    }

    public class AvatarResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? AvatarPath { get; set; }
    }
}