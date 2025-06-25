using BarbarosKs.Domain.Entities;

namespace BarbarosKs.Application.Interfaces;

public interface ITokenService
{
    /// <summary>
    ///     Kullanıcı için JWT token oluşturur
    /// </summary>
    /// <param name="user">Kullanıcı hesabı</param>
    /// <returns>JWT token</returns>
    string GenerateJwtToken(Account? user);

    /// <summary>
    ///     JWT token'ı doğrular ve kullanıcı ID'sini döndürür
    /// </summary>
    /// <param name="token">JWT token</param>
    /// <returns>Kullanıcı ID'si veya null (geçersiz token durumunda)</returns>
    Guid? ValidateJwtToken(string token);

    /// <summary>
    ///     Yenileme token'ı oluşturur
    /// </summary>
    /// <param name="userId">Kullanıcı ID'si</param>
    /// <returns>Yenileme token'ı</returns>
    string GenerateRefreshToken();

    /// <summary>
    ///     Token'dan kullanıcı bilgilerini çıkarır
    /// </summary>
    /// <param name="token">JWT token</param>
    /// <returns>Kullanıcı e-posta adresi veya null (geçersiz token durumunda)</returns>
    string? GetEmailFromToken(string token);
}