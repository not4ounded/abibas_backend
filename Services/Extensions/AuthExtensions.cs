using System.Security.Claims;

namespace abibas_back.Services.Extensions
{
    /// <summary>
    /// Extension-ы для авторизации
    /// </summary>
    public static class AuthExtensions
    {
        /// <summary>
        /// Extension для получения ID из JWT
        /// </summary>
        /// <param name="user"></param>
        /// <returns></returns>
        public static long GetUserId(this ClaimsPrincipal user)
        {
            var userTokenId = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");

            if (string.IsNullOrEmpty(userTokenId) || !long.TryParse(userTokenId, out var userId))
                return -1;

            return userId;
        }
    }
}
