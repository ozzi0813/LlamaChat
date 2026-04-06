using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using AuthAPI.Models;
using AuthAPI.Services;

namespace AuthAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ChatController : ControllerBase
    {
        private readonly IChatService _chatService;
        private readonly IMessageService _messageService;

        public ChatController(IChatService chatService, IMessageService messageService)
        {
            _chatService = chatService;
            _messageService = messageService;
        }

        private string GetCurrentUserId()
        {
            return User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
        }

        private IActionResult HandleResponse<T>(ApiResponse<T> result)
        {
            if (!result.Success)
            {
                if (result.Message.Contains("не знайдено"))
                    return NotFound(result);
                if (result.Message.Contains("Доступ заборонено") ||
                    result.Message.Contains("не є учасником") ||
                    result.Message.Contains("не можете"))
                    return BadRequest(result);

                return BadRequest(result);
            }
            return Ok(result);
        }

        [HttpGet("my-chats")]
        public async Task<IActionResult> GetMyChats() => HandleResponse(await _chatService.GetMyChatsAsync(GetCurrentUserId()));

        [HttpPost("create")]
        public async Task<IActionResult> CreateChat([FromBody] CreateChatRequest request) => HandleResponse(await _chatService.CreateChatAsync(GetCurrentUserId(), request));

        [HttpDelete("{chatId}")]
        public async Task<IActionResult> DeleteChat(int chatId) => HandleResponse(await _chatService.DeleteChatAsync(chatId, GetCurrentUserId()));

        [HttpDelete("leave-chat/{chatId}")]
        public async Task<IActionResult> LeaveChat(int chatId) => HandleResponse(await _chatService.LeaveChatAsync(chatId, GetCurrentUserId()));

        [HttpPut("{chatId}/settings")]
        public async Task<IActionResult> UpdateChatSettings(int chatId, [FromBody] UpdateChatRequest request) => HandleResponse(await _chatService.UpdateChatSettingsAsync(chatId, request, GetCurrentUserId()));

        [HttpPost("{chatId}/upload-wallpaper")]
        public async Task<IActionResult> UploadWallpaper(int chatId, IFormFile wallpaperFile) => HandleResponse(await _chatService.UploadWallpaperAsync(chatId, wallpaperFile, GetCurrentUserId()));

        [HttpDelete("{chatId}/remove-wallpaper")]
        public async Task<IActionResult> RemoveWallpaper(int chatId) => HandleResponse(await _chatService.RemoveWallpaperAsync(chatId, GetCurrentUserId()));

        [HttpGet("{chatId}/users")]
        public async Task<IActionResult> GetChatUsers(int chatId) => HandleResponse(await _chatService.GetChatUsersAsync(chatId, GetCurrentUserId()));

        [HttpPost("add-user")]
        public async Task<IActionResult> AddUserToChat([FromBody] AddUserToChatRequest request) => HandleResponse(await _chatService.AddUserToChatAsync(request.ChatId, request.UserId, GetCurrentUserId()));

        [HttpDelete("remove-user")]
        public async Task<IActionResult> RemoveUserFromChat([FromQuery] int chatId, [FromQuery] string userId) => HandleResponse(await _chatService.RemoveUserFromChatAsync(chatId, userId, GetCurrentUserId()));

        [HttpGet("search-users")]
        public async Task<IActionResult> SearchUsers([FromQuery] string searchTerm, [FromQuery] int chatId) => HandleResponse(await _chatService.SearchUsersAsync(chatId, searchTerm, GetCurrentUserId()));

        [HttpGet("{chatId}/messages")]
        public async Task<IActionResult> GetChatMessages(int chatId) => HandleResponse(await _messageService.GetChatMessagesAsync(chatId, GetCurrentUserId()));

        [HttpPost("send-image")]
        [RequestSizeLimit(16 * 1024 * 1024)]
        public async Task<IActionResult> SendImage(
            [FromForm] int chatId,
            [FromForm] string? caption,
            [FromForm] List<string>? taggedLlamaIds,
            IFormFile imageFile)
        {
            if (imageFile == null)
                return BadRequest(new ApiResponse<object> { Success = false, Message = "Файл зображення обов'язковий" });

            return HandleResponse(await _messageService.SendImageMessageAsync(chatId, imageFile, caption, taggedLlamaIds, GetCurrentUserId()));
        }

        [HttpPost("delete-message")]
        public async Task<IActionResult> DeleteMessage([FromBody] DeleteMessageRequest request) => HandleResponse(await _messageService.DeleteMessageAsync(request.MessageId, request.DeleteForEveryone, GetCurrentUserId()));

        [HttpPost("{chatId}/mark-as-read")]
        public async Task<IActionResult> MarkMessagesAsRead(int chatId) => HandleResponse(await _messageService.MarkMessagesAsReadAsync(chatId, GetCurrentUserId()));

        [HttpGet("search-users-for-tagging")]
        public async Task<IActionResult> SearchUsersForTagging([FromQuery] string searchTerm, [FromQuery] int chatId) => HandleResponse(await _messageService.SearchUsersForTaggingAsync(chatId, searchTerm, GetCurrentUserId()));

        [HttpGet("check-message-state/{messageId}")]
        public async Task<IActionResult> CheckMessageState(int messageId) => HandleResponse(await _messageService.CheckMessageStateAsync(messageId, GetCurrentUserId()));
    }
}