using abibas_back.DTOs;
using abibas_back.Services.Classes;
using Microsoft.AspNetCore.Mvc;

namespace abibas_back.Services.Interfaces
{
    /// <summary>
    /// контракт сервиса авторизации
    /// </summary>
    public interface IAuthService
    {
        Task<Result<string>> UserInitRegisterAsync(UserInitRegisterDTO dto, CancellationToken ct = default);
        Task<Result<TokenServiceResponseDTO>> UserCompleteRegisterAsync(UserCompleteRegisterDTO dto, CancellationToken ct = default);
        Task<Result<TokenServiceResponseDTO>> UserLoginAsync(UserLoginDTO dto, CancellationToken ct = default);
        Task<Result<string>> SendResetPasswordURLAsync(HttpRequest request, UserResetDTO dto, CancellationToken ct = default);
        Task<Result<TokenServiceResponseDTO>> ResetPasswordAsync(ResetPasswordDTO dto, CancellationToken ct = default);
        Task<Result<ServiceUpdateRefreshTokenDTO>> UpdateRefreshToken(RefreshTokenDTO dto, CancellationToken ct = default);
        Task<Result<string>> CodeResendAsync(UserResetDTO dto, CancellationToken ct = default);
    }
}
