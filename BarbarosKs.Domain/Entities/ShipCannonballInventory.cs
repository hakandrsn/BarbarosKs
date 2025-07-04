using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarbarosKs.Domain.Entities
{
    /// <summary>
    /// Ship'in sahip olduğu cannonball miktarlarını yöneten entity
    /// Her ship için her cannonball tipinin kaç tane olduğunu tutar
    /// </summary>
    public class ShipCannonballInventory
    {
        public Guid Id { get; private set; }
        
        [Required]
        public Guid ShipId { get; private set; }
        
        [Required]
        public int CannonballTypeId { get; private set; }
        
        [Required, Range(0, int.MaxValue)]
        public int Quantity { get; private set; } = 0;
        
        public DateTime CreatedAt { get; private set; }
        public DateTime UpdatedAt { get; private set; }

        // Navigation Properties
        [ForeignKey(nameof(ShipId))]
        public Ship? Ship { get; private set; }
        
        [ForeignKey(nameof(CannonballTypeId))]
        public CannonballType? CannonballType { get; private set; }

        #region Constructors

        /// <summary>
        /// EF Core için private constructor
        /// </summary>
        private ShipCannonballInventory() { }

        /// <summary>
        /// Yeni cannonball inventory oluşturur
        /// </summary>
        public ShipCannonballInventory(Guid shipId, int cannonballTypeId, int quantity = 0)
        {
            Id = Guid.NewGuid();
            ShipId = shipId;
            CannonballTypeId = cannonballTypeId;
            Quantity = Math.Max(0, quantity);
            CreatedAt = DateTime.UtcNow;
            UpdatedAt = DateTime.UtcNow;
        }

        #endregion

        #region Business Methods

        /// <summary>
        /// Cannonball ekler
        /// </summary>
        public bool AddCannonballs(int amount, int maxStackSize)
        {
            if (amount <= 0) return false;
            
            var newQuantity = Quantity + amount;
            if (newQuantity > maxStackSize) return false;
            
            Quantity = newQuantity;
            UpdatedAt = DateTime.UtcNow;
            return true;
        }

        /// <summary>
        /// Cannonball tüketir (ateş etme)
        /// </summary>
        public bool ConsumeCannonballs(int amount = 1)
        {
            if (amount <= 0 || Quantity < amount) return false;
            
            Quantity -= amount;
            UpdatedAt = DateTime.UtcNow;
            return true;
        }

        /// <summary>
        /// Quantity'yi direkt olarak ayarlar
        /// </summary>
        public void SetQuantity(int quantity, int maxStackSize)
        {
            Quantity = Math.Max(0, Math.Min(quantity, maxStackSize));
            UpdatedAt = DateTime.UtcNow;
        }

        public void UpdateQuantity(int quantity)
        {
            Quantity += quantity;
            UpdatedAt = DateTime.UtcNow;       
        }

        /// <summary>
        /// Cannonball var mı kontrol eder
        /// </summary>
        public bool HasCannonballs(int requiredAmount = 1)
        {
            return Quantity >= requiredAmount;
        }

        /// <summary>
        /// Maksimum kapasite dolu mu kontrol eder
        /// </summary>
        public bool IsFull(int maxStackSize)
        {
            return Quantity >= maxStackSize;
        }

        /// <summary>
        /// Doldurulabilir miktar hesaplar
        /// </summary>
        public int GetAvailableSpace(int maxStackSize)
        {
            return Math.Max(0, maxStackSize - Quantity);
        }

        #endregion
    }
} 