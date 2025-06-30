using System.ComponentModel.DataAnnotations;
using BarbarosKs.Domain.Enums;

namespace BarbarosKs.Domain.Entities
{

    public class PlayerFriend
    {
        // PlayerId ve FriendId birlikte bu kaydın anahtarını oluşturur.
        [Required]
        public Guid PlayerId { get; set; }
        public Player Player { get; set; } = null!;

        [Required]
        public Guid FriendId { get; set; }
        public Player Friend { get; set; } = null!;

        public FriendshipStatus Status { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}