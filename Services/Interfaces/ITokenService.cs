using abibas_back.Models;
using Microsoft.EntityFrameworkCore;

namespace abibas_back.Services.Interfaces
{
    public interface ITokenService
    {
        Task RemoveOldRefreshTokensAsync(UserItem user);
        Task RemoveAllUserTokensAsync(long userId);
    }
}
