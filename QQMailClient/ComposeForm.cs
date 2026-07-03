using System.Drawing;

namespace QQMailClient;

public class ComposeForm : Form
{
    private TextBox _txtTo;
    private TextBox _txtSubject;
    private RichTextBox _txtBody;
    private Button _btnSend;
    private Button _btnCancel;
    private Button _btnAttach;
    private ListBox _lstAttachments;
    private Label _lblStatus;
    private CheckBox _chkHtml;

    public string ToAddress => _txtTo.Text.Trim();
    public string Subject => _txtSubject.Text.Trim();
    public string Body => _txtBody.Text;
    public bool IsHtml => _chkHtml.Checked;
    public List<string> Attachments { get; private set; } = new List<string>();

    public ComposeForm(string? to = null, string? subject = null)
    {
        Text = "写邮件";
        Width = 720;
        Height = 580;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.White;
        Font = new Font("Microsoft YaHei UI", 9);
        MinimumSize = new Size(600, 450);

        // 工具栏
        var toolBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 50,
            BackColor = Color.FromArgb(245, 245, 245)
        };

        _btnSend = new Button
        {
            Text = "📤 发送",
            Top = 10,
            Left = 15,
            Width = 90,
            Height = 30,
            BackColor = Color.FromArgb(0, 122, 204),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Microsoft YaHei UI", 10, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        _btnSend.FlatAppearance.BorderSize = 0;
        _btnSend.Click += BtnSend_Click;
        toolBar.Controls.Add(_btnSend);

        _btnAttach = new Button
        {
            Text = "📎 附件",
            Top = 10,
            Left = 115,
            Width = 80,
            Height = 30,
            BackColor = Color.White,
            ForeColor = Color.FromArgb(60, 60, 60),
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Microsoft YaHei UI", 9),
            Cursor = Cursors.Hand
        };
        _btnAttach.FlatAppearance.BorderColor = Color.FromArgb(200, 200, 200);
        _btnAttach.Click += BtnAttach_Click;
        toolBar.Controls.Add(_btnAttach);

        _chkHtml = new CheckBox
        {
            Text = "HTML格式",
            Top = 15,
            Left = 205,
            Width = 80,
            Height = 20,
            Font = new Font("Microsoft YaHei UI", 9),
            ForeColor = Color.FromArgb(60, 60, 60)
        };
        toolBar.Controls.Add(_chkHtml);

        _btnCancel = new Button
        {
            Text = "取消",
            Top = 10,
            Left = toolBar.Width - 95,
            Width = 70,
            Height = 30,
            BackColor = Color.White,
            ForeColor = Color.FromArgb(60, 60, 60),
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Microsoft YaHei UI", 9),
            Cursor = Cursors.Hand,
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        _btnCancel.FlatAppearance.BorderColor = Color.FromArgb(200, 200, 200);
        _btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
        toolBar.Controls.Add(_btnCancel);

        Controls.Add(toolBar);

        // 收件人区域
        var toPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 45,
            Padding = new Padding(15, 0, 15, 0)
        };

        var lblTo = new Label
        {
            Text = "收件人:",
            Top = 13,
            Left = 15,
            Width = 60,
            Font = new Font("Microsoft YaHei UI", 10),
            ForeColor = Color.FromArgb(100, 100, 100)
        };

        _txtTo = new TextBox
        {
            Top = 10,
            Left = 75,
            Width = toPanel.Width - 90,
            Height = 28,
            Font = new Font("Microsoft YaHei UI", 10),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        if (!string.IsNullOrEmpty(to))
            _txtTo.Text = to;

        toPanel.Controls.Add(lblTo);
        toPanel.Controls.Add(_txtTo);
        Controls.Add(toPanel);

        // 主题区域
        var subjectPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 45,
            Padding = new Padding(15, 0, 15, 0)
        };

        var lblSubject = new Label
        {
            Text = "主  题:",
            Top = 13,
            Left = 15,
            Width = 60,
            Font = new Font("Microsoft YaHei UI", 10),
            ForeColor = Color.FromArgb(100, 100, 100)
        };

        _txtSubject = new TextBox
        {
            Top = 10,
            Left = 75,
            Width = subjectPanel.Width - 90,
            Height = 28,
            Font = new Font("Microsoft YaHei UI", 10),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        if (!string.IsNullOrEmpty(subject))
            _txtSubject.Text = subject;

        subjectPanel.Controls.Add(lblSubject);
        subjectPanel.Controls.Add(_txtSubject);
        Controls.Add(subjectPanel);

        // 附件列表
        var attachPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 60,
            Padding = new Padding(15, 0, 15, 5),
            Visible = false
        };

        _lstAttachments = new ListBox
        {
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft YaHei UI", 9),
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.FromArgb(250, 250, 250)
        };
        _lstAttachments.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Delete && _lstAttachments.SelectedIndex >= 0)
            {
                Attachments.RemoveAt(_lstAttachments.SelectedIndex);
                _lstAttachments.Items.RemoveAt(_lstAttachments.SelectedIndex);
                if (_lstAttachments.Items.Count == 0)
                    attachPanel.Visible = false;
            }
        };
        attachPanel.Controls.Add(_lstAttachments);
        Controls.Add(attachPanel);

        // 正文区域
        var bodyPanel = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(15, 5, 15, 15)
        };

        _txtBody = new RichTextBox
        {
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft YaHei UI", 10),
            BorderStyle = BorderStyle.FixedSingle
        };

        bodyPanel.Controls.Add(_txtBody);
        Controls.Add(bodyPanel);

        // 状态栏
        _lblStatus = new Label
        {
            Text = "",
            Dock = DockStyle.Bottom,
            Height = 25,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.Gray,
            BackColor = Color.FromArgb(245, 245, 245),
            Font = new Font("Microsoft YaHei UI", 9),
            Padding = new Padding(10, 0, 0, 0)
        };
        Controls.Add(_lblStatus);

        // 调整Dock顺序
        toolBar.BringToFront();
        toPanel.BringToFront();
        subjectPanel.BringToFront();
        attachPanel.BringToFront();
        _lblStatus.BringToFront();

        // 添加删除附件的右键菜单
        var ctxMenu = new ContextMenuStrip();
        var removeItem = new ToolStripMenuItem("删除附件");
        removeItem.Click += (s, e) =>
        {
            if (_lstAttachments.SelectedIndex >= 0)
            {
                Attachments.RemoveAt(_lstAttachments.SelectedIndex);
                _lstAttachments.Items.RemoveAt(_lstAttachments.SelectedIndex);
                if (_lstAttachments.Items.Count == 0)
                    attachPanel.Visible = false;
            }
        };
        ctxMenu.Items.Add(removeItem);
        _lstAttachments.ContextMenuStrip = ctxMenu;
    }

    private void BtnAttach_Click(object? sender, EventArgs e)
    {
        using var ofd = new OpenFileDialog
        {
            Multiselect = true,
            Title = "选择附件"
        };

        if (ofd.ShowDialog(this) == DialogResult.OK)
        {
            var attachPanel = _lstAttachments.Parent as Panel;
            foreach (var file in ofd.FileNames)
            {
                if (!Attachments.Contains(file))
                {
                    Attachments.Add(file);
                    _lstAttachments.Items.Add(Path.GetFileName(file));
                }
            }
            if (attachPanel != null && _lstAttachments.Items.Count > 0)
                attachPanel.Visible = true;
        }
    }

    private void BtnSend_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_txtTo.Text))
        {
            SetStatus("请输入收件人地址");
            _txtTo.Focus();
            return;
        }

        if (string.IsNullOrWhiteSpace(_txtSubject.Text))
        {
            var result = MessageBox.Show(this, "邮件没有主题，是否继续发送？", "提示",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result != DialogResult.Yes)
                return;
        }

        _btnSend.Enabled = false;
        _btnSend.Text = "发送中...";
        SetStatus("正在发送邮件...");

        DialogResult = DialogResult.OK;
        Close();
    }

    private void SetStatus(string message)
    {
        _lblStatus.Text = message;
    }
}
