using abibas_back.DTOs;
using abibas_back.Models;

namespace abibas_back.JWT.Interfaces
{
    /// <summary>
    /// Контракт JWT провайдера
    /// </summary>
    public interface IJWTProvider
    {
        string GenerateAccessToken(UserItem user);
        ValueTuple<string, RefreshTokenItem> GenerateRefreshToken(UserItem user, bool rememberMe);
    }
}
