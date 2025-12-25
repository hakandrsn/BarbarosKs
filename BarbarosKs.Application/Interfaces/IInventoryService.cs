namespace BarbarosKs.Application.Interfaces;

public interface IInventoryService
{
    /// <summary>
    /// Gemiye eşya ekler. Varsa üstüne yığınlar (Stack), yoksa yeni slot açar.
    /// Yer yoksa ekleyebildiği kadarını ekler.
    /// </summary>
    /// <returns>Eklenen gerçek miktar</returns>
    Task<int> AddItemToShipAsync(Guid shipId, int itemCode, int quantity);

    // İleride buraya RemoveItem, MoveItem gibi metodlar gelecek.
}