using abibas_back.Models;
using abibas_back.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace abibas_back.Services.Classes
{
    public class TokenService : ITokenService
    {
        private readonly AppDbContext _context;

        public TokenService(AppDbContext context) => _context = context;

        /// <summary>
        /// м/д удаления невалидных рефреш токенов
        /// </summary>
        /// <param name="user">итем пользователя</param>
        public async Task RemoveOldRefreshTokensAsync(UserItem user)
        {
            await _context.RefreshTokenItems
                .Where(t => t.UserId == user.Id 
                       && (t.IsRevoked || t.ExpirationTime < DateTime.UtcNow))
                .ExecuteDeleteAsync();
        }

        /// <summary>
        /// принудительный отзыв всех рефреш токенов
        /// </summary>
        /// <param name="userId">айди юзера</param>
        /// <returns></returns>
        public async Task RemoveAllUserTokensAsync(long userId)
        {
            await _context.RefreshTokenItems
                .Where(u => u.UserId == userId)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.IsRevoked, p => true));
        }
    }
}
