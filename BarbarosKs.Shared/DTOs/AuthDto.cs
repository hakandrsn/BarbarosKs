using System;
using System.Collections.Generic;

namespace BarbarosKs.Shared.DTOs
{
    public class AuthResponseDto
    {
        public bool Success { get; set; }
        public string Token { get; set; } = string.Empty;
        public string RefreshToken { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
        public string Message { get; set; } = string.Empty;
    }
    
    public class RegisterRequestDto
    {
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string ConfirmPassword { get; set; } = string.Empty;
    }
    
    public class RegisterResponseDto
    {
        public Guid Id { get; set; }
        public string Email { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? LastLoginDate { get; set; }

        public PlayerProfileDto? Player { get; set; }

        // [] = ; -> Eski C# 12+ stili
        public List<string> Roles { get; private set; } = new List<string>(); // Evrensel stil
    }

    public class LoginRequestDto
    {
        [System.ComponentModel.DefaultValue("abysmall@abysmall.com")]
        public string Email { get; set; } = string.Empty;

        [System.ComponentModel.DefaultValue("abysmall")]
        public string Password { get; set; } = string.Empty;
    }
    
    public class RefreshTokenRequestDto
    {
        public string RefreshToken { get; set; } = string.Empty;
    }

    public class RefreshTokenResponseDto
    {
        public string Token { get; set; } = string.Empty;
        public string RefreshToken { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
        public string Message { get; set; } = string.Empty;
    }
}