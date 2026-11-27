using System.Net.Sockets;
using System.Text;

namespace ChatServer;

public class ClientConnection
{
    private readonly TcpClient tcp;
    private readonly StreamReader reader;
    private readonly StreamWriter writer;
    private readonly SemaphoreSlim sendLock = new SemaphoreSlim(1, 1);

    public string UserName { get; set; } = "";
    public string EndPoint { get; }
    public DateTime ConnectedAt { get; } = DateTime.Now;

    public ClientConnection(TcpClient tcp)
    {
        this.tcp = tcp;
        EndPoint = tcp.Client.RemoteEndPoint?.ToString() ?? "?";

        var stream = tcp.GetStream();
        var utf8 = new UTF8Encoding(false);
        reader = new StreamReader(stream, utf8);
        writer = new StreamWriter(stream, utf8) { AutoFlush = true };
    }

    public Task<string?> ReadLineAsync() => reader.ReadLineAsync();

    // Aynı anda iki yazma işlemi çakışmasın diye kilit kullanılır
    public async Task SendAsync(string line)
    {
        await sendLock.WaitAsync();
        try
        {
            await writer.WriteLineAsync(line);
        }
        finally
        {
            sendLock.Release();
        }
    }

    public void Close()
    {
        try { tcp.Close(); } catch { }
    }
}