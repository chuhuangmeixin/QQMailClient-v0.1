using MailKit;
using MailKit.Net.Imap;
using MailKit.Net.Smtp;
using MailKit.Search;
using MimeKit;
using MimeKit.Text;

namespace QQMailClient;

public class MailService : IDisposable
{
    private readonly ImapClient _imapClient;
    private readonly SmtpClient _smtpClient;
    private string _email = string.Empty;
    private string _authCode = string.Empty;
    private bool _disposed;

    public bool IsConnected => _imapClient.IsConnected && _imapClient.IsAuthenticated;
    public string Email => _email;

    public MailService()
    {
        _imapClient = new ImapClient();
        _smtpClient = new SmtpClient();
    }

    /// <summary>
    /// 使用QQ邮箱和授权码登录
    /// </summary>
    public async Task LoginAsync(string email, string authCode)
    {
        _email = email;
        _authCode = authCode;

        // 连接IMAP服务器
        await _imapClient.ConnectAsync("imap.qq.com", 993, true);
        await _imapClient.AuthenticateAsync(email, authCode);

        // 连接SMTP服务器
        await _smtpClient.ConnectAsync("smtp.qq.com", 465, true);
        await _smtpClient.AuthenticateAsync(email, authCode);
    }

    /// <summary>
    /// 获取所有文件夹
    /// </summary>
    public async Task<List<IMailFolder>> GetFoldersAsync()
    {
        var personal = _imapClient.GetFolder(_imapClient.PersonalNamespaces[0]);
        var folders = new List<IMailFolder>();

        await AddFolderRecursive(personal, folders);
        return folders;
    }

    private async Task AddFolderRecursive(IMailFolder folder, List<IMailFolder> folders)
    {
        folders.Add(folder);
        try
        {
            var subfolders = await folder.GetSubfoldersAsync();
            foreach (var subfolder in subfolders)
            {
                await AddFolderRecursive(subfolder, folders);
            }
        }
        catch
        {
            // 忽略无法获取子文件夹的错误
        }
    }

    /// <summary>
    /// 获取邮件列表
    /// </summary>
    public async Task<List<IMessageSummary>> GetMessagesAsync(IMailFolder folder, int count = 50)
    {
        await folder.OpenAsync(FolderAccess.ReadOnly);

        if (folder.Count == 0)
            return new List<IMessageSummary>();

        // 获取最近N封邮件的UID
        int startIndex = Math.Max(0, folder.Count - count);
        var allUids = await folder.SearchAsync(SearchQuery.All);

        var recentUids = allUids
            .Skip(Math.Max(0, allUids.Count - count))
            .Reverse()
            .ToList();

        var summaries = await folder.FetchAsync(recentUids,
            MessageSummaryItems.UniqueId |
            MessageSummaryItems.Envelope |
            MessageSummaryItems.Flags |
            MessageSummaryItems.InternalDate |
            MessageSummaryItems.PreviewText);

        return summaries.ToList();
    }

    /// <summary>
    /// 获取邮件正文
    /// </summary>
    public async Task<MimeMessage> GetMessageAsync(IMailFolder folder, UniqueId uid)
    {
        await folder.OpenAsync(FolderAccess.ReadOnly);
        return await folder.GetMessageAsync(uid);
    }

    /// <summary>
    /// 获取邮件正文文本
    /// </summary>
    public string GetMessageBody(MimeMessage message)
    {
        if (message.HtmlBody != null)
            return message.HtmlBody;

        if (message.TextBody != null)
            return message.TextBody;

        return string.Empty;
    }

    /// <summary>
    /// 发送邮件
    /// </summary>
    public async Task SendEmailAsync(string to, string subject, string body, bool isHtml = false, List<string>? attachments = null)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(string.Empty, _email));
        message.To.Add(new MailboxAddress(string.Empty, to));
        message.Subject = subject;

        var builder = new BodyBuilder();
        if (isHtml)
            builder.HtmlBody = body;
        else
            builder.TextBody = body;

        if (attachments != null)
        {
            foreach (var file in attachments)
            {
                if (File.Exists(file))
                    builder.Attachments.Add(file);
            }
        }

        message.Body = builder.ToMessageBody();

        await _smtpClient.SendAsync(message);
    }

    /// <summary>
    /// 标记邮件为已读/未读
    /// </summary>
    public async Task SetMessageFlagsAsync(IMailFolder folder, UniqueId uid, MessageFlags flags, bool set)
    {
        await folder.OpenAsync(FolderAccess.ReadWrite);
        await folder.AddFlagsAsync(uid, flags, true);
    }

    /// <summary>
    /// 删除邮件（移到垃圾箱）
    /// </summary>
    public async Task DeleteMessageAsync(IMailFolder folder, UniqueId uid)
    {
        await folder.OpenAsync(FolderAccess.ReadWrite);

        // 尝试移到垃圾箱
        try
        {
            var personal = _imapClient.GetFolder(_imapClient.PersonalNamespaces[0]);
            var subfolders = await personal.GetSubfoldersAsync();
            IMailFolder? trash = null;

            foreach (var f in subfolders)
            {
                if (f.Name == "已删除" || f.Name.ToLower() == "trash" || f.Name.ToLower().Contains("trash"))
                {
                    trash = f;
                    break;
                }
            }

            if (trash != null)
            {
                await folder.MoveToAsync(uid, trash);
            }
            else
            {
                await folder.AddFlagsAsync(uid, MessageFlags.Deleted, true);
                await folder.ExpungeAsync();
            }
        }
        catch
        {
            // 如果失败，直接标记删除
            await folder.AddFlagsAsync(uid, MessageFlags.Deleted, true);
            await folder.ExpungeAsync();
        }
    }

    /// <summary>
    /// 搜索邮件
    /// </summary>
    public async Task<List<IMessageSummary>> SearchMessagesAsync(IMailFolder folder, string keyword, int count = 50)
    {
        await folder.OpenAsync(FolderAccess.ReadOnly);

        var query = SearchQuery.SubjectContains(keyword).Or(SearchQuery.BodyContains(keyword));
        var uids = await folder.SearchAsync(query);

        if (uids.Count == 0)
            return new List<IMessageSummary>();

        var recentUids = uids.Reverse().Take(count).ToList();

        var summaries = await folder.FetchAsync(recentUids,
            MessageSummaryItems.UniqueId |
            MessageSummaryItems.Envelope |
            MessageSummaryItems.Flags |
            MessageSummaryItems.InternalDate |
            MessageSummaryItems.PreviewText);

        return summaries.ToList();
    }

    /// <summary>
    /// 获取未读邮件数量
    /// </summary>
    public async Task<int> GetUnreadCountAsync(IMailFolder folder)
    {
        await folder.OpenAsync(FolderAccess.ReadOnly);
        var uids = await folder.SearchAsync(SearchQuery.NotSeen);
        return uids.Count;
    }

    /// <summary>
    /// 断开连接
    /// </summary>
    public async Task DisconnectAsync()
    {
        if (_imapClient.IsConnected)
            await _imapClient.DisconnectAsync(true);

        if (_smtpClient.IsConnected)
            await _smtpClient.DisconnectAsync(true);
    }

    public void Dispose()
    {
        if (_disposed) return;

        _imapClient.Dispose();
        _smtpClient.Dispose();
        _disposed = true;
    }
}
