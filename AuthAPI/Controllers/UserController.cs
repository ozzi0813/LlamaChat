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
    public class UserController : ControllerBase
    {
        private readonly IUserService _userService;

        public UserController(IUserService userService)
        {
            _userService = userService;
        }

        [HttpGet("current-user")]
        public async Task<IActionResult> GetCurrentUser()
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new ApiResponse<object> { Success = false, Message = "Користувач не авторизований" });
            }

            var result = await _userService.GetCurrentUserAsync(userId);

            if (!result.Success)
                return NotFound(result);

            return Ok(result);
        }

        [HttpGet("profile/{userId}")]
        public async Task<IActionResult> GetUserProfile(string userId)
        {
            var result = await _userService.GetUserProfileAsync(userId);

            if (!result.Success)
                return NotFound(result);

            return Ok(result);
        }

        [HttpPut("update-profile")]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileModel model)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new ApiResponse<object> { Success = false, Message = "Користувач не авторизований" });
            }

            var result = await _userService.UpdateProfileAsync(userId, model);

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpPut("update-llamaid")]
        public async Task<IActionResult> UpdateLlamaId([FromBody] UpdateLlamaIdModel model)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new ApiResponse<object> { Success = false, Message = "Користувач не авторизований" });
            }

            var result = await _userService.UpdateLlamaIdAsync(userId, model);

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpGet("search-users")]
        public async Task<IActionResult> SearchUsers([FromQuery] string searchTerm)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new ApiResponse<object> { Success = false, Message = "Користувач не авторизований" });
            }

            var result = await _userService.SearchUsersAsync(userId, searchTerm);

            return Ok(result);
        }

        [HttpGet("user-by-llamaid/{llamaId}")]
        public async Task<IActionResult> GetUserByLlamaId(string llamaId)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new ApiResponse<object> { Success = false, Message = "Користувач не авторизований" });
            }

            var result = await _userService.GetUserByLlamaIdAsync(userId, llamaId);

            if (!result.Success)
                return NotFound(result);

            return Ok(result);
        }
    }
}