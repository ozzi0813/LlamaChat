using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using AuthAPI.Models;
using System.Security.Claims;
using AuthAPI.Services;
namespace AuthAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class AvatarController : ControllerBase
    {
        private readonly IAvatarService _avatarService;
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<AvatarController> _logger;

        public AvatarController(IAvatarService avatarService, IWebHostEnvironment environment, ILogger<AvatarController> logger)
        {
            _avatarService = avatarService;
            _environment = environment;
            _logger = logger;
        }

        private string? GetCurrentUserId()
        {
            return User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        }

        [HttpPost("upload")]
        public async Task<IActionResult> UploadAvatar([FromForm] SetAvatarRequest request)
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Unauthorized(new AvatarResponse { Success = false, Message = "Користувач не авторизований" });

            if (request.AvatarFile == null)
                return BadRequest(new AvatarResponse { Success = false, Message = "Файл не вибрано" });

            var result = await _avatarService.UploadAvatarAsync(userId, request.AvatarFile);

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpDelete("remove")]
        public async Task<IActionResult> RemoveAvatar()
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Unauthorized(new AvatarResponse { Success = false, Message = "Користувач не авторизований" });

            var result = await _avatarService.RemoveAvatarAsync(userId);

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpGet("{fileName}")]
        [AllowAnonymous]
        public IActionResult GetAvatar(string fileName)
        {
            try
            {
                var avatarsFolder = Path.Combine(_environment.WebRootPath, "avatars");
                var filePath = Path.Combine(avatarsFolder, fileName);

                if (!System.IO.File.Exists(filePath))
                {
                    _logger.LogWarning($"Avatar file not found: {fileName}");
                    return NotFound();
                }

                var fileBytes = System.IO.File.ReadAllBytes(filePath);
                var contentType = GetContentType(filePath);

                return File(fileBytes, contentType);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting avatar: {FileName}", fileName);
                return NotFound();
            }
        }

        private string GetContentType(string path)
        {
            var extension = Path.GetExtension(path).ToLowerInvariant();
            return extension switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".webp" => "image/webp",
                _ => "application/octet-stream"
            };
        }
    }
}