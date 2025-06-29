using System.ComponentModel.DataAnnotations;
namespace BarbarosKs.Shared.DTOs.DTOs
{
    /// <summary>
    /// Yeni bir kullanıcı kaydı oluşturmak için istemciden gönderilen veri.
    /// </summary>
    public class RegisterRequestDto
    {
        [Required(ErrorMessage = "Kullanıcı adı boş olamaz.")]
        [MinLength(5, ErrorMessage = "Kullanıcı adı en az 5 karakter olmalıdır.")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-posta adresi boş olamaz.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre boş olamaz.")]
        [MinLength(6, ErrorMessage = "Şifre en az 6 karakter olmalıdır.")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre tekrarı boş olamaz.")]
        [Compare(nameof(Password), ErrorMessage = "Şifreler eşleşmiyor.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    /// <summary>
    /// Kullanıcı girişi için istemciden gönderilen veri.
    /// </summary>
    public class LoginRequestDto
    {
        [Required(ErrorMessage = "E-posta adresi boş olamaz.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre boş olamaz.")]
        public string Password { get; set; } = string.Empty;
    }

    /// <summary>
    /// Başarılı bir kimlik doğrulama işleminden sonra istemciye döndürülen tam yanıt.
    /// </summary>
    public class AuthResponseDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? Token { get; set; }
        public string? RefreshToken { get; set; }
        public CharacterSelectionDto? CharacterData { get; set; }
    }

    /// <summary>
    /// Access token'ı yenilemek için kullanılan istek.
    /// </summary>
    public class RefreshTokenRequestDto
    {
        [Required]
        public string Token { get; set; } = string.Empty;
        [Required]
        public string RefreshToken { get; set; } = string.Empty;
    }
}