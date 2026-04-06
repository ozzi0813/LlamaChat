using System.ComponentModel.DataAnnotations;

namespace AuthAPI.Models
{
    public class AddContactRequest
    {
        [Required]
        public string ContactUserId { get; set; } = string.Empty;
        public string? DisplayName { get; set; }
    }

    public class ContactResponse
    {
        public int Id { get; set; }
        public string ContactUserId { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? LlamaId { get; set; }
        public string? DisplayName { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? AvatarPath { get; set; }
    }

    public class ContactSearchResponse
    {
        public string Id { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? LlamaId { get; set; }
        public bool IsContact { get; set; }
        public string? AvatarPath { get; set; }
    }
}