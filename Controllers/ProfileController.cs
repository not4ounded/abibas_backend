using abibas_back.DTOs;
using abibas_back.Models;
using abibas_back.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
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
                PhoneNum = user.PhoneNum
            };

            return Ok(profileResponse);
        }

        /// <summary>
        /// апдейт личной инф. юзера
        /// </summary>
        /// <returns></returns>
        [HttpPut("edit")]
        [Authorize]
        public async Task<IActionResult> UpdateUser([FromBody] UserProfileUpdateDTO dto)
        {
            var userTokenId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            
            if (string.IsNullOrEmpty(userTokenId) || !long.TryParse(userTokenId, out var userId))
                return Unauthorized("Сессия недействительна");

            var user = await _context.UserItems.FirstOrDefaultAsync(u => u.Id == userId);
            if (user is null) return NotFound("Пользователь не найден");

            bool emailChanged = user.Email != dto.Email;
            
            user.FirstName = dto.FirstName;
            user.LastName = dto.LastName;
            user.PhoneNum = dto.PhoneNum;

            if (emailChanged)
            {
                if (await _context.UserItems.AnyAsync(u => u.Email == dto.Email && u.Id != userId))
                    return BadRequest("Этот Email уже используется");

                user.Email = dto.Email;

                await _tokenService.RemoveAllUserTokensAsync(userId);

                return Ok(new { message = "Данные успешно изменены. Пожалуйста, повторите вход", requiresLogin = emailChanged });
            }

            await _context.SaveChangesAsync();

            return Ok(new { message = "Данные успешно изменены."});
        }


        //[HttpDelete("remove")]
        //[Authorize]
        //public async Task<IActionResult> RemoveUser([FromBody] UserProfileDeleteDTO dto)
        //{
        //    var userTokenId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

        //    if (string.IsNullOrEmpty(userTokenId) || !long.TryParse(userTokenId, out long userId))
        //        return Unauthorized("Сессия недействительна");

        //    var user = await _context.UserItems.FirstOrDefaultAsync(u => u.Id == userId);
        //    if (user is null) return NotFound("Пользователь не найден");

        //    var isVerified = BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash);

        //    if (!isVerified) return BadRequest("Неверный пароль");

        //    await _context.RefreshTokenItems.Where(t => t.UserId == userId).ExecuteDeleteAsync();
        //    await _context.PasswordResetTokenItems.Where(t => t.UserId == userId).ExecuteDeleteAsync();
        //    await _context.
        //}
    }
}
