using System.Collections.Concurrent;
using BarbarosKs.GameServer.Core;
using BarbarosKs.Shared.DTOs;
using Newtonsoft.Json;

namespace BarbarosKs.GameServer.Extensions
{
    /// <summary>
    /// GameClient için utility extension metodları
    /// Action timing ve messaging için kullanılır
    /// </summary>
    public static class GameClientExtensions
    {
        // Static dictionary to track action timings per client
        private static readonly ConcurrentDictionary<string, Dictionary<string, DateTime>> _clientActionTimings = new();

        /// <summary>
        /// Client'ın son action zamanını getirir
        /// </summary>
        public static DateTime? GetLastActionTime(this GameClient client, string actionType)
        {
            var clientId = client.Id;
            if (!_clientActionTimings.TryGetValue(clientId, out var timings))
                return null;

            return timings.TryGetValue(actionType, out var time) ? time : null;
        }

        /// <summary>
        /// Client'ın action zamanını kaydeder
        /// </summary>
        public static void SetLastActionTime(this GameClient client, string actionType, DateTime time)
        {
            var clientId = client.Id;
            _clientActionTimings.AddOrUpdate(clientId,
                new Dictionary<string, DateTime> { { actionType, time } },
                (key, existing) =>
                {
                    existing[actionType] = time;
                    return existing;
                });
        }

        /// <summary>
        /// Client disconnect olduğunda timings'i temizler
        /// </summary>
        public static void ClearActionTimings(this GameClient client)
        {
            _clientActionTimings.TryRemove(client.Id, out _);
        }

        /// <summary>
        /// Typed message gönderme için async wrapper
        /// </summary>
        public static async Task SendAsync<T>(this GameClient client, MessageType messageType, T data)
        {
            var message = new GameMessage
            {
                Type = messageType,
                DataJson = JsonConvert.SerializeObject(data)
            };

            var json = JsonConvert.SerializeObject(message);
            await client.SendMessage(json);
        }

        /// <summary>
        /// Action result mesajı gönderme helper'ı
        /// </summary>
        public static async Task SendActionResult(this GameClient client, string actionType, bool success, ActionResultCode resultCode, string message)
        {
            var result = new S2C_ActionAcknowledgedData
            {
                PlayerId = client.PlayerId ?? Guid.Empty,
                ActionType = actionType,
                IsSuccess = success,
                ResultCode = resultCode,
                Message = message
            };

            await client.SendAsync(MessageType.S2C_ActionAcknowledged, result);
        }

        /// <summary>
        /// Error mesajı gönderme helper'ı
        /// </summary>
        public static async Task SendError(this GameClient client, string actionType, string errorMessage)
        {
            await client.SendActionResult(actionType, false, ActionResultCode.ServerError, errorMessage);
        }
    }
} 