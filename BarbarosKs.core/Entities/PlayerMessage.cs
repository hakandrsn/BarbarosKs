using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarbarosKs.core.Entities;

public class PlayerMessage
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid SenderId { get; set; }

    [ForeignKey(nameof(SenderId))]
    public Player Sender { get; set; }

    [Required]
    public Guid RecipientId { get; set; }

    [ForeignKey(nameof(RecipientId))]
    public Player Recipient { get; set; }

    [Required]
    [MaxLength(1000)]
    public string Content { get; set; }

    [Required]
    public DateTime SentAt { get; set; }

    public DateTime? ReadAt { get; set; }

    public bool IsRead => ReadAt.HasValue;
}