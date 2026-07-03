using System.Drawing;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Web.WebView2.Core;

namespace QQMailClient;

public class LoginForm : Form
{
    private readonly TabControl _tabControl;
    private readonly TabPage _tabQrCode;
    private readonly TabPage _tabAuthCode;
    private WebView2? _webView;
    private TextBox? _txtEmail;
    private TextBox? _txtAuthCode;
    private Button? _btnLoginAuth;
    private Label? _lblStatus;
    private Label? _lblQrTip;
    private Button? _btnGoToSettings;
    private Button? _btnRefreshPage;
    private Panel? _webViewPanel;

    public string? Email { get; private set; }
    public string? AuthCode { get; private set; }
    public bool LoginSuccess { get; private set; }

    public LoginForm()
    {
        Text = "QQ邮箱登录";
        Width = 820;
        Height = 680;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = Color.White;
        Font = new Font("Microsoft YaHei UI", 9);

        // 标题
        var titlePanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 65,
            BackColor = Color.FromArgb(0, 122, 204)
        };

        var titleLabel = new Label
        {
            Text = "📧 QQ邮箱客户端",
            Font = new Font("Microsoft YaHei UI", 17, FontStyle.Bold),
            ForeColor = Color.White,
            TextAlign = ContentAlignment.MiddleCenter,
            Dock = DockStyle.Fill
        };
        titlePanel.Controls.Add(titleLabel);
        Controls.Add(titlePanel);

        // 状态标签
        _lblStatus = new Label
        {
            Text = "",
            Dock = DockStyle.Bottom,
            Height = 28,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.Gray,
            BackColor = Color.FromArgb(245, 245, 245),
            Font = new Font("Microsoft YaHei UI", 9),
            Padding = new Padding(10, 0, 0, 0)
        };
        Controls.Add(_lblStatus);

        // 选项卡控件
        _tabControl = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft YaHei UI", 10),
            Padding = new Point(30, 6),
            SizeMode = TabSizeMode.Fixed,
            ItemSize = new Size(150, 35)
        };

        _tabQrCode = new TabPage("扫码登录 (推荐)");
        _tabQrCode.BackColor = Color.White;
        _tabAuthCode = new TabPage("授权码登录");
        _tabAuthCode.BackColor = Color.White;

        _tabControl.TabPages.Add(_tabQrCode);
        _tabControl.TabPages.Add(_tabAuthCode);

        // 初始化扫码登录页
        _ = InitQrCodeTabAsync();

        // 初始化授权码登录页
        InitAuthCodeTab();

        Controls.Add(_tabControl);
        Controls.Add(titlePanel);
        Controls.Add(_lblStatus);
    }

    private async Task InitQrCodeTabAsync()
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White
        };

        // 顶部提示
        var tipPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 50,
            BackColor = Color.FromArgb(250, 250, 250),
            Padding = new Padding(15, 0, 15, 0)
        };

        _lblQrTip = new Label
        {
            Text = "  ① 扫码登录QQ邮箱 → ② 开启IMAP/SMTP服务 → ③ 复制授权码",
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft YaHei UI", 10),
            ForeColor = Color.FromArgb(80, 80, 80),
            TextAlign = ContentAlignment.MiddleLeft
        };
        tipPanel.Controls.Add(_lblQrTip);
        panel.Controls.Add(tipPanel);

        // 工具栏按钮
        var toolPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 45,
            BackColor = Color.White,
            Padding = new Padding(10, 5, 10, 5)
        };

        _btnRefreshPage = new Button
        {
            Text = "🔄 刷新页面",
            Left = 10,
            Top = 5,
            Width = 100,
            Height = 32,
            BackColor = Color.White,
            ForeColor = Color.FromArgb(60, 60, 60),
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Microsoft YaHei UI", 9),
            Cursor = Cursors.Hand
        };
        _btnRefreshPage.FlatAppearance.BorderColor = Color.FromArgb(200, 200, 200);
        _btnRefreshPage.Click += (s, e) => _webView?.Reload();
        toolPanel.Controls.Add(_btnRefreshPage);

        _btnGoToSettings = new Button
        {
            Text = "⚙️ 跳转到设置页",
            Left = 120,
            Top = 5,
            Width = 120,
            Height = 32,
            BackColor = Color.FromArgb(0, 122, 204),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Microsoft YaHei UI", 9, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        _btnGoToSettings.FlatAppearance.BorderSize = 0;
        _btnGoToSettings.Click += BtnGoToSettings_Click;
        toolPanel.Controls.Add(_btnGoToSettings);

        var btnSwitchTab = new Button
        {
            Text = "已有授权码？直接登录 →",
            Left = toolPanel.Width - 180,
            Top = 5,
            Width = 160,
            Height = 32,
            BackColor = Color.White,
            ForeColor = Color.FromArgb(0, 122, 204),
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Microsoft YaHei UI", 9),
            Cursor = Cursors.Hand,
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        btnSwitchTab.FlatAppearance.BorderSize = 0;
        btnSwitchTab.Click += (s, e) => _tabControl.SelectedTab = _tabAuthCode;
        toolPanel.Controls.Add(btnSwitchTab);

        panel.Controls.Add(toolPanel);

        // WebView2 容器
        _webViewPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Padding = new Padding(10, 0, 10, 10)
        };

        _webView = new WebView2
        {
            Dock = DockStyle.Fill,
            CreationProperties = new CoreWebView2CreationProperties
            {
                UserDataFolder = Path.Combine(Path.GetTempPath(), "QQMailClient_WebView2")
            }
        };
        _webView.NavigationStarting += WebView_NavigationStarting;
        _webView.NavigationCompleted += WebView_NavigationCompleted;
        _webView.Source = new Uri("https://mail.qq.com/");

        _webViewPanel.Controls.Add(_webView);
        panel.Controls.Add(_webViewPanel);

        // 底部说明
        var bottomPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 55,
            BackColor = Color.FromArgb(255, 248, 230),
            Padding = new Padding(15, 8, 15, 8)
        };

        var bottomLabel = new Label
        {
            Text = "💡 登录后点击「设置」→「账户」→ 找到「POP3/IMAP/SMTP服务」→ 开启「IMAP/SMTP服务」→ 生成授权码并复制到授权码登录页",
            Dock = DockStyle.Fill,
            ForeColor = Color.FromArgb(150, 100, 0),
            Font = new Font("Microsoft YaHei UI", 9),
            TextAlign = ContentAlignment.MiddleLeft
        };
        bottomPanel.Controls.Add(bottomLabel);
        panel.Controls.Add(bottomPanel);

        // 调整Dock顺序
        tipPanel.BringToFront();
        toolPanel.BringToFront();
        bottomPanel.BringToFront();

        _tabQrCode.Controls.Add(panel);

        try
        {
            await _webView.EnsureCoreWebView2Async();
            SetStatus("页面加载中...");
        }
        catch (Exception ex)
        {
            SetStatus($"WebView2初始化失败: {ex.Message}");
        }
    }

    private void BtnGoToSettings_Click(object? sender, EventArgs e)
    {
        if (_webView != null && _webView.CoreWebView2 != null)
        {
            // 跳转到QQ邮箱设置页
            _webView.CoreWebView2.Navigate("https://mail.qq.com/cgi-bin/frame_html?sid=0&url=/cgi-bin/setting?type=account");
            SetStatus("正在跳转到设置页面...");
        }
    }

    private void WebView_NavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
    {
        SetStatus("页面加载中...");
    }

    private void WebView_NavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
    {
        if (_webView?.CoreWebView2 == null) return;

        var url = _webView.CoreWebView2.Source;
        SetStatus($"页面已加载: {url}");

        // 检测是否已登录（URL中包含sid或frame_html等标识）
        if (url.Contains("frame_html") || url.Contains("main.htm") || url.Contains("readmail"))
        {
            _lblQrTip!.Text = "  ✅ 登录成功！请点击上方「跳转到设置页」获取授权码";
            _lblQrTip.ForeColor = Color.FromArgb(0, 150, 0);
        }
    }

    private void InitAuthCodeTab()
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            AutoScroll = true
        };

        int y = 30;
        int left = 100;
        int width = _tabAuthCode.Width - 200;

        // 标题
        var title = new Label
        {
            Text = "使用授权码登录",
            Top = y,
            Left = left,
            Width = width,
            Height = 35,
            Font = new Font("Microsoft YaHei UI", 16, FontStyle.Bold),
            ForeColor = Color.FromArgb(60, 60, 60),
            TextAlign = ContentAlignment.MiddleLeft
        };
        panel.Controls.Add(title);

        y += 55;

        // 邮箱输入
        var lblEmail = new Label
        {
            Text = "QQ邮箱地址",
            Top = y,
            Left = left,
            Width = width,
            Height = 25,
            Font = new Font("Microsoft YaHei UI", 10),
            ForeColor = Color.FromArgb(60, 60, 60)
        };
        panel.Controls.Add(lblEmail);

        y += 28;
        _txtEmail = new TextBox
        {
            Top = y,
            Left = left,
            Width = width,
            Height = 40,
            Font = new Font("Microsoft YaHei UI", 11),
            PlaceholderText = "请输入QQ邮箱地址，如：123456789@qq.com"
        };
        panel.Controls.Add(_txtEmail);

        y += 55;

        // 授权码输入
        var lblAuthCode = new Label
        {
            Text = "授权码",
            Top = y,
            Left = left,
            Width = width,
            Height = 25,
            Font = new Font("Microsoft YaHei UI", 10),
            ForeColor = Color.FromArgb(60, 60, 60)
        };
        panel.Controls.Add(lblAuthCode);

        y += 28;
        _txtAuthCode = new TextBox
        {
            Top = y,
            Left = left,
            Width = width,
            Height = 40,
            Font = new Font("Microsoft YaHei UI", 11),
            UseSystemPasswordChar = false,
            PlaceholderText = "请输入16位授权码"
        };
        panel.Controls.Add(_txtAuthCode);

        y += 55;

        // 登录按钮
        _btnLoginAuth = new Button
        {
            Text = "登 录 邮 箱",
            Top = y,
            Left = left,
            Width = width,
            Height = 48,
            BackColor = Color.FromArgb(0, 122, 204),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Microsoft YaHei UI", 12, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        _btnLoginAuth.FlatAppearance.BorderSize = 0;
        _btnLoginAuth.Click += BtnLoginAuth_Click;
        panel.Controls.Add(_btnLoginAuth);

        y += 65;

        // 获取授权码说明
        var helpPanel = new Panel
        {
            Top = y,
            Left = left,
            Width = width,
            Height = 170,
            BackColor = Color.FromArgb(245, 250, 255),
            Padding = new Padding(15, 12, 15, 12)
        };

        var helpTitle = new Label
        {
            Text = "📖 如何获取授权码？",
            Top = 8,
            Left = 15,
            Width = width - 30,
            Height = 25,
            Font = new Font("Microsoft YaHei UI", 10, FontStyle.Bold),
            ForeColor = Color.FromArgb(0, 100, 180)
        };
        helpPanel.Controls.Add(helpTitle);

        var helpLabel = new Label
        {
            Text = "1. 登录QQ邮箱网页版 (mail.qq.com)\n" +
                   "2. 点击顶部「设置」→ 选择「账户」\n" +
                   "3. 找到「POP3/IMAP/SMTP服务」区域\n" +
                   "4. 点击「开启」IMAP/SMTP服务\n" +
                   "5. 验证密保后获取16位授权码",
            Top = 38,
            Left = 15,
            Width = width - 30,
            Height = 120,
            Font = new Font("Microsoft YaHei UI", 9),
            ForeColor = Color.FromArgb(80, 80, 80),
            TextAlign = ContentAlignment.TopLeft
        };
        helpPanel.Controls.Add(helpLabel);
        panel.Controls.Add(helpPanel);

        _tabAuthCode.Controls.Add(panel);
    }

    private async void BtnLoginAuth_Click(object? sender, EventArgs e)
    {
        var email = _txtEmail?.Text?.Trim();
        var authCode = _txtAuthCode?.Text?.Trim();

        if (string.IsNullOrEmpty(email) || !email.Contains("@"))
        {
            SetStatus("请输入正确的邮箱地址");
            _txtEmail?.Focus();
            return;
        }

        if (string.IsNullOrEmpty(authCode) || authCode.Length < 8)
        {
            SetStatus("请输入正确的授权码（16位）");
            _txtAuthCode?.Focus();
            return;
        }

        _btnLoginAuth!.Enabled = false;
        _btnLoginAuth.Text = "登录中...";
        SetStatus("正在连接QQ邮箱服务器...");

        try
        {
            using var mailService = new MailService();
            await mailService.LoginAsync(email, authCode);

            Email = email;
            AuthCode = authCode;
            LoginSuccess = true;

            SetStatus("登录成功！正在进入邮箱...");
            await Task.Delay(500);

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            string errorMsg = ex.Message;
            if (errorMsg.Contains("AUTHENTICATIONFAILED") || errorMsg.Contains("认证") || errorMsg.Contains("authentication"))
                SetStatus("登录失败：邮箱地址或授权码不正确，请检查");
            else
                SetStatus($"登录失败: {errorMsg}");

            _btnLoginAuth!.Enabled = true;
            _btnLoginAuth.Text = "登 录 邮 箱";
        }
    }

    private void SetStatus(string message)
    {
        if (_lblStatus != null && !IsDisposed)
            _lblStatus.Text = "  " + message;
    }
}
