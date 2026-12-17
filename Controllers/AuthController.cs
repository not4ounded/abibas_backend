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
        private readonly IJWTProvider _jwtProvider;
        private readonly ITokenService _tokenService;

        public AuthController(AppDbContext context, IJWTProvider jwtProvider, ITokenService tokenService)
        {
            _context = context;
            _jwtProvider = jwtProvider;
            _tokenService = tokenService;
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
            
            var item = await _context.UserItems.FirstOrDefaultAsync(i => i.Email == dto.Email || i.PhoneNum == dto.PhoneNum, ct);

            if (item is not null)
                return Ok("Если почта не занята, то код отправлен");

            if (dto.Email is not null)
                await GenerateAndSendCodeAsync(dto.Email, ct);
            else
                return BadRequest("Некорректные данные. Необходимо заполнить все обязательные поля");

            var hashedPassword = BCrypt.Net.BCrypt.HashPassword(dto.Password);

            var pendingRegItem = new PendingRegistrationItem
            {
                FirstName = dto.FirstName,
                LastName = dto.LastName,
                Email = dto.Email,
                PhoneNum = dto.PhoneNum,
                PasswordHash = hashedPassword,
                AgreeToTerms = dto.AgreeToTerms
            };

            var oldPending = await _context.PendingRegistrationsItems.Where(p => p.Email == dto.Email).ToListAsync(ct);
            _context.PendingRegistrationsItems.RemoveRange(oldPending);
            await _context.PendingRegistrationsItems.AddAsync(pendingRegItem, ct);
            await _context.SaveChangesAsync(ct);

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
        public async Task<IActionResult> CodeResend([FromBody] UserResetDTO dto, CancellationToken ct = default)
        {
            bool EmailFound = await _context.UserItems.AnyAsync(e => e.Email == dto.Email, ct);

            if (!EmailFound)
                await GenerateAndSendCodeAsync(dto.Email, ct);
         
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
            var otp = await _context.VerificationCodeItems.Where(x => x.Email == dto.Email && !x.IsInvalidated && x.ExpiresAt > DateTime.UtcNow)
                .OrderByDescending(x => x.Id)
                .FirstOrDefaultAsync(ct);

            if (otp is null)
                return NotFound("Пользователь не найден");

            var isCodeVerified = await VerifyOTPAsync(otp, dto.VerificationCode, ct);

            if (!isCodeVerified || await _context.UserItems.AnyAsync(e => e.Email == dto.Email, ct))
                return BadRequest("Неверный код верификации");

            await using var tx = await _context.Database.BeginTransactionAsync(ct);
            try
            {
                var pendingItem = await _context.PendingRegistrationsItems.FirstOrDefaultAsync(i => i.Email == dto.Email, ct);

                if (pendingItem is null)
                    return BadRequest("Заявка устарела, повторите регистрацию заново");

                var userItem = new UserItem
                {
                    FirstName = pendingItem.FirstName,
                    LastName = pendingItem.LastName,
                    Email = pendingItem.Email,
                    PhoneNum = pendingItem.PhoneNum,
                    PasswordHash = pendingItem.PasswordHash,
                    AgreeToTerms = pendingItem.AgreeToTerms,
                };

                _context.PendingRegistrationsItems.Remove(pendingItem);
                await _context.UserItems.AddAsync(userItem, ct);
                await _context.SaveChangesAsync(ct);

                string tokenString = _jwtProvider.GenerateAccessToken(userItem);
                var refreshToken = _jwtProvider.GenerateRefreshToken(userItem, false);

                _context.VerificationCodeItems.Remove(otp);
                await _context.RefreshTokenItems.AddAsync(refreshToken.Item2, ct);

                await _context.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);

                return Ok(new { AccessTokenResponse = tokenString, RefreshToken = refreshToken.Item1, expirationTime = refreshToken.Item2.ExpirationTime, message = "Пользователь успешно зарегистрирован" });
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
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
            var userItem = await _context.UserItems.FirstOrDefaultAsync(i => i.Email == dto.Login || i.PhoneNum == dto.Login, ct);

            if (userItem is null || !BCrypt.Net.BCrypt.Verify(dto.Password, userItem.PasswordHash))
                return Unauthorized("Неверное имя пользователя или пароль");

            await _tokenService.RemoveOldRefreshTokensAsync(userItem, ct);

            string tokenString = _jwtProvider.GenerateAccessToken(userItem);
            var refreshToken = _jwtProvider.GenerateRefreshToken(userItem, dto.RememberMe);

            await _context.RefreshTokenItems.AddAsync(refreshToken.Item2, ct);

            await _context.SaveChangesAsync(ct);

            return Ok(new { AccessTokenResponse = tokenString, RefreshToken = refreshToken.Item1, expirationTime = refreshToken.Item2.ExpirationTime, message = "Пользователь успешно авторизован" });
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
            var user = await _context.UserItems.FirstOrDefaultAsync(i => i.Email == dto.Email, ct);

            if (user is null)
                return Ok("Если аккаунт с указаной почтой существует, мы отправили на него инструкцию по смене пароля. \n" +
                    "Проверьте входящие и папку \"Спам\". (консоль)");

            // генерация токена для URL (смены пароля)
            string rawToken = RandomNumberGenerator.GetHexString(64);

            // хеширование токена
            byte[] hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
            string tokenHash = Convert.ToHexString(hashBytes);

            var resetToken = new PasswordResetTokenItem
            {
                UserId = user.Id,
                User = user,
                TokenHash = tokenHash,
                ExpiresAt = DateTime.UtcNow.AddMinutes(30),
            };

            await _context.PasswordResetTokenItems.AddAsync(resetToken, ct);
            await _context.SaveChangesAsync(ct);

            string baseUrl = $"{Request.Scheme}://{Request.Host}";
            string resetUrl = $"{baseUrl}/auth/reset-password?token={Uri.EscapeDataString(rawToken)}";

            Console.WriteLine($"[Email MOGG] Ссылка для сброса пароля: {resetUrl}");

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
            byte[] hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(dto.ResetToken));
            string tokenHash = Convert.ToHexString(hashBytes);
            
            var resetToken = await _context.PasswordResetTokenItems
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, ct);

            if (resetToken is null || resetToken.ExpiresAt < DateTime.UtcNow)
                return BadRequest("Недействительный или просроченный токен сброса пароля");

            var hashedPassword = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
            resetToken.User.PasswordHash = hashedPassword;

            await _tokenService.RemoveOldRefreshTokensAsync(resetToken.User, ct);

            string tokenString = _jwtProvider.GenerateAccessToken(resetToken.User);
            var refreshToken = _jwtProvider.GenerateRefreshToken(resetToken.User, false);

            await _context.RefreshTokenItems.AddAsync(refreshToken.Item2, ct);

            _context.PasswordResetTokenItems.Remove(resetToken);
            await _context.SaveChangesAsync(ct);

            return Ok(new { AccessTokenResponse = tokenString, refreshToken = refreshToken.Item1, expirationTime = refreshToken.Item2.ExpirationTime, message = "Пароль успешно изменен"});
        }

        /// <summary>
        /// ротация рефреш токена
        /// </summary>
        /// <param name="dto">DTO рефреш токена</param>
        /// <returns></returns>
        [HttpPost("refresh")]
        [EnableRateLimiting("IpRateLimit")]
        [SwaggerOperation(Description = "Ротация рефреш токена")]
        public async Task<IActionResult> UpdateRefreshToken([FromBody]RefreshTokenDTO dto, CancellationToken ct = default)
        {
            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(dto.Token)));
            var token = await _context.RefreshTokenItems
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.TokenHash == hash, ct);

            if (token is null || token.IsRevoked || token.ExpirationTime < DateTime.UtcNow)
            {
                return Unauthorized("Недействительный токен");
            }

            await _tokenService.RemoveOldRefreshTokensAsync(token.User, ct);

            token.IsRevoked = true;

            var accessToken = _jwtProvider.GenerateAccessToken(token.User);
            var refreshToken = _jwtProvider.GenerateRefreshToken(token.User, token.RememberMe);

            await _context.RefreshTokenItems.AddAsync(refreshToken.Item2, ct);
            await _context.SaveChangesAsync(ct);

            return Ok(new { AccessTokenResponse = accessToken, RefreshToken = refreshToken.Item1 });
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

        /// <summary>
        /// м/д генерации 6-ти знач. кода
        /// </summary>
        /// <param name="email">почта</param>
        /// <param name="ct">Cancellation token</param>
        /// <returns></returns>
        private async Task GenerateAndSendCodeAsync(string email, CancellationToken ct = default)
        {
            var oldCodes = await _context.VerificationCodeItems.Where(v => v.Email == email).ToListAsync(ct);
            _context.VerificationCodeItems.RemoveRange(oldCodes);
            var verificationCode = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
            var hashedCode = BCrypt.Net.BCrypt.HashPassword(verificationCode);
            var createdAt = DateTime.UtcNow;

            var verificationCodeItem = new VerificationCodeItem
            {
                Email = email,
                CodeHash = hashedCode,
                ExpiresAt = createdAt.AddMinutes(10),
                IsInvalidated = false
            };

            await _context.VerificationCodeItems.AddAsync(verificationCodeItem, ct);
            await _context.SaveChangesAsync(ct);

            Console.WriteLine($"[Email MOGG] Код верификации для {email}: {verificationCode}. Статус: [{verificationCodeItem.IsInvalidated}]");
        }

        /// <summary>
        /// м/д для верификации и проверки otp-кода на совпадение
        /// </summary>
        /// <param name="otp">итем 6-ти значного кода</param>
        /// <param name="inputCode">код введенный пользователем</param>
        /// <param name="ct">Cancellation token</param>
        /// <returns></returns>
        private async Task<bool> VerifyOTPAsync(VerificationCodeItem otp, string inputCode, CancellationToken ct = default)
        {
            const int maxAttempts = 5;

            if (otp.FailedAttempts >= maxAttempts)
                return false;

            if (otp.IsInvalidated == true)
                return false;

            if (!BCrypt.Net.BCrypt.Verify(inputCode, otp.CodeHash)) 
            {
                otp.FailedAttempts++;
                await _context.SaveChangesAsync(ct);
                return false;
            }
            else
            {
                otp.IsInvalidated = true;
                await _context.SaveChangesAsync(ct);
                return true;
            }
        }
    }
}
