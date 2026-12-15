using abibas_back.DTOs;
using abibas_back.Models;
using abibas_back.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Swashbuckle.AspNetCore.Annotations;
using System.Security.Claims;

namespace abibas_back.Controllers
{
    /// <summary>
    /// контроллер профиля
    /// </summary>
    [ApiController]
    [Route("profile")]
    public class ProfileController : ControllerBase
    {
        public readonly AppDbContext _context;
        public readonly ITokenService _tokenService;

        public ProfileController(AppDbContext context, ITokenService tokenService)
        {
            _context = context;
            _tokenService = tokenService;
        }

        /// <summary>
        /// Получение инфы профиля юзера
        /// </summary>
        /// <returns></returns>
        [HttpGet("me")]
        [Authorize]
        [SwaggerOperation(Description = "Получение информации о профиле пользователя (JWT)")]
        public async Task<ActionResult<UserProfileResponseDTO>> GetUserProfile()
        {
            var userTokenId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

            // Проверка, что строка не пуста или не парсится в лонг
            if (string.IsNullOrEmpty(userTokenId) || !long.TryParse(userTokenId, out var userId))
                return Unauthorized("Сессия недействительна");

            var user = await _context.UserItems.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);

            if (user is null)
                return NotFound("Пользователь не найден");

            var profileResponse = new UserProfileResponseDTO
            {
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email,
                PhoneNum = user.PhoneNum,
                CreatedAt = user.CreatedAt
            };

            return Ok(profileResponse);
        }

        /// <summary>
        /// апдейт личной инф. юзера
        /// </summary>
        /// <param name="dto">DTO с данными профиля</param>
        /// <returns></returns>
        [HttpPut("edit")]
        [Authorize]
        [SwaggerOperation(Description = "Обновление информации о профиле пользователя (JWT)")]
        public async Task<IActionResult> UpdateUser([FromBody] UserProfileUpdateDTO dto)
        {
            var userTokenId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            
            if (string.IsNullOrEmpty(userTokenId) || !long.TryParse(userTokenId, out var userId))
                return Unauthorized("Сессия недействительна");

            var user = await _context.UserItems.FirstOrDefaultAsync(u => u.Id == userId);
            if (user is null) return NotFound("Пользователь не найден");

            bool emailChanged = user.Email.ToLower() != dto.Email.ToLower().Trim();
            
            user.FirstName = dto.FirstName;
            user.LastName = dto.LastName;
            user.PhoneNum = dto.PhoneNum;

            if (emailChanged)
            {
                if (await _context.UserItems.AnyAsync(u => u.Email.ToLower() == dto.Email.ToLower() && u.Id != userId))
                    return BadRequest("Этот Email уже используется");

                user.Email = dto.Email.ToLower();
            }

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                if (emailChanged)
                    await _tokenService.RemoveAllUserTokensAsync(userId);

                await _context.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }

            if (emailChanged)
                return Ok(new { message = "Данные успешно изменены. Пожалуйста, повторите вход", requiresLogin = emailChanged });
            else
                return Ok(new { message = "Данные успешно изменены."});
        }

        /// <summary>
        /// Удаление аккаунта пользователя
        /// </summary>
        /// <param name="dto">DTO с паролем для подтверждения удаления</param>
        /// <returns></returns>
        [HttpDelete("remove")]
        [Authorize]
        [SwaggerOperation(Description = "Удаление аккаунта пользователя (JWT)")]
        public async Task<IActionResult> RemoveUser([FromBody] UserProfileDeleteDTO dto)
        {
            var userTokenId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

            if (string.IsNullOrEmpty(userTokenId) || !long.TryParse(userTokenId, out long userId))
                return Unauthorized("Сессия недействительна");

            var user = await _context.UserItems.FirstOrDefaultAsync(u => u.Id == userId);
            if (user is null) return NotFound("Пользователь не найден");

            var isVerified = BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash);

            if (!isVerified) return BadRequest("Неверный пароль");

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                // все таблицы в которых есть айди юзера
                await _context.RefreshTokenItems.Where(t => t.UserId == userId).ExecuteDeleteAsync();
                await _context.PasswordResetTokenItems.Where(t => t.UserId == userId).ExecuteDeleteAsync();
                await _context.OrderItems.Where(i => i.UserItemId == userId).ExecuteDeleteAsync();
                await _context.PaymentMethods.Where(m => m.UserItemId == userId).ExecuteDeleteAsync();
                await _context.CommentItems.Where(c => c.UserItemId == userId).ExecuteDeleteAsync();
                await _context.CheckoutItems.Where(c => c.UserItemId == userId).ExecuteDeleteAsync();
                await _context.CartItems.Where(c => c.UserItemId == userId).ExecuteDeleteAsync();

                _context.UserItems.Remove(user);

                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                return Ok(new { message = "Аккаунт успешно удален" });
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        }
    }
}
