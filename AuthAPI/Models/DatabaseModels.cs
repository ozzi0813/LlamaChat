using System.ComponentModel.DataAnnotations;

namespace AuthAPI.Models
{
    public class Chat
    {
        public int Id { get; set; }
        [Required]
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? WallpaperPath { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public ICollection<ChatMessage> Messages { get; set; } = new List<ChatMessage>();
        public ICollection<ChatUser> ChatUsers { get; set; } = new List<ChatUser>();
    }

    public class ChatMessage
    {
        public int Id { get; set; }
        public string Content { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public DateTime SentAt { get; set; } = DateTime.UtcNow;
        public int ChatId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public bool IsDeleted { get; set; } = false;

        public ICollection<MessageRead> ReadBy { get; set; } = new List<MessageRead>();
        public ICollection<MessageTag> Tags { get; set; } = new List<MessageTag>();
        public ICollection<HiddenMessage> HiddenFor { get; set; } = new List<HiddenMessage>();

        public Chat Chat { get; set; } = null!;
        public ApplicationUser User { get; set; } = null!;
    }

    public class MessageTag
    {
        public int Id { get; set; }
        public int MessageId { get; set; }
        public string TaggedUserId { get; set; } = string.Empty;

        public ChatMessage Message { get; set; } = null!;
        public ApplicationUser TaggedUser { get; set; } = null!;
    }

    public class HiddenMessage
    {
        public int Id { get; set; }
        public int MessageId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public DateTime HiddenAt { get; set; } = DateTime.UtcNow;

        public ChatMessage Message { get; set; } = null!;
        public ApplicationUser User { get; set; } = null!;
    }

    public class MessageRead
    {
        public int Id { get; set; }
        public int MessageId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public DateTime ReadAt { get; set; } = DateTime.UtcNow;
        public ChatMessage Message { get; set; } = null!;
        public ApplicationUser User { get; set; } = null!;
    }

    public class ChatUser
    {
        public int Id { get; set; }
        public int ChatId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
        public int? LastReadMessageId { get; set; }
        public Chat Chat { get; set; } = null!;
        public ApplicationUser User { get; set; } = null!;
    }

    public class Contact
    {
        public int Id { get; set; }
        public string OwnerUserId { get; set; } = string.Empty;
        public string ContactUserId { get; set; } = string.Empty;
        public string? DisplayName { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public ApplicationUser OwnerUser { get; set; } = null!;
        public ApplicationUser ContactUser { get; set; } = null!;
    }

    public class FileAttachment
    {
        public int Id { get; set; }
        [Required]
        public string FileName { get; set; } = string.Empty;
        [Required]
        public string FilePath { get; set; } = string.Empty;
        public long FileSize { get; set; }
        public string ContentType { get; set; } = string.Empty;
        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
        public int? MessageId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public ChatMessage? Message { get; set; }
        public ApplicationUser User { get; set; } = null!;
    }
}