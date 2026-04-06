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
    public class ContactController : ControllerBase
    {
        private readonly IContactService _contactService;

        public ContactController(IContactService contactService)
        {
            _contactService = contactService;
        }

        private string? GetCurrentUserId()
        {
            return User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        }

        [HttpPost("add")]
        public async Task<IActionResult> AddContact([FromBody] AddContactRequest request)
        {
            var currentUserId = GetCurrentUserId();
            if (string.IsNullOrEmpty(currentUserId))
                return Unauthorized(new ApiResponse<object> { Success = false, Message = "Користувач не авторизований" });

            var result = await _contactService.AddContactAsync(currentUserId, request);

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpGet("my-contacts")]
        public async Task<IActionResult> GetMyContacts()
        {
            var currentUserId = GetCurrentUserId();
            if (string.IsNullOrEmpty(currentUserId))
                return Unauthorized(new ApiResponse<object> { Success = false, Message = "Користувач не авторизований" });

            var result = await _contactService.GetMyContactsAsync(currentUserId);

            return Ok(result);
        }

        [HttpDelete("remove/{contactUserId}")]
        public async Task<IActionResult> RemoveContact(string contactUserId)
        {
            var currentUserId = GetCurrentUserId();
            if (string.IsNullOrEmpty(currentUserId))
                return Unauthorized(new ApiResponse<object> { Success = false, Message = "Користувач не авторизований" });

            var result = await _contactService.RemoveContactAsync(currentUserId, contactUserId);

            if (!result.Success)
                return NotFound(result);

            return Ok(result);
        }

        [HttpGet("search-users")]
        public async Task<IActionResult> SearchUsers([FromQuery] string searchTerm)
        {
            var currentUserId = GetCurrentUserId();
            if (string.IsNullOrEmpty(currentUserId))
                return Unauthorized(new ApiResponse<object> { Success = false, Message = "Користувач не авторизований" });

            var result = await _contactService.SearchUsersAsync(currentUserId, searchTerm);

            return Ok(result);
        }
    }
}