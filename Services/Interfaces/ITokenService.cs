using abibas_back.Models;

namespace abibas_back.Services.Interfaces
{
    /// <summary>
    /// Контракт сервиса токенов
    /// </summary>
    public interface ITokenService
    {
        Task RemoveOldRefreshTokensAsync(UserItem user, CancellationToken ct = default);
        Task RemoveAllUserTokensAsync(long userId, CancellationToken ct = default);
    }
}
