using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarbarosKs.Domain.Entities
{
    /// <summary>
    /// Gemideki crew inventory'sini temsil eder (ShipCannonballInventory benzeri)
    /// Her gemide hangi crew tiplerinden kaç tane olduğunu saklar
    /// </summary>
    public class ShipCrewInventory
    {
        // EF Core için private constructor
        private ShipCrewInventory() { }

        /// <summary>
        /// Yeni bir crew inventory kaydı oluşturur
        /// </summary>
        public ShipCrewInventory(Guid shipId, int crewTypeId, int quantity = 1)
        {
            if (shipId == Guid.Empty)
                throw new ArgumentException("Ship ID cannot be empty", nameof(shipId));
            if (crewTypeId <= 0)
                throw new ArgumentException("Crew type ID must be positive", nameof(crewTypeId));
            if (quantity < 0)
                throw new ArgumentException("Quantity cannot be negative", nameof(quantity));

            Id = Guid.NewGuid();
            ShipId = shipId;
            CrewTypeId = crewTypeId;
            Quantity = quantity;
            CreatedAt = DateTime.UtcNow;
            UpdatedAt = DateTime.UtcNow;
        }

        #region Properties

        [Key] public Guid Id { get; private set; }

        // --- RELATIONS ---
        [Required] public Guid ShipId { get; private set; }
        [ForeignKey(nameof(ShipId))] public Ship? Ship { get; private set; }

        [Required] public int CrewTypeId { get; private set; }
        [ForeignKey(nameof(CrewTypeId))] public CrewType? CrewType { get; private set; }

        // --- QUANTITY ---
        [Required] public int Quantity { get; private set; } = 0;

        // --- META DATA ---
        public DateTime CreatedAt { get; private set; }
        public DateTime UpdatedAt { get; private set; }

        #endregion

        #region Business Logic Methods

        /// <summary>
        /// Crew miktarını artırır
        /// </summary>
        public void AddCrew(int amount)
        {
            if (amount <= 0)
                throw new ArgumentException("Amount must be positive", nameof(amount));

            var maxStackSize = CrewType?.InventoryStackSize ?? 10;
            var canAdd = Math.Min(amount, maxStackSize - Quantity);
            
            if (canAdd > 0)
            {
                Quantity = Math.Min(Quantity + canAdd, maxStackSize);
                UpdatedAt = DateTime.UtcNow;
            }
        }

        /// <summary>
        /// Crew miktarını azaltır
        /// </summary>
        public bool RemoveCrew(int amount)
        {
            if (amount <= 0)
                throw new ArgumentException("Amount must be positive", nameof(amount));

            if (Quantity < amount)
                return false;

            Quantity -= amount;
            UpdatedAt = DateTime.UtcNow;
            return true;
        }

        /// <summary>
        /// Crew miktarını belirli bir değere ayarlar
        /// </summary>
        public void SetQuantity(int newQuantity)
        {
            if (newQuantity < 0)
                throw new ArgumentException("Quantity cannot be negative", nameof(newQuantity));

            var maxStackSize = CrewType?.InventoryStackSize ?? 10;
            Quantity = Math.Min(newQuantity, maxStackSize);
            UpdatedAt = DateTime.UtcNow;
        }

        /// <summary>
        /// Bu crew tipinin aktif olarak kullanılıp kullanılamayacağını kontrol eder
        /// </summary>
        public bool CanBeUsed()
        {
            return Quantity > 0 && 
                   CrewType != null && 
                   CrewType.IsActive;
        }

        /// <summary>
        /// Bu crew tipinden kullanılabilir miktar döner
        /// </summary>
        public int GetAvailableQuantity()
        {
            return CanBeUsed() ? Quantity : 0;
        }

        /// <summary>
        /// Crew bilgilerini formatlanmış şekilde döner
        /// </summary>
        public string GetDisplayInfo()
        {
            if (CrewType == null)
                return $"Bilinmeyen Crew (ID: {CrewTypeId}) x{Quantity}";

            return $"{CrewType.Name} x{Quantity}";
        }

        /// <summary>
        /// Crew stack'inin doluluk oranını döner (0.0 - 1.0)
        /// </summary>
        public float GetFillRatio()
        {
            var maxStackSize = CrewType?.InventoryStackSize ?? 10;
            return maxStackSize > 0 ? (float)Quantity / maxStackSize : 0f;
        }

        /// <summary>
        /// Stack'te daha kaç crew eklenebileceğini döner
        /// </summary>
        public int GetRemainingSpace()
        {
            var maxStackSize = CrewType?.InventoryStackSize ?? 10;
            return Math.Max(0, maxStackSize - Quantity);
        }

        #endregion

        #region Factory Methods

        /// <summary>
        /// Belirli crew tipi için inventory kaydı oluşturur
        /// </summary>
        public static ShipCrewInventory CreateForCrewType(Guid shipId, CrewType crewType, int quantity = 1)
        {
            if (crewType == null)
                throw new ArgumentNullException(nameof(crewType));

            return new ShipCrewInventory(shipId, crewType.Id, quantity);
        }

        /// <summary>
        /// Mevcut inventory'ye yeni crew ekler veya yeni kayıt oluşturur
        /// </summary>
        public static ShipCrewInventory CreateOrAddToCrew(Guid shipId, int crewTypeId, int quantity, ShipCrewInventory? existingInventory = null)
        {
            if (existingInventory != null)
            {
                existingInventory.AddCrew(quantity);
                return existingInventory;
            }

            return new ShipCrewInventory(shipId, crewTypeId, quantity);
        }

        #endregion
    }
} 