using System.ComponentModel.DataAnnotations;

namespace AuthAPI.Models
{
    public class UpdateChatRequest
    {
        public string? Name { get; set; }
        public string? Description { get; set; }
    }

    public class CreateChatRequest
    {
        [Required]
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public List<string>? UserIds { get; set; }
    }

    public class SendMessageRequest
    {
        [Required]
        public int ChatId { get; set; }
        [Required]
        public string Content { get; set; } = string.Empty;
        public List<string>? TaggedLlamaIds { get; set; }
    }

    public class DeleteMessageRequest
    {
        [Required]
        public int MessageId { get; set; }
        [Required]
        public bool DeleteForEveryone { get; set; }
    }

    public class AddUserToChatRequest
    {
        [Required]
        public int ChatId { get; set; }
        [Required]
        public string UserId { get; set; } = string.Empty;
    }

    public class ChatResponse
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? WallpaperPath { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<ChatUserResponse> Users { get; set; } = new List<ChatUserResponse>();
        public ChatMessageResponse? LastMessage { get; set; }
        public int UnreadMessagesCount { get; set; }
    }

    public class ChatMessageResponse
    {
        public int Id { get; set; }
        public string Content { get; set; } = string.Empty;
        public DateTime SentAt { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string UserFirstName { get; set; } = string.Empty;
        public string UserLastName { get; set; } = string.Empty;
        public bool IsDeleted { get; set; }
        public bool DeletedForMe { get; set; }
        public int ChatId { get; set; }
        public string? ImageUrl { get; set; }
        public List<string> TaggedUsers { get; set; } = new List<string>();
        public List<string> TaggedLlamaIds { get; set; } = new List<string>();
        public List<TaggedUserInfo> TaggedUsersInfo { get; set; } = new List<TaggedUserInfo>();
    }

    public class ChatUserResponse
    {
        public string UserId { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public DateTime JoinedAt { get; set; }

        public bool IsCurrentUser { get; set; }
    }

    public class TaggedUserInfo
    {
        public string UserId { get; set; } = string.Empty;
        public string LlamaId { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }

    public class WallpaperUploadResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? WallpaperPath { get; set; }
    }
}