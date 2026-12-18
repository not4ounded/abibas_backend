using abibas_back.DTOs;
using abibas_back.JWT.Interfaces;
using abibas_back.Models;
using abibas_back.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Swashbuckle.AspNetCore.Annotations;
using System.Security.Cryptography;
using System.Text;

namespace abibas_back.Controllers
{
    /// <summary>
    /// Контроллер авторизации
    /// </summary>
    [ApiController]
    [Route("auth")] // /auth/values
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IAuthService _authService;

        public AuthController(AppDbContext context, IAuthService authService)
        {
            _context = context;
            _authService = authService;
        }

        /// <summary>
        /// Регистрация (1 шаг)
        /// </summary>
        /// <param name="dto">DTO с полями пользователя</param>
        /// <param name="ct">Cancellation token</param>
        /// <returns></returns>
        [HttpPost("register/init")]
        [EnableRateLimiting("IpRateLimit")]
        [SwaggerOperation(Description = "Инициализация регистрации пользователя")]
        public async Task<IActionResult> UserInitRegisterAsync([FromBody] UserInitRegisterDTO dto, CancellationToken ct = default)
        {
            if (dto is null)
                return BadRequest("Некорректные данные. Необходимо заполнить все обязательные поля");
            
            var result = await _authService.UserInitRegisterAsync(dto, ct);

            if (!result.IsSuccess)
                return StatusCode(result.StatusCode ?? 400, new { result.Error });

            return Ok(new { message = "Если почта не занята, то код отправлен" });
        }

        /// <summary>
        /// Повторная отправка 6-ти знач. кода 
        /// </summary>
        /// <param name="dto">DTO с почтой</param>
        /// <param name="ct">Cancellation token</param>
        /// <returns></returns>
        [HttpPost("register/resend")]
        [EnableRateLimiting("IpRateLimit")]
        [SwaggerOperation(Description = "Повторная отправка кода верификации")]
        public async Task<IActionResult> CodeResendAsync([FromBody] UserResetDTO dto, CancellationToken ct = default)
        {
            await _authService.CodeResendAsync(dto, ct);
            return Ok(new { message = "Если почта не занята, то код отправлен" });
        }

        /// <summary>
        /// Регистрация (2 шаг)
        /// </summary>
        /// <param name="dto">DTO с данными пользователя</param>
        /// <param name="ct">Cancellation token</param>
        /// <returns></returns>
        [HttpPost("register/complete")]
        [EnableRateLimiting("IpRateLimit")]
        [SwaggerOperation(Description = "Завершение регистрации пользователя")]
        public async Task<IActionResult> UserCompleteRegister([FromBody] UserCompleteRegisterDTO dto, CancellationToken ct = default)
        {
            var result = await _authService.UserCompleteRegisterAsync(dto, ct);

            if (!result.IsSuccess)
                return StatusCode(result.StatusCode ?? 400, new { result.Error });

            return Ok(new TokenServiceResponseDTO { 
                AccessToken = result.Value.AccessToken, 
                RefreshToken = result.Value.RefreshToken, 
                expTime = result.Value.expTime, 
                Message = result.Value.Message });
        }

        /// <summary>
        /// логин
        /// </summary>
        /// <param name="dto">логин DTO</param>
        /// <param name="ct">Cancellation token</param>
        /// <returns></returns>
        [HttpPost("login")]
        [EnableRateLimiting("IpRateLimit")]
        [SwaggerOperation(Description = "Вход пользователя")]
        public async Task<IActionResult> UserLoginAsync([FromBody] UserLoginDTO dto, CancellationToken ct = default)
        {
            var result = await _authService.UserLoginAsync(dto, ct);

            if (!result.IsSuccess)
                return StatusCode(result.StatusCode ?? 400, new { result.Error });

            return Ok(new TokenServiceResponseDTO
            {
                AccessToken = result.Value.AccessToken,
                RefreshToken = result.Value.RefreshToken,
                expTime = result.Value.expTime,
                Message = result.Value.Message
            });
        }

        /// <summary>
        /// Сброс пароля
        /// </summary>
        /// <param name="dto">DTO с почтой</param>
        /// <param name="ct">Cancellation token</param>
        /// <returns></returns>
        [HttpPost("forgot-password")]
        [EnableRateLimiting("IpRateLimit")]
        [SwaggerOperation(Description = "Отправка ссылки для сброса пароля")]
        public async Task<IActionResult> SendResetPasswordURLAsync([FromBody] UserResetDTO dto, CancellationToken ct = default)
        {
            var result = await _authService.SendResetPasswordURLAsync(Request, dto, ct);

            if (!result.IsSuccess)
                return StatusCode(result.StatusCode ?? 400, new { result.Error });

            return Ok("Если аккаунт с указаной почтой существует, мы отправили на него инструкцию по смене пароля. \n" +
                    "Проверьте входящие и папку \"Спам\". (консоль)");
        }

        /// <summary>
        /// эндпоинт смены пароля
        /// </summary>
        /// <param name="dto">DTO со сменой пароля (с валидацией)</param>
        /// <param name="ct">Cancellation token</param>
        /// <returns></returns>
        [HttpPatch("reset-password")]
        [SwaggerOperation(Description = "Сброс пароля")]
        public async Task<IActionResult> ResetPasswordAsync([FromBody] ResetPasswordDTO dto, CancellationToken ct = default)
        {
            var result = await _authService.ResetPasswordAsync(dto, ct);

            if (!result.IsSuccess)
                return StatusCode(result.StatusCode ?? 400, new { result.Error });

            return Ok(new TokenServiceResponseDTO
            {
                AccessToken = result.Value.AccessToken,
                RefreshToken = result.Value.RefreshToken,
                expTime = result.Value.expTime,
                Message = result.Value.Message
            });
        }

        /// <summary>
        /// ротация рефреш токена
        /// </summary>
        /// <param name="dto">DTO рефреш токена</param>
        /// <returns></returns>
        [HttpPost("refresh")]
        [EnableRateLimiting("IpRateLimit")]
        [SwaggerOperation(Description = "Ротация рефреш токена")]
        public async Task<IActionResult> UpdateRefreshToken([FromBody] RefreshTokenDTO dto, CancellationToken ct = default)
        {
            var result = await _authService.UpdateRefreshToken(dto, ct);

            if (!result.IsSuccess)
                return StatusCode(result.StatusCode ?? 400, new { result.Error });

            return Ok(new ServiceUpdateRefreshTokenDTO
            {
                AccessToken = result.Value.AccessToken,
                RefreshToken = result.Value.RefreshToken
            });
        }

        /// <summary>
        /// выход из аккаунта (обнуление рефреша)
        /// </summary>
        /// <param name="dto">DTO рефреш токена</param>
        /// <returns></returns>
        [HttpPost("logout")]
        [SwaggerOperation(Description = "Выход из аккаунта (обнуление рефреша [Stateful])")]
        public async Task<IActionResult> LogoutAsync([FromBody] RefreshTokenDTO dto, CancellationToken ct = default)
        {
            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(dto.Token)));
            var token = await _context.RefreshTokenItems.FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
            
            if (token is null) 
                return NoContent();
            else if (token is not null && !token.IsRevoked)
            {
                token.IsRevoked = true;
                await _context.SaveChangesAsync(ct);
                return Ok("Вы вышли из аккаунта [token is revoked]");
            }

            return Ok("Вы вышли из аккаунта");
        }
    }
}
