using BarbarosKs.Domain.Entities;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.Shared.DTOs.DTOs;

namespace BarbarosKs.Application.Interfaces
{
    /// <summary>
    /// Kimlik doğrulama ve hesap yönetimi ile ilgili tüm operasyonları tanımlar.
    /// </summary>
    public interface IAuthService
    {
        /// <summary>
        /// Yeni bir kullanıcı hesabı ve ona bağlı bir oyuncu karakteri oluşturur.
        /// Bu işlem atomik bir transaction olarak gerçekleştirilmelidir.
        /// Başarılı kayıt sonrası token DÖNDÜRMEZ, kullanıcının ayrıca login olması gerekir.
        /// </summary>
        /// <param name="request">Kullanıcı adı, e-posta ve şifre içeren kayıt isteği DTO'su.</param>
        /// <returns>Oluşturulan hesabın temel bilgilerini içeren AccountDto.</returns>
        /// <summary>
        /// Yeni bir kullanıcı hesabı ve ona bağlı bir oyuncu karakteri oluşturur.
        /// Başarılı kayıt sonrası token DÖNDÜRMEZ. Sadece oluşturulan hesabın temel bilgilerini döner.
        /// </summary>
        /// <param name="request">Kullanıcı adı, e-posta ve şifre içeren kayıt isteği DTO'su.</param>
        /// <returns>Oluşturulan hesabın temel bilgilerini içeren AccountDto veya hata durumunda null.</returns>
        Task<AccountDto?> RegisterAsync(RegisterRequestDto request);

        /// <summary>
        /// Kullanıcının e-posta ve şifresini doğrular ve başarılı olursa, token ve karakter seçim verilerini döndürür.
        /// </summary>
        /// <param name="request">E-posta ve şifre içeren giriş isteği DTO'su.</param>
        /// <returns>Token ve CharacterSelectionDto içeren tam bir kimlik doğrulama yanıtı veya hata durumunda null.</returns>
        Task<AuthResponseDto?> LoginAsync(LoginRequestDto request);

        /// <summary>
        /// Süresi dolmuş bir access token'ı, geçerli bir refresh token kullanarak yeniler.
        /// </summary>
        /// <param name="request">Eski token ve refresh token içeren DTO.</param>
        /// <returns>Yeni token'ları içeren bir kimlik doğrulama yanıtı.</returns>
        Task<AuthResponseDto?> RefreshTokenAsync(RefreshTokenRequestDto request);
    }
}