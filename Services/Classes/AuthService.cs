using abibas_back.DTOs;
using abibas_back.JWT;
using abibas_back.JWT.Interfaces;
using abibas_back.Models;
using abibas_back.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace abibas_back.Services.Classes
{
    /// <summary>
    /// Сервис бизнес логики авторизации
    /// </summary>
    public class AuthService : IAuthService
    {
        private readonly AppDbContext _context;
        private readonly IJWTProvider _jwtProvider;
        private readonly ITokenService _tokenService;

        public AuthService(AppDbContext context, IJWTProvider jwtProvider, ITokenService tokenService)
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
        public async Task<Result<string>> UserInitRegisterAsync(UserInitRegisterDTO dto, CancellationToken ct = default)
        {
            var item = await _context.UserItems.FirstOrDefaultAsync(i => i.Email == dto.Email || i.PhoneNum == dto.PhoneNum, ct);

            if (item is not null)
                return Result<string>.Ok("Если почта не занята, то код отправлен");

            if (dto.Email is not null)
                await GenerateAndSendCodeAsync(dto.Email, ct);
            else
                return Result<string>.Fail("Некорректные данные. Необходимо заполнить все обязательные поля");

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
            return Result<string>.Ok("успех");
        }

        /// <summary>
        /// Регистрация (2 шаг)
        /// </summary>
        /// <param name="dto">DTO с данными пользователя</param>
        /// <param name="ct">Cancellation token</param>
        /// <returns></returns>
        public async Task<Result<TokenServiceResponseDTO>> UserCompleteRegisterAsync(UserCompleteRegisterDTO dto, CancellationToken ct = default)
        {
            var otp = await _context.VerificationCodeItems.Where(x => x.Email == dto.Email && !x.IsInvalidated && x.ExpiresAt > DateTime.UtcNow)
                .OrderByDescending(x => x.Id)
                .FirstOrDefaultAsync(ct);

            if (otp is null)
                return Result<TokenServiceResponseDTO>.Fail("Пользователь не найден", 404);

            var isCodeVerified = await VerifyOTPAsync(otp, dto.VerificationCode, ct);

            if (!isCodeVerified || await _context.UserItems.AnyAsync(e => e.Email == dto.Email, ct))
                return Result<TokenServiceResponseDTO>.Fail("Неверный код верификации");

            await using var tx = await _context.Database.BeginTransactionAsync(ct);
            try
            {
                var pendingItem = await _context.PendingRegistrationsItems.FirstOrDefaultAsync(i => i.Email == dto.Email, ct);

                if (pendingItem is null)
                    return Result<TokenServiceResponseDTO>.Fail("Заявка устарела, повторите регистрацию заново");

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

                return Result<TokenServiceResponseDTO>.Ok(new TokenServiceResponseDTO { 
                        AccessToken = tokenString, 
                        RefreshToken = refreshToken.Item1, 
                        expTime = refreshToken.Item2.ExpirationTime,
                        Message = "Пользователь успешно зарегистрирован"
                });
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
        public async Task<Result<TokenServiceResponseDTO>> UserLoginAsync(UserLoginDTO dto, CancellationToken ct = default)
        {
            var userItem = await _context.UserItems.FirstOrDefaultAsync(i => i.Email == dto.Login || i.PhoneNum == dto.Login, ct);

            if (userItem is null || !BCrypt.Net.BCrypt.Verify(dto.Password, userItem.PasswordHash))
                return Result<TokenServiceResponseDTO>.Fail("Неверное имя пользователя или пароль", 401);

            await _tokenService.RemoveOldRefreshTokensAsync(userItem, ct);

            string tokenString = _jwtProvider.GenerateAccessToken(userItem);
            var refreshToken = _jwtProvider.GenerateRefreshToken(userItem, dto.RememberMe);

            await _context.RefreshTokenItems.AddAsync(refreshToken.Item2, ct);

            await _context.SaveChangesAsync(ct);

            return Result<TokenServiceResponseDTO>.Ok(new TokenServiceResponseDTO
            {
                AccessToken = tokenString,
                RefreshToken = refreshToken.Item1,
                expTime = refreshToken.Item2.ExpirationTime,
                Message = "Пользователь успешно Авторизован"
            });
        }

        /// <summary>
        /// Сброс пароля
        /// </summary>
        /// <param name="dto">DTO с почтой</param>
        /// <param name="ct">Cancellation token</param>
        /// <returns></returns>
        public async Task<Result<string>> SendResetPasswordURLAsync(HttpRequest request, UserResetDTO dto, CancellationToken ct = default)
        {
            var user = await _context.UserItems.FirstOrDefaultAsync(i => i.Email == dto.Email, ct);

            if (user is null)
                return Result<string>.Ok("Если аккаунт с указаной почтой существует, мы отправили на него инструкцию по смене пароля. \n" +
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

            string baseUrl = $"{request.Scheme}://{request.Host}";
            string resetUrl = $"{baseUrl}/auth/reset-password?token={Uri.EscapeDataString(rawToken)}";

            Console.WriteLine($"[Email MOGG] Ссылка для сброса пароля: {resetUrl}");

            return Result<string>.Ok("Если аккаунт с указаной почтой существует, мы отправили на него инструкцию по смене пароля. \n" +
                    "Проверьте входящие и папку \"Спам\". (консоль)");
        }

        /// <summary>
        /// эндпоинт смены пароля
        /// </summary>
        /// <param name="dto">DTO со сменой пароля (с валидацией)</param>
        /// <param name="ct">Cancellation token</param>
        /// <returns></returns>
        public async Task<Result<TokenServiceResponseDTO>> ResetPasswordAsync(ResetPasswordDTO dto, CancellationToken ct = default)
        {
            byte[] hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(dto.ResetToken));
            string tokenHash = Convert.ToHexString(hashBytes);

            var resetToken = await _context.PasswordResetTokenItems
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, ct);

            if (resetToken is null || resetToken.ExpiresAt < DateTime.UtcNow)
                return Result<TokenServiceResponseDTO>.Fail("Недействительный или просроченный токен сброса пароля");

            var hashedPassword = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
            resetToken.User.PasswordHash = hashedPassword;

            await _tokenService.RemoveOldRefreshTokensAsync(resetToken.User, ct);

            string tokenString = _jwtProvider.GenerateAccessToken(resetToken.User);
            var refreshToken = _jwtProvider.GenerateRefreshToken(resetToken.User, false);

            await _context.RefreshTokenItems.AddAsync(refreshToken.Item2, ct);

            _context.PasswordResetTokenItems.Remove(resetToken);
            await _context.SaveChangesAsync(ct);

            return Result<TokenServiceResponseDTO>.Ok(new TokenServiceResponseDTO
            {
                AccessToken = tokenString,
                RefreshToken = refreshToken.Item1,
                expTime = refreshToken.Item2.ExpirationTime,
                Message = "Пароль успешно изменен"
            });
        }

        /// <summary>
        /// ротация рефреш токена
        /// </summary>
        /// <param name="dto">DTO рефреш токена</param>
        /// <returns></returns>
        public async Task<Result<ServiceUpdateRefreshTokenDTO>> UpdateRefreshToken(RefreshTokenDTO dto, CancellationToken ct = default)
        {
            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(dto.Token)));
            var token = await _context.RefreshTokenItems
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.TokenHash == hash, ct);

            if (token is null || token.IsRevoked || token.ExpirationTime < DateTime.UtcNow)
            {
                return Result<ServiceUpdateRefreshTokenDTO>.Fail("Недействительный токен");
            }

            await _tokenService.RemoveOldRefreshTokensAsync(token.User, ct);

            token.IsRevoked = true;

            var accessToken = _jwtProvider.GenerateAccessToken(token.User);
            var refreshToken = _jwtProvider.GenerateRefreshToken(token.User, token.RememberMe);

            await _context.RefreshTokenItems.AddAsync(refreshToken.Item2, ct);
            await _context.SaveChangesAsync(ct);

            return Result<ServiceUpdateRefreshTokenDTO>.Ok(new ServiceUpdateRefreshTokenDTO
            {
                AccessToken = accessToken,
                RefreshToken = refreshToken.Item1
            });
        }

        /// <summary>
        /// Повторная отправка 6-ти знач. кода 
        /// </summary>
        /// <param name="dto">DTO с почтой</param>
        /// <param name="ct">Cancellation token</param>
        /// <returns></returns>
        public async Task<Result<string>> CodeResendAsync(UserResetDTO dto, CancellationToken ct = default)
        {
            bool EmailFound = await _context.UserItems.AnyAsync(e => e.Email == dto.Email, ct);

            if (!EmailFound)
                await GenerateAndSendCodeAsync(dto.Email, ct);

            return Result<string>.Ok("Успех");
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
