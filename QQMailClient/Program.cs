namespace QQMailClient;

static class Program
{
    /// <summary>
    ///  QQ邮箱客户端主入口
    /// </summary>
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        // 显示登录窗体
        using var loginForm = new LoginForm();
        if (loginForm.ShowDialog() == DialogResult.OK && loginForm.LoginSuccess)
        {
            // 登录成功，创建邮件服务并打开主窗体
            var mailService = new MailService();
            try
            {
                // 重新建立连接（登录窗体已验证过账号密码）
                mailService.LoginAsync(loginForm.Email!, loginForm.AuthCode!).Wait();

                Application.Run(new MainForm(mailService));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"连接邮箱服务器失败: {ex.Message}", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                mailService.DisconnectAsync().Wait();
                mailService.Dispose();
            }
        }
    }
}
