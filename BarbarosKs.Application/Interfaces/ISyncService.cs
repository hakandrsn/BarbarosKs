using System.Threading.Tasks;
using BarbarosKs.Shared.DTOs;

namespace BarbarosKs.Application.Interfaces;

public interface ISyncService
{
    Task<int> ProcessBatchSyncAsync(BatchSyncRequestDto request);
}
