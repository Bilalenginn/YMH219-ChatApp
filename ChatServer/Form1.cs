using System.Net;
using System.Net.Sockets;

namespace ChatServer;

public partial class Form1 : Form
{
    private readonly ChatHost host = new ChatHost();

    private readonly TextBox txtPort = new TextBox();
    private readonly Button btnStart = new Button();
    private readonly Button btnStop = new Button();
    private readonly Label statusLabel = new Label();
    private readonly Label lblClients = new Label();
    private readonly ListView lvClients = new ListView();
    private readonly ListBox lstLog = new ListBox();

    public Form1()
    {
        InitializeComponent();
        BuildInterface();

        host.LogMessage += message => RunOnUi(() => AddLog(message));
        host.ClientsChanged += () => RunOnUi(RefreshClients);

        SetRunning(false);
    }

    private void BuildInterface()
    {
        Text = "Chat Sunucusu - YMH219";
        ClientSize = new Size(720, 600);
        StartPosition = FormStartPosition.CenterScreen;

        var lblPort = new Label { Text = "Port:", AutoSize = true, Location = new Point(10, 16) };
        txtPort.SetBounds(55, 12, 80, 25);
        txtPort.Text = "5000";

        btnStart.Text = "Sunucuyu Başlat";
        btnStart.SetBounds(150, 8, 160, 32);
        btnStart.Click += BtnStart_Click;

        btnStop.Text = "Sunucuyu Durdur";
        btnStop.SetBounds(320, 8, 160, 32);
        btnStop.Click += BtnStop_Click;

        var lblIp = new Label
        {
            Text = $"Yerel IP: {GetLocalIp()}",
            AutoSize = true,
            Location = new Point(500, 16)
        };

        statusLabel.SetBounds(10, 50, 700, 32);
        statusLabel.Font = new Font("Segoe UI", 12, FontStyle.Bold);
        statusLabel.TextAlign = ContentAlignment.MiddleCenter;
        statusLabel.ForeColor = Color.White;

        lblClients.AutoSize = true;
        lblClients.Location = new Point(10, 94);
        lblClients.Font = new Font("Segoe UI", 10, FontStyle.Bold);

        lvClients.SetBounds(10, 118, 700, 185);
        lvClients.View = View.Details;
        lvClients.FullRowSelect = true;
        lvClients.GridLines = true;
        lvClients.Columns.Add("Kullanıcı adı", 200);
        lvClients.Columns.Add("Adres", 300);
        lvClients.Columns.Add("Bağlanma zamanı", 150);

        var lblLog = new Label
        {
            Text = "Sunucu günlüğü",
            AutoSize = true,
            Location = new Point(10, 315),
            Font = new Font("Segoe UI", 10, FontStyle.Bold)
        };

        lstLog.SetBounds(10, 340, 700, 250);
        lstLog.Font = new Font("Consolas", 9);
        lstLog.HorizontalScrollbar = true;

        Controls.AddRange(new Control[]
        {
            lblPort, txtPort, btnStart, btnStop, lblIp, statusLabel,
            lblClients, lvClients, lblLog, lstLog
        });
    }

    private static string GetLocalIp()
    {
        try
        {
            return Dns.GetHostEntry(Dns.GetHostName()).AddressList
                .FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork)?.ToString()
                ?? "127.0.0.1";
        }
        catch (SocketException)
        {
            return "127.0.0.1";
        }
    }

    private void RunOnUi(Action action)
    {
        if (IsDisposed || !IsHandleCreated) return;
        if (InvokeRequired) BeginInvoke(action);
        else action();
    }

    private void SetRunning(bool running)
    {
        btnStart.Enabled = !running;
        btnStop.Enabled = running;
        txtPort.Enabled = !running;

        statusLabel.Text = running
            ? $"● SUNUCU ÇALIŞIYOR (port {txtPort.Text})"
            : "● SUNUCU KAPALI";
        statusLabel.BackColor = running ? Color.SeaGreen : Color.DimGray;

        RefreshClients();
    }

    private async void BtnStart_Click(object? sender, EventArgs e)
    {
        if (!int.TryParse(txtPort.Text, out int port) || port < 1024 || port > 65535)
        {
            MessageBox.Show("Port, 1024 ile 65535 arasında bir sayı olmalıdır.", "Geçersiz port",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            SetRunning(true);
            await host.StartAsync(port); // sunucu durdurulana kadar burada bekler
        }
        catch (SocketException ex)
        {
            MessageBox.Show(
                "Sunucu başlatılamadı. Port başka bir program tarafından kullanılıyor olabilir.\n\n" +
                $"Detay: {ex.Message}",
                "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Sunucu hatası:\n{ex.Message}", "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            SetRunning(host.IsRunning);
        }
    }

    private void BtnStop_Click(object? sender, EventArgs e)
    {
        host.Stop();
        SetRunning(false);
    }

    private void RefreshClients()
    {
        lvClients.Items.Clear();
        foreach (var client in host.Clients)
        {
            var item = new ListViewItem(client.UserName);
            item.SubItems.Add(client.EndPoint);
            item.SubItems.Add(client.ConnectedAt.ToString("HH:mm:ss"));
            lvClients.Items.Add(item);
        }
        lblClients.Text = $"Bağlı istemciler ({host.Clients.Count})";
    }

    private void AddLog(string message)
    {
        lstLog.Items.Add($"[{DateTime.Now:HH:mm:ss}] {message}");
        lstLog.TopIndex = lstLog.Items.Count - 1;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        host.Stop();
        base.OnFormClosing(e);
    }
}