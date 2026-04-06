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

    public class ContactSearchResponse
    {
        public string Id { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? LlamaId { get; set; }
        public bool IsContact { get; set; }
        public string? AvatarPath { get; set; }
        public bool IsAddingContact { get; set; }
    }

    public class UserProfileResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string Id { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string LlamaId { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string Bio { get; set; } = string.Empty;
        public string? AvatarPath { get; set; }
    }

    public class UserProfileDto
    {
        public string Id { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string LlamaId { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string Bio { get; set; } = string.Empty;
        public string? AvatarPath { get; set; }
    }


    public class ContactApiResponse
    {
        public bool Success { get; set; }
        public List<ContactResponse> Contacts { get; set; } = new List<ContactResponse>();
        public string Message { get; set; } = string.Empty;
    }

    public class ContactSearchApiResponse
    {
        public bool Success { get; set; }
        public List<ContactSearchResponse> Users { get; set; } = new List<ContactSearchResponse>();
        public string Message { get; set; } = string.Empty;
    }
}