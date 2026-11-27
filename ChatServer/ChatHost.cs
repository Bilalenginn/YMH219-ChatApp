using System.Net;
using System.Net.Sockets;

namespace ChatServer;

public class ChatHost
{
    private const int MaxNameLength = 20;

    private TcpListener? listener;
    private readonly List<ClientConnection> clients = new List<ClientConnection>();

    public bool IsRunning { get; private set; }
    public IReadOnlyList<ClientConnection> Clients => clients;

    public event Action<string>? LogMessage;
    public event Action? ClientsChanged;

    // Sunucu durdurulana kadar yeni bağlantıları kabul eder
    public async Task StartAsync(int port)
    {
        if (IsRunning) return;

        listener = new TcpListener(IPAddress.Any, port);
        listener.Start(); // port kullanımdaysa SocketException fırlatır
        IsRunning = true;
        Log($"Sunucu {port} portunda dinleniyor.");

        try
        {
            while (IsRunning)
            {
                TcpClient tcp = await listener.AcceptTcpClientAsync();
                _ = HandleClientAsync(tcp);
            }
        }
        catch (Exception) when (!IsRunning)
        {
            // Stop() çağrıldı, bekleyen kabul işlemi iptal oldu: beklenen durum
        }
        catch (Exception) when (IsRunning)
        {
            Stop();
            throw;
        }
    }

    public void Stop()
    {
        if (!IsRunning) return;

        IsRunning = false;
        listener?.Stop();

        foreach (var client in clients.ToList())
            client.Close();
        clients.Clear();

        ClientsChanged?.Invoke();
        Log("Sunucu durduruldu.");
    }

    private async Task HandleClientAsync(TcpClient tcp)
    {
        var connection = new ClientConnection(tcp);
        try
        {
            // Bağlanan istemcinin ilk satırı kullanıcı adıdır
            string? name = await connection.ReadLineAsync();
            if (string.IsNullOrWhiteSpace(name)) return;

            name = name.Trim();
            if (name.Length > MaxNameLength)
                name = name.Substring(0, MaxNameLength);

            if (clients.Any(c => string.Equals(c.UserName, name, StringComparison.OrdinalIgnoreCase)))
            {
                await connection.SendAsync("* Bu kullanıcı adı zaten kullanılıyor.");
                return;
            }

            connection.UserName = name;
            clients.Add(connection);
            ClientsChanged?.Invoke();
            Log($"{name} bağlandı ({connection.EndPoint}).");
            await BroadcastAsync($"* {name} sohbete katıldı.");

            string? line;
            while ((line = await connection.ReadLineAsync()) != null)
            {
                if (line.Length == 0) continue;

                string message = $"{connection.UserName}: {line}";
                Log(message);
                await BroadcastAsync(message);
            }
        }
        catch (Exception ex) when (ex is IOException || ex is ObjectDisposedException || ex is SocketException)
        {
            // İstemci bağlantısı koptu: normal bir durum, sunucu çalışmaya devam eder
        }
        finally
        {
            bool wasListed = clients.Remove(connection);
            connection.Close();

            if (wasListed)
            {
                ClientsChanged?.Invoke();
                Log($"{connection.UserName} ayrıldı.");
                await BroadcastAsync($"* {connection.UserName} sohbetten ayrıldı.");
            }
        }
    }

    // Mesajı bağlı tüm istemcilere gönderir
    private async Task BroadcastAsync(string line)
    {
        foreach (var client in clients.ToList())
        {
            try
            {
                await client.SendAsync(line);
            }
            catch (Exception ex) when (ex is IOException || ex is ObjectDisposedException || ex is SocketException)
            {
                // Bu istemcinin kendi okuma döngüsü bağlantı kopmasını yakalayıp listeden çıkaracak
            }
        }
    }

    private void Log(string message) => LogMessage?.Invoke(message);
}