using System.Net.Sockets;
using System.Text;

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
        while (IsConnected && tcpClient.Connected)
        {
            try
            {
                var bytesRead = await _networkStream.ReadAsync(_buffer);
                if (bytesRead == 0)
                {
                    break;
                }

                var message = Encoding.UTF8.GetString(_buffer, 0, bytesRead);
                await messageHandler.HandleClientMessage(Id, message);
            }
            catch
            {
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
                var data = Encoding.UTF8.GetBytes(message);
                await _networkStream.WriteAsync(data);
                await _networkStream.FlushAsync();
            }
            catch
            {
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