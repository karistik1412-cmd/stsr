using CustomerOrderApi.Models;
using CustomerOrderApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CustomerOrderApi.Controllers
{
    /// <summary>
    /// Контроллер регистрации и JWT-аутентификации (защищён от перебора паролей с помощью Rate Limiting).
    /// В логах пароли и токены никогда не выводятся.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [EnableRateLimiting("fixed")]
    public class AuthController : ControllerBase
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly ITokenService _tokenService;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ILogger<AuthController> _logger;

        public AuthController(
            UserManager<IdentityUser> userManager,
            SignInManager<IdentityUser> signInManager,
            ITokenService tokenService,
            RoleManager<IdentityRole> roleManager,
            ILogger<AuthController> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _tokenService = tokenService;
            _roleManager = roleManager;
            _logger = logger;
        }

        /// <summary>
        /// Регистрация нового пользователя (роль User)
        /// </summary>
        [AllowAnonymous]
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest model)
        {
            var user = new IdentityUser
            {
                UserName = model.Email,
                Email = model.Email,
                EmailConfirmed = true
            };

            var result = await _userManager.CreateAsync(user, model.Password);
            if (!result.Succeeded)
            {
                return BadRequest(result.Errors);
            }

            const string defaultRole = "User";
            if (!await _roleManager.RoleExistsAsync(defaultRole))
            {
                await _roleManager.CreateAsync(new IdentityRole(defaultRole));
            }

            await _userManager.AddToRoleAsync(user, defaultRole);
            _logger.LogInformation("Зарегистрирован новый пользователь: {Email}", model.Email);

            return Ok(new { message = "User created successfully" });
        }

        /// <summary>
        /// Вход в систему и получение JWT-токена (для админа: admin@example.com / Admin123!)
        /// </summary>
        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest model)
        {
            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                _logger.LogWarning("Неудачная попытка входа (пользователь не найден): {Email}", model.Email);
                return Unauthorized(new { message = "Неверный email или пароль" });
            }

            var result = await _signInManager.CheckPasswordSignInAsync(user, model.Password, lockoutOnFailure: false);
            if (!result.Succeeded)
            {
                _logger.LogWarning("Неудачная попытка входа (неверный пароль): {Email}", model.Email);
                return Unauthorized(new { message = "Неверный email или пароль" });
            }

            var roles = await _userManager.GetRolesAsync(user);
            var token = _tokenService.CreateToken(user, roles);

            // Конфиденциальные данные (пароль и сгенерированный JWT) исключены из логов
            _logger.LogInformation("Успешный вход пользователя: {Email}", user.Email);

            return Ok(new
            {
                token,
                bearerHeader = $"Bearer {token}",
                userId = user.Id,
                email = user.Email,
                roles
            });
        }
    }
}
