using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace BlazorFrontend.Models
{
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
        public List<UserDto> TaggedUsersInfo { get; set; } = new List<UserDto>();
    }

    public class ChatUserResponse : UserDto
    {
        public DateTime JoinedAt { get; set; }
        public bool IsCurrentUser { get; set; }
    }

    public class WallpaperUploadResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? WallpaperPath { get; set; }
    }
}