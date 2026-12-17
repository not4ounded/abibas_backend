using System.Security.Claims;

namespace abibas_back.Services.Interfaces
{
    public interface IAuthService
    {
        static string GetUserId(ClaimsPrincipal user);
    }
}
