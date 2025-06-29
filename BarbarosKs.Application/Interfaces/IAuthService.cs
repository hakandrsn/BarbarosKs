using BarbarosKs.Domain.Entities;

namespace BarbarosKs.Application.Interfaces;

public interface IAuthService
{
    /// <summary>
    ///     Kullanıcı kaydı yapar
    /// </summary>
    /// <param name="email">Kullanıcı e-posta adresi</param>
    /// <param name="password">Şifre</param>
    /// <param name="username"></param>
    /// <returns>Oluşturulan kullanıcı hesabı</returns>
    Task<Account?> RegisterAsync(string email, string password, string username);

    /// <summary>
    ///     Kullanıcı girişi yapar
    /// </summary>
    /// <param name="email">Kullanıcı e-posta adresi</param>
    /// <param name="password">Şifre</param>
    /// <returns>Kullanıcı hesabı veya null (başarısız durumda)</returns>
    Task<Account?> LoginAsync(string email, string password);

    /// <summary>
    ///     Şifreyi güvenli bir şekilde hashleme işlemi yapar
    /// </summary>
    /// <param name="password">Ham şifre</param>
    /// <returns>Hash'lenmiş şifre</returns>
    string HashPassword(string password);

    /// <summary>
    ///     Şifre doğrulama işlemi yapar
    /// </summary>
    /// <param name="password">Kullanıcının girdiği şifre</param>
    /// <param name="hashedPassword">Veritabanındaki hash'lenmiş şifre</param>
    /// <returns>Şifrenin doğru olup olmadığı</returns>
    bool VerifyPassword(string password, string hashedPassword);

    /// <summary>
    ///     Kullanıcı ID'sine göre hesap bilgilerini getirir
    /// </summary>
    /// <param name="userId">Kullanıcı ID'si</param>
    /// <returns>Kullanıcı hesabı veya null</returns>
    Task<Account?> GetAccountByIdAsync(Guid userId);

    /// <summary>
    ///     Kullanıcı e-posta adresine göre hesap bilgilerini getirir
    /// </summary>
    /// <param name="email">E-posta adresi</param>
    /// <returns>Kullanıcı hesabı veya null</returns>
    Task<Account?> GetAccountByEmailAsync(string? email);
}