namespace BlazorFrontend.Models
{
    public class UserDto
    {
        public string Id { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? LlamaId { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Bio { get; set; }
        public string? AvatarPath { get; set; }

        public bool IsContact { get; set; }
        public bool IsAddingContact { get; set; }
    }
}