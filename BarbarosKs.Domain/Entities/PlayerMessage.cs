using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarbarosKs.Domain.Entities;

public class PlayerMessage
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid SenderId { get; set; }
    public Player Sender { get; set; } = null!;

    [Required]
    public Guid RecipientId { get; set; }
    public Player Recipient { get; set; } = null!;
        
    [Required, MaxLength(1000)]
    public string Content { get; set; } = string.Empty;
    public DateTime SentAt { get; set; } = DateTime.UtcNow;
    public bool IsRead { get; set; }
}