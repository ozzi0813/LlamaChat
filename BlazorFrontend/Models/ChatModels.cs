using System.Text.Json.Serialization;

namespace BlazorFrontend.Models
{
    public class ChatResponse
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? WallpaperPath { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<ChatUserResponse> Users { get; set; } = new List<ChatUserResponse>();
        public ChatMessageResponse? LastMessage { get; set; }

        [JsonPropertyName("unreadMessagesCount")]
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
        public int ChatId { get; set; }
        public bool IsDeleted { get; set; }
        public bool DeletedForMe { get; set; }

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
    }

    public class CreateChatRequest
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public List<string>? UserIds { get; set; }
    }

    public class UpdateChatRequest
    {
        public string? Name { get; set; }
        public string? Description { get; set; }
    }

    public class SendMessageRequest
    {
        public int ChatId { get; set; }
        public string Content { get; set; } = string.Empty;
        public List<string>? TaggedLlamaIds { get; set; }
    }

    public class DeleteMessageRequest
    {
        public int MessageId { get; set; }
        public bool DeleteForEveryone { get; set; }
    }

    public class AddUserToChatRequest
    {
        public int ChatId { get; set; }
        public string UserId { get; set; } = string.Empty;
    }

    public class UserSearchResponse
    {
        public string Id { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string LlamaId { get; set; } = string.Empty;
    }

    public class ChatUserDetail
    {
        public string UserId { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public DateTime JoinedAt { get; set; }
        public bool IsCurrentUser { get; set; }
        public string Id
        {
            get => UserId;
            set => UserId = value;
        }
    }

    public class TaggedUserInfo
    {
        public string UserId { get; set; } = string.Empty;
        public string LlamaId { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }

    public class ChatApiResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public List<ChatResponse> Chats { get; set; } = new List<ChatResponse>();
    }

    public class ChatApiMessageResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public List<ChatMessageResponse> Messages { get; set; } = new List<ChatMessageResponse>();
    }

    public class ChatApiUserSearchResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public List<UserSearchResponse> Users { get; set; } = new List<UserSearchResponse>();
    }

    public class ChatApiChatUsersResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public List<ChatUserDetail> Users { get; set; } = new List<ChatUserDetail>();
    }

    public class WallpaperUploadResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? WallpaperPath { get; set; }
    }
}