using System;
using System.Collections.Generic;

namespace BarbarosKs.Shared.DTOs.DTOs
{
    /// <summary>
    ///     Bir hesabın istemciye gösterilecek olan güvenli versiyonu.
    /// </summary>
    public class AccountDto
    {
        public Guid Id { get; set; }
        public string Email { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? LastLoginDate { get; set; }

        public PlayerProfileDto? Player { get; set; }

        // [] = ; -> Eski C# 12+ stili
        public List<string> Roles { get; private set; } = new List<string>(); // Evrensel stil
    }
}