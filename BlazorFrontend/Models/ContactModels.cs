using System;

namespace BlazorFrontend.Models
{
    public class AddContactRequest
    {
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
}