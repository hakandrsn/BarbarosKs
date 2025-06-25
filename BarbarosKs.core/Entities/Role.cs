using System.ComponentModel.DataAnnotations;
using BarbarosKs.core.Enums;

namespace BarbarosKs.core.Entities;

public class Role
{
    [Key]
    public int Id { get; set; } // Enum değerlerini ID olarak kullanacağız

    [Required]
    [MaxLength(50)]
    public string Name { get; set; } // "Player", "Admin" vb.

    public ICollection<Account> Accounts { get; set; } = new List<Account>();
}