using Microsoft.AspNetCore.Mvc;
using AuthAPI.Models;
using AuthAPI.Services;

namespace AuthAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterModel model)
        {
            var result = await _authService.RegisterAsync(model);

            if (!result.Success)
            {
                if (result.Message.Contains("вже існує") || result.Message.Contains("зайнятий"))
                    return BadRequest(result);

                return StatusCode(500, result);
            }

            return Ok(result);
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginModel model)
        {
            var result = await _authService.LoginAsync(model);

            if (!result.Success)
            {
                if (result.Message.Contains("Невірний email або пароль"))
                    return Unauthorized(result);

                return StatusCode(500, result);
            }

            return Ok(result);
        }
    }
}