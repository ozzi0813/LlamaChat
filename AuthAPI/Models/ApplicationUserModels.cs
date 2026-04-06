using Microsoft.AspNetCore.Identity;

namespace AuthAPI.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? LlamaId { get; set; }
        public string? Bio { get; set; }
        public string? AvatarPath { get; set; }
    }
}