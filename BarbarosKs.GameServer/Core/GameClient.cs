using System.Net.Sockets;
using System.Text;
using System.Collections.Generic;

namespace BarbarosKs.GameServer.Core;

public interface IGameMessageHandler
{
    Task HandleClientMessage(string clientId, string message);
    void DisconnectClient(string clientId);
}

public class GameClient(string id, TcpClient tcpClient, IGameMessageHandler messageHandler)
{
    public string Id { get; } = id;
    public Guid? PlayerId { get; set; } // YENİ EKLENDİ
    public Guid? ActiveShipId { get; set; } // YENİ EKLENDİ
    public bool IsAuthenticated { get; set; } // YENİ EKLENDİ
    public bool IsConnected { get; private set; } = true;

    private readonly NetworkStream _networkStream = tcpClient.GetStream();
    private readonly byte[] _buffer = new byte[4096];

    public async Task StartReceiving()
    {
        var messageBuffer = new List<byte>();
        
        while (IsConnected && tcpClient.Connected)
        {
            try
            {
                var bytesRead = await _networkStream.ReadAsync(_buffer);
                if (bytesRead == 0)
                {
                    break;
                }

                // Okunan byte'ları mesaj buffer'ına ekle
                for (int i = 0; i < bytesRead; i++)
                {
                    messageBuffer.Add(_buffer[i]);
                }
                
                // Mesaj sınırlayıcılarını kontrol et (\n ile ayrılmış JSON mesajları)
                var messageData = Encoding.UTF8.GetString(messageBuffer.ToArray());
                var messages = messageData.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
                
                if (messages.Length > 1)
                {
                    // Tam mesajları işle
                    for (int j = 0; j < messages.Length - 1; j++)
                    {
                        var message = messages[j].Trim();
                        if (!string.IsNullOrEmpty(message))
                        {
                            await messageHandler.HandleClientMessage(Id, message);
                        }
                    }
                    
                    // Son mesajı buffer'da tut (tam olmayabilir)
                    var lastMessage = messages[messages.Length - 1];
                    messageBuffer.Clear();
                    messageBuffer.AddRange(Encoding.UTF8.GetBytes(lastMessage));
                }
                else if (messages.Length == 1)
                {
                    // Tek mesaj var, tam mı kontrol et
                    if (messageData.EndsWith('\n'))
                    {
                        var message = messages[0].Trim();
                        if (!string.IsNullOrEmpty(message))
                        {
                            await messageHandler.HandleClientMessage(Id, message);
                            messageBuffer.Clear();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ [GAME CLIENT] {Id} receive error: {ex.Message}");
                break;
            }
        }
    }

    public async Task SendMessage(string message)
    {
        if (IsConnected && tcpClient.Connected)
        {
            try
            {
                var messageWithDelimiter = message + "\n";
                var data = Encoding.UTF8.GetBytes(messageWithDelimiter);
                await _networkStream.WriteAsync(data);
                await _networkStream.FlushAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ [GAME CLIENT] Failed to send message to {Id}: {ex.Message}");
                IsConnected = false;
            }
        }
    }

    public void Disconnect()
    {
        IsConnected = false;
        _networkStream.Close();
        tcpClient.Close();
    }
}