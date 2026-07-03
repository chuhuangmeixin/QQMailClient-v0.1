using System.Drawing;
using MailKit;
using MimeKit;

namespace QQMailClient;

public class MainForm : Form
{
    private readonly MailService _mailService;
    private TreeView _treeFolders;
    private ListView _listMessages;
    private WebBrowser _webBrowser;
    private ToolStrip _toolStrip;
    private StatusStrip _statusStrip;
    private ToolStripStatusLabel _statusLabel;
    private ToolStripTextBox _searchBox;
    private ToolStripButton _btnReply;
    private ToolStripButton _btnForward;
    private ToolStripButton _btnDelete;
    private IMailFolder? _currentFolder;
    private IMessageSummary? _currentMessage;

    public MainForm(MailService mailService)
    {
        _mailService = mailService;
        _treeFolders = new TreeView();
        _listMessages = new ListView();
        _webBrowser = new WebBrowser();
        _toolStrip = new ToolStrip();
        _statusStrip = new StatusStrip();
        _statusLabel = new ToolStripStatusLabel();
        _searchBox = new ToolStripTextBox();
        _btnReply = new ToolStripButton();
        _btnForward = new ToolStripButton();
        _btnDelete = new ToolStripButton();

        Text = $"QQ邮箱客户端 - {mailService.Email}";
        Width = 1100;
        Height = 700;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.White;
        Font = new Font("Microsoft YaHei UI", 9);
        MinimumSize = new Size(800, 500);

        // 创建工具栏
        CreateToolStrip();

        // 创建状态栏
        CreateStatusStrip();

        // 创建主布局
        var mainSplit = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterDistance = 220,
            SplitterWidth = 4,
            BackColor = Color.FromArgb(240, 240, 240)
        };

        // 左侧文件夹面板
        var leftPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(250, 250, 250)
        };

        var folderLabel = new Label
        {
            Text = "  文件夹",
            Dock = DockStyle.Top,
            Height = 35,
            Font = new Font("Microsoft YaHei UI", 10, FontStyle.Bold),
            ForeColor = Color.FromArgb(80, 80, 80),
            TextAlign = ContentAlignment.MiddleLeft,
            BackColor = Color.FromArgb(245, 245, 245)
        };

        _treeFolders = new TreeView
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.None,
            BackColor = Color.FromArgb(250, 250, 250),
            Font = new Font("Microsoft YaHei UI", 10),
            FullRowSelect = true,
            ShowLines = false,
            ShowPlusMinus = true,
            HideSelection = false
        };
        _treeFolders.AfterSelect += TreeFolders_AfterSelect;

        leftPanel.Controls.Add(_treeFolders);
        leftPanel.Controls.Add(folderLabel);
        mainSplit.Panel1.Controls.Add(leftPanel);

        // 右侧邮件列表面板 + 详情面板
        var rightSplit = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterDistance = 280,
            SplitterWidth = 4,
            BackColor = Color.FromArgb(240, 240, 240)
        };

        // 邮件列表
        var listPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };

        var listHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 35,
            BackColor = Color.FromArgb(245, 245, 245)
        };

        var listTitle = new Label
        {
            Text = "  邮件列表",
            Dock = DockStyle.Left,
            Width = 100,
            Font = new Font("Microsoft YaHei UI", 10, FontStyle.Bold),
            ForeColor = Color.FromArgb(80, 80, 80),
            TextAlign = ContentAlignment.MiddleLeft
        };
        listHeader.Controls.Add(listTitle);

        var refreshBtn = new Button
        {
            Text = "🔄 刷新",
            Dock = DockStyle.Right,
            Width = 80,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.Transparent,
            ForeColor = Color.FromArgb(0, 122, 204),
            Font = new Font("Microsoft YaHei UI", 9),
            Cursor = Cursors.Hand
        };
        refreshBtn.FlatAppearance.BorderSize = 0;
        refreshBtn.Click += async (s, e) => await RefreshMessagesAsync();
        listHeader.Controls.Add(refreshBtn);

        _listMessages = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            GridLines = false,
            Font = new Font("Microsoft YaHei UI", 9),
            BackColor = Color.White,
            BorderStyle = BorderStyle.None,
            OwnerDraw = false,
            MultiSelect = false
        };
        _listMessages.Columns.Add("发件人", 180);
        _listMessages.Columns.Add("主题", 300);
        _listMessages.Columns.Add("日期", 150);
        _listMessages.SelectedIndexChanged += ListMessages_SelectedIndexChanged;

        listPanel.Controls.Add(_listMessages);
        listPanel.Controls.Add(listHeader);
        rightSplit.Panel1.Controls.Add(listPanel);

        // 邮件详情
        var detailPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };

        var detailHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 35,
            BackColor = Color.FromArgb(245, 245, 245)
        };

        var detailTitle = new Label
        {
            Text = "  邮件内容",
            Dock = DockStyle.Left,
            Width = 100,
            Font = new Font("Microsoft YaHei UI", 10, FontStyle.Bold),
            ForeColor = Color.FromArgb(80, 80, 80),
            TextAlign = ContentAlignment.MiddleLeft
        };
        detailHeader.Controls.Add(detailTitle);

        _webBrowser = new WebBrowser
        {
            Dock = DockStyle.Fill,
            ScriptErrorsSuppressed = true,
            WebBrowserShortcutsEnabled = true
        };

        detailPanel.Controls.Add(_webBrowser);
        detailPanel.Controls.Add(detailHeader);
        rightSplit.Panel2.Controls.Add(detailPanel);

        mainSplit.Panel2.Controls.Add(rightSplit);
        Controls.Add(mainSplit);
        Controls.Add(_toolStrip);
        Controls.Add(_statusStrip);

        // 调整Dock顺序
        _toolStrip.BringToFront();
        _statusStrip.BringToFront();

        // 加载完成后加载文件夹
        Load += async (s, e) => await LoadFoldersAsync();

        // 关闭时断开连接
        FormClosing += async (s, e) =>
        {
            try { await _mailService.DisconnectAsync(); } catch { }
        };
    }

    private void CreateToolStrip()
    {
        _toolStrip = new ToolStrip
        {
            GripStyle = ToolStripGripStyle.Hidden,
            Height = 40,
            BackColor = Color.FromArgb(0, 122, 204),
            RenderMode = ToolStripRenderMode.System,
            Font = new Font("Microsoft YaHei UI", 10)
        };

        var btnWrite = new ToolStripButton
        {
            Text = "✏️ 写邮件",
            DisplayStyle = ToolStripItemDisplayStyle.Text,
            ForeColor = Color.White,
            Padding = new Padding(10, 5, 10, 5),
            Margin = new Padding(5, 0, 5, 0),
            Font = new Font("Microsoft YaHei UI", 10, FontStyle.Bold)
        };
        btnWrite.Click += BtnWrite_Click;
        _toolStrip.Items.Add(btnWrite);

        _toolStrip.Items.Add(new ToolStripSeparator
        {
            ForeColor = Color.FromArgb(255, 255, 255, 100),
            Margin = new Padding(5, 5, 5, 5)
        });

        _btnReply = new ToolStripButton
        {
            Text = "↩️ 回复",
            DisplayStyle = ToolStripItemDisplayStyle.Text,
            ForeColor = Color.White,
            Padding = new Padding(8, 5, 8, 5),
            Enabled = false
        };
        _btnReply.Click += BtnReply_Click;
        _toolStrip.Items.Add(_btnReply);

        _btnForward = new ToolStripButton
        {
            Text = "↗️ 转发",
            DisplayStyle = ToolStripItemDisplayStyle.Text,
            ForeColor = Color.White,
            Padding = new Padding(8, 5, 8, 5),
            Enabled = false
        };
        _btnForward.Click += BtnForward_Click;
        _toolStrip.Items.Add(_btnForward);

        _btnDelete = new ToolStripButton
        {
            Text = "🗑️ 删除",
            DisplayStyle = ToolStripItemDisplayStyle.Text,
            ForeColor = Color.White,
            Padding = new Padding(8, 5, 8, 5),
            Enabled = false
        };
        _btnDelete.Click += BtnDelete_Click;
        _toolStrip.Items.Add(_btnDelete);

        // 使用一个固定宽度的标签作为占位来把搜索框推到右边
        var spacer = new ToolStripLabel
        {
            Text = "",
            AutoSize = false,
            Width = 300
        };
        _toolStrip.Items.Add(spacer);

        // 搜索框
        _searchBox = new ToolStripTextBox
        {
            Width = 200,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Microsoft YaHei UI", 9),
            Text = "搜索邮件..."
        };
        _searchBox.GotFocus += (s, e) =>
        {
            if (_searchBox.Text == "搜索邮件...")
                _searchBox.Text = "";
        };
        _searchBox.LostFocus += (s, e) =>
        {
            if (string.IsNullOrWhiteSpace(_searchBox.Text))
                _searchBox.Text = "搜索邮件...";
        };
        _searchBox.KeyDown += SearchBox_KeyDown;
        _toolStrip.Items.Add(_searchBox);

        var btnSearch = new ToolStripButton
        {
            Text = "🔍",
            DisplayStyle = ToolStripItemDisplayStyle.Text,
            ForeColor = Color.White,
            Padding = new Padding(10, 5, 10, 5)
        };
        btnSearch.Click += async (s, e) => await SearchMessagesAsync();
        _toolStrip.Items.Add(btnSearch);

        _toolStrip.Items.Add(new ToolStripSeparator
        {
            ForeColor = Color.FromArgb(255, 255, 255, 100),
            Margin = new Padding(5, 5, 5, 5)
        });

        var btnLogout = new ToolStripButton
        {
            Text = "🚪 退出",
            DisplayStyle = ToolStripItemDisplayStyle.Text,
            ForeColor = Color.White,
            Padding = new Padding(8, 5, 8, 5)
        };
        btnLogout.Click += (s, e) => Close();
        _toolStrip.Items.Add(btnLogout);
    }

    private void CreateStatusStrip()
    {
        _statusStrip = new StatusStrip
        {
            Height = 25,
            BackColor = Color.FromArgb(245, 245, 245),
            Font = new Font("Microsoft YaHei UI", 9)
        };

        _statusLabel = new ToolStripStatusLabel
        {
            Text = "就绪",
            ForeColor = Color.Gray
        };
        _statusStrip.Items.Add(_statusLabel);
    }

    private async Task LoadFoldersAsync()
    {
        SetStatus("正在加载文件夹...");
        try
        {
            var folders = await _mailService.GetFoldersAsync();
            _treeFolders.Nodes.Clear();

            var rootNode = _treeFolders.Nodes.Add("📧 我的邮箱");
            rootNode.Expand();

            TreeNode? inboxNode = null;

            foreach (var folder in folders)
            {
                string folderName = GetFolderDisplayName(folder.Name);
                string icon = GetFolderIcon(folder.Name);

                var node = rootNode.Nodes.Add($"{icon}  {folderName}");
                node.Tag = folder;

                // 默认选中收件箱
                if (folder.Name == "INBOX" || folder.Name.ToLower().Contains("inbox") ||
                    folder.Name.Contains("收件箱"))
                {
                    inboxNode = node;
                }
            }

            if (inboxNode != null)
                _treeFolders.SelectedNode = inboxNode;

            SetStatus($"已加载 {folders.Count} 个文件夹");
        }
        catch (Exception ex)
        {
            SetStatus($"加载文件夹失败: {ex.Message}");
            MessageBox.Show(this, $"加载文件夹失败: {ex.Message}", "错误",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private string GetFolderDisplayName(string name)
    {
        return name switch
        {
            "INBOX" => "收件箱",
            "Sent" or "Sent Messages" => "已发送",
            "Drafts" => "草稿箱",
            "Trash" or "Deleted Messages" => "已删除",
            "Junk" or "Spam" or "垃圾邮件" => "垃圾邮件",
            _ => name
        };
    }

    private string GetFolderIcon(string name)
    {
        return name.ToLower() switch
        {
            "inbox" => "📥",
            "sent" or "sent messages" => "📤",
            "drafts" => "📝",
            "trash" or "deleted messages" or "已删除" => "🗑️",
            "junk" or "spam" => "🚫",
            _ => "📁"
        };
    }

    private async void TreeFolders_AfterSelect(object? sender, TreeViewEventArgs e)
    {
        if (e.Node?.Tag is IMailFolder folder)
        {
            _currentFolder = folder;
            await RefreshMessagesAsync();
        }
    }

    private async Task RefreshMessagesAsync()
    {
        if (_currentFolder == null) return;

        SetStatus($"正在加载 {_currentFolder.Name} 中的邮件...");
        try
        {
            var messages = await _mailService.GetMessagesAsync(_currentFolder, 100);

            _listMessages.Items.Clear();
            _webBrowser.DocumentText = "";
            UpdateToolbarEnabled(false);

            foreach (var msg in messages)
            {
                var from = msg.Envelope.From?.FirstOrDefault()?.ToString() ?? "(未知发件人)";
                var subject = msg.Envelope.Subject ?? "(无主题)";
                var date = msg.InternalDate.HasValue
                    ? msg.InternalDate.Value.LocalDateTime.ToString("yyyy-MM-dd HH:mm")
                    : "";

                var item = new ListViewItem(new[] { from, subject, date });
                item.Tag = msg;

                // 未读邮件加粗
                if (msg.Flags == null || !msg.Flags.Value.HasFlag(MessageFlags.Seen))
                {
                    item.Font = new Font(_listMessages.Font, FontStyle.Bold);
                }

                _listMessages.Items.Add(item);
            }

            SetStatus($"共 {messages.Count} 封邮件");
        }
        catch (Exception ex)
        {
            SetStatus($"加载邮件失败: {ex.Message}");
            MessageBox.Show(this, $"加载邮件失败: {ex.Message}", "错误",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async void ListMessages_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_listMessages.SelectedItems.Count == 0 || _currentFolder == null) return;

        var item = _listMessages.SelectedItems[0];
        if (item.Tag is IMessageSummary summary)
        {
            _currentMessage = summary;
            UpdateToolbarEnabled(true);
            await LoadMessageBodyAsync(summary);
        }
    }

    private async Task LoadMessageBodyAsync(IMessageSummary summary)
    {
        try
        {
            SetStatus("正在加载邮件内容...");
            var message = await _mailService.GetMessageAsync(_currentFolder!, summary.UniqueId);

            // 标记为已读
            if (summary.Flags == null || !summary.Flags.Value.HasFlag(MessageFlags.Seen))
            {
                await _mailService.SetMessageFlagsAsync(_currentFolder!, summary.UniqueId, MessageFlags.Seen, true);
                // 更新列表中的显示
                foreach (ListViewItem item in _listMessages.Items)
                {
                    if (item.Tag is IMessageSummary s && s.UniqueId == summary.UniqueId)
                    {
                        item.Font = _listMessages.Font;
                        break;
                    }
                }
            }

            // 构建HTML显示
            var from = message.From?.FirstOrDefault()?.ToString() ?? "";
            var to = string.Join(", ", message.To.Mailboxes.Select(m => m.ToString()));
            var subject = message.Subject ?? "(无主题)";
            var date = message.Date.LocalDateTime.ToString("yyyy-MM-dd HH:mm:ss");

            var body = _mailService.GetMessageBody(message);
            bool isHtml = message.HtmlBody != null;

            var html = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <style>
        body {{ font-family: 'Microsoft YaHei UI', Arial, sans-serif; margin: 0; padding: 15px; }}
        .header {{ border-bottom: 1px solid #eee; padding-bottom: 10px; margin-bottom: 15px; }}
        .subject {{ font-size: 18px; font-weight: bold; color: #333; margin-bottom: 10px; }}
        .meta {{ font-size: 12px; color: #666; line-height: 1.8; }}
        .meta label {{ color: #999; display: inline-block; width: 60px; }}
        .body {{ margin-top: 15px; line-height: 1.6; font-size: 14px; color: #333; }}
    </style>
</head>
<body>
    <div class='header'>
        <div class='subject'>{System.Web.HttpUtility.HtmlEncode(subject)}</div>
        <div class='meta'>
            <div><label>发件人:</label>{System.Web.HttpUtility.HtmlEncode(from)}</div>
            <div><label>收件人:</label>{System.Web.HttpUtility.HtmlEncode(to)}</div>
            <div><label>时  间:</label>{date}</div>
        </div>
    </div>
    <div class='body'>
        {(isHtml ? body : "<pre style='font-family: inherit; white-space: pre-wrap;'>" + System.Web.HttpUtility.HtmlEncode(body) + "</pre>")}
    </div>
</body>
</html>";

            _webBrowser.DocumentText = html;
            SetStatus("邮件加载完成");
        }
        catch (Exception ex)
        {
            SetStatus($"加载邮件内容失败: {ex.Message}");
            _webBrowser.DocumentText = $"<p style='color:red'>加载失败: {ex.Message}</p>";
        }
    }

    private async void SearchBox_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true;
            await SearchMessagesAsync();
        }
    }

    private async Task SearchMessagesAsync()
    {
        if (_currentFolder == null) return;

        var keyword = _searchBox.Text?.Trim();
        if (string.IsNullOrEmpty(keyword) || keyword == "搜索邮件...")
        {
            await RefreshMessagesAsync();
            return;
        }

        SetStatus($"正在搜索 '{keyword}' ...");
        try
        {
            var results = await _mailService.SearchMessagesAsync(_currentFolder, keyword, 100);

            _listMessages.Items.Clear();
            _webBrowser.DocumentText = "";

            foreach (var msg in results)
            {
                var from = msg.Envelope.From?.FirstOrDefault()?.ToString() ?? "(未知发件人)";
                var subject = msg.Envelope.Subject ?? "(无主题)";
                var date = msg.InternalDate.HasValue
                    ? msg.InternalDate.Value.LocalDateTime.ToString("yyyy-MM-dd HH:mm")
                    : "";

                var item = new ListViewItem(new[] { from, subject, date });
                item.Tag = msg;

                if (msg.Flags == null || !msg.Flags.Value.HasFlag(MessageFlags.Seen))
                {
                    item.Font = new Font(_listMessages.Font, FontStyle.Bold);
                }

                _listMessages.Items.Add(item);
            }

            SetStatus($"找到 {results.Count} 封相关邮件");
        }
        catch (Exception ex)
        {
            SetStatus($"搜索失败: {ex.Message}");
        }
    }

    private void BtnWrite_Click(object? sender, EventArgs e)
    {
        using var compose = new ComposeForm();
        if (compose.ShowDialog(this) == DialogResult.OK)
        {
            _ = SendEmailAsync(compose.ToAddress, compose.Subject, compose.Body, compose.IsHtml, compose.Attachments);
        }
    }

    private void BtnReply_Click(object? sender, EventArgs e)
    {
        if (_currentMessage?.Envelope.From == null) return;

        var from = _currentMessage.Envelope.From.FirstOrDefault()?.ToString() ?? "";
        var subject = "Re: " + (_currentMessage.Envelope.Subject ?? "");

        using var compose = new ComposeForm(from, subject);
        if (compose.ShowDialog(this) == DialogResult.OK)
        {
            _ = SendEmailAsync(compose.ToAddress, compose.Subject, compose.Body, compose.IsHtml, compose.Attachments);
        }
    }

    private void BtnForward_Click(object? sender, EventArgs e)
    {
        if (_currentMessage == null) return;

        var subject = "Fwd: " + (_currentMessage.Envelope.Subject ?? "");

        using var compose = new ComposeForm(null, subject);
        if (compose.ShowDialog(this) == DialogResult.OK)
        {
            _ = SendEmailAsync(compose.ToAddress, compose.Subject, compose.Body, compose.IsHtml, compose.Attachments);
        }
    }

    private async void BtnDelete_Click(object? sender, EventArgs e)
    {
        if (_currentMessage == null || _currentFolder == null) return;

        var result = MessageBox.Show(this, "确定要删除这封邮件吗？", "确认删除",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);

        if (result != DialogResult.Yes) return;

        try
        {
            SetStatus("正在删除邮件...");
            await _mailService.DeleteMessageAsync(_currentFolder, _currentMessage.UniqueId);
            await RefreshMessagesAsync();
            _currentMessage = null;
            UpdateToolbarEnabled(false);
            SetStatus("邮件已删除");
        }
        catch (Exception ex)
        {
            SetStatus($"删除失败: {ex.Message}");
            MessageBox.Show(this, $"删除失败: {ex.Message}", "错误",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task SendEmailAsync(string to, string subject, string body, bool isHtml, List<string> attachments)
    {
        try
        {
            SetStatus("正在发送邮件...");
            await _mailService.SendEmailAsync(to, subject, body, isHtml, attachments);
            SetStatus("邮件发送成功！");
            MessageBox.Show(this, "邮件发送成功！", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);

            // 刷新当前文件夹
            await RefreshMessagesAsync();
        }
        catch (Exception ex)
        {
            SetStatus($"发送失败: {ex.Message}");
            MessageBox.Show(this, $"发送失败: {ex.Message}", "错误",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void UpdateToolbarEnabled(bool hasSelection)
    {
        _btnReply.Enabled = hasSelection;
        _btnForward.Enabled = hasSelection;
        _btnDelete.Enabled = hasSelection;
    }

    private void SetStatus(string message)
    {
        if (_statusLabel != null && !_statusStrip.IsDisposed)
            _statusLabel.Text = message;
    }
}
