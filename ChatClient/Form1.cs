namespace ChatClient;

public partial class Form1 : Form
{
    private readonly ChatSession session = new ChatSession();

    private readonly TextBox txtHost = new TextBox();
    private readonly TextBox txtPort = new TextBox();
    private readonly TextBox txtUser = new TextBox();
    private readonly Button btnConnect = new Button();
    private readonly Button btnDisconnect = new Button();
    private readonly Label statusLabel = new Label();
    private readonly RichTextBox rtbMessages = new RichTextBox();
    private readonly TextBox txtMessage = new TextBox();
    private readonly Button btnSend = new Button();

    public Form1()
    {
        InitializeComponent();
        BuildInterface();

        session.MessageReceived += line => RunOnUi(() => AddLine(line));
        session.Disconnected += reason => RunOnUi(() =>
        {
            SetConnected(false);
            AddLine($"Bağlantı kesildi: {reason}");
        });

        SetConnected(false);
    }

    private void BuildInterface()
    {
        Text = "Chat İstemcisi - YMH219";
        ClientSize = new Size(640, 550);
        StartPosition = FormStartPosition.CenterScreen;

        var lblHost = new Label { Text = "Sunucu:", AutoSize = true, Location = new Point(10, 16) };
        txtHost.SetBounds(65, 12, 140, 25);
        txtHost.Text = "127.0.0.1";

        var lblPort = new Label { Text = "Port:", AutoSize = true, Location = new Point(215, 16) };
        txtPort.SetBounds(255, 12, 60, 25);
        txtPort.Text = "5000";

        var lblUser = new Label { Text = "Kullanıcı:", AutoSize = true, Location = new Point(325, 16) };
        txtUser.SetBounds(395, 12, 120, 25);
        txtUser.MaxLength = 20;

        btnConnect.Text = "Bağlan";
        btnConnect.SetBounds(10, 45, 130, 32);
        btnConnect.Click += BtnConnect_Click;

        btnDisconnect.Text = "Bağlantıyı Kes";
        btnDisconnect.SetBounds(150, 45, 150, 32);
        btnDisconnect.Click += BtnDisconnect_Click;

        statusLabel.SetBounds(310, 45, 320, 32);
        statusLabel.Font = new Font("Segoe UI", 11, FontStyle.Bold);
        statusLabel.TextAlign = ContentAlignment.MiddleCenter;
        statusLabel.ForeColor = Color.White;

        rtbMessages.SetBounds(10, 90, 620, 400);
        rtbMessages.ReadOnly = true;
        rtbMessages.Font = new Font("Segoe UI", 10);
        rtbMessages.BackColor = Color.White;

        txtMessage.SetBounds(10, 505, 500, 28);
        txtMessage.Font = new Font("Segoe UI", 10);

        btnSend.Text = "Gönder";
        btnSend.SetBounds(520, 502, 110, 32);
        btnSend.Click += BtnSend_Click;

        AcceptButton = btnSend; // Enter tuşu mesajı gönderir

        Controls.AddRange(new Control[]
        {
            lblHost, txtHost, lblPort, txtPort, lblUser, txtUser,
            btnConnect, btnDisconnect, statusLabel,
            rtbMessages, txtMessage, btnSend
        });
    }

    private void RunOnUi(Action action)
    {
        if (IsDisposed || !IsHandleCreated) return;
        if (InvokeRequired) BeginInvoke(action);
        else action();
    }

    private void SetConnected(bool connected)
    {
        btnConnect.Enabled = !connected;
        btnDisconnect.Enabled = connected;
        btnSend.Enabled = connected;
        txtMessage.Enabled = connected;
        txtHost.Enabled = !connected;
        txtPort.Enabled = !connected;
        txtUser.Enabled = !connected;

        statusLabel.Text = connected ? $"● BAĞLI ({txtUser.Text})" : "● BAĞLI DEĞİL";
        statusLabel.BackColor = connected ? Color.SeaGreen : Color.DimGray;
    }

    // Her satırın başına alınma/gönderilme zamanı eklenir
    private void AddLine(string text)
    {
        rtbMessages.AppendText($"[{DateTime.Now:HH:mm:ss}] {text}{Environment.NewLine}");
        rtbMessages.ScrollToCaret();
    }

    private async void BtnConnect_Click(object? sender, EventArgs e)
    {
        string host = txtHost.Text.Trim();
        string user = txtUser.Text.Trim();

        if (host.Length == 0 || user.Length == 0)
        {
            MessageBox.Show("Sunucu adresi ve kullanıcı adı boş bırakılamaz.", "Eksik bilgi",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (!int.TryParse(txtPort.Text, out int port) || port < 1 || port > 65535)
        {
            MessageBox.Show("Port geçerli bir sayı olmalıdır.", "Geçersiz port",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        btnConnect.Enabled = false;
        statusLabel.Text = "● BAĞLANILIYOR...";
        statusLabel.BackColor = Color.DarkOrange;

        try
        {
            await session.ConnectAsync(host, port, user);
            SetConnected(true);
            AddLine("Sunucuya bağlanıldı.");
            txtMessage.Focus();
        }
        catch (OperationCanceledException)
        {
            SetConnected(false);
            MessageBox.Show("Bağlantı zaman aşımına uğradı. Adresi ve portu kontrol edin.", "Bağlantı hatası",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        catch (Exception ex)
        {
            SetConnected(false);
            MessageBox.Show(
                "Sunucuya bağlanılamadı. Sunucunun çalıştığından, adres ve portun doğru olduğundan emin olun.\n\n" +
                $"Detay: {ex.Message}",
                "Bağlantı hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void BtnDisconnect_Click(object? sender, EventArgs e)
    {
        session.Disconnect();
        SetConnected(false);
        AddLine("Bağlantı kesildi.");
    }

    private async void BtnSend_Click(object? sender, EventArgs e)
    {
        string text = txtMessage.Text.Trim();
        if (text.Length == 0) return;

        try
        {
            await session.SendAsync(text);
            txtMessage.Clear();
            txtMessage.Focus();
        }
        catch (Exception ex)
        {
            AddLine($"Mesaj gönderilemedi: {ex.Message}");
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        session.Disconnect();
        base.OnFormClosing(e);
    }
}