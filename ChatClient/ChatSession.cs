using System.Net.Sockets;
using System.Text;

namespace ChatClient;

public class ChatSession
{
    private TcpClient? tcp;
    private StreamReader? reader;
    private StreamWriter? writer;
    private readonly SemaphoreSlim sendLock = new SemaphoreSlim(1, 1);

    public bool IsConnected { get; private set; }

    public event Action<string>? MessageReceived;
    public event Action<string>? Disconnected;

    public async Task ConnectAsync(string host, int port, string userName)
    {
        var newTcp = new TcpClient();
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await newTcp.ConnectAsync(host, port, cts.Token);

            var stream = newTcp.GetStream();
            var utf8 = new UTF8Encoding(false);
            reader = new StreamReader(stream, utf8);
            writer = new StreamWriter(stream, utf8) { AutoFlush = true };

            // İlk satır kullanıcı adı
            await writer.WriteLineAsync(userName);
        }
        catch
        {
            newTcp.Close();
            throw;
        }

        tcp = newTcp;
        IsConnected = true;
        _ = ReceiveLoopAsync(reader!);
    }

    public async Task SendAsync(string text)
    {
        if (!IsConnected || writer == null)
            throw new InvalidOperationException("Sunucuya bağlı değilsiniz.");

        await sendLock.WaitAsync();
        try
        {
            await writer.WriteLineAsync(text);
        }
        finally
        {
            sendLock.Release();
        }
    }

    public void Disconnect()
    {
        IsConnected = false;
        Close();
    }

    // Sunucudan gelen satırları bağlantı kopana kadar dinler
    private async Task ReceiveLoopAsync(StreamReader r)
    {
        string reason = "Sunucuyla bağlantı kesildi.";
        try
        {
            string? line;
            while ((line = await r.ReadLineAsync()) != null)
                MessageReceived?.Invoke(line);

            reason = "Sunucu bağlantıyı kapattı.";
        }
        catch (Exception ex) when (ex is IOException || ex is ObjectDisposedException || ex is SocketException)
        {
            // bağlantı koptu
        }

        // Kullanıcı kendisi Disconnect() dediyse olay fırlatılmaz
        if (IsConnected)
        {
            IsConnected = false;
            Close();
            Disconnected?.Invoke(reason);
        }
    }

    private void Close()
    {
        try { tcp?.Close(); } catch { }
        tcp = null;
        reader = null;
        writer = null;
    }
}