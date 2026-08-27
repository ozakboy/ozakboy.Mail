namespace Ozakboy.Mail.ViewModels
{
    /// <summary>
    /// 郵件設定根節點,對應組態檔最外層。
    /// Root mail settings object, matching the top level of the configuration file.
    /// </summary>
    public class VMailSettings
    {
        /// <summary>
        /// 郵件SMTP 設定。
        /// SMTP settings.
        /// </summary>
        public VSmtpMailConfig? SmtpMailConfig { get; set; }
    }

    /// <summary>
    /// SMTP 連線設定。
    /// SMTP connection settings.
    /// </summary>
    public class VSmtpMailConfig
    {
        /// <summary>
        /// 連線的Host。
        /// SMTP server host name.
        /// </summary>
        public string Host { get; set; } = string.Empty;

        /// <summary>
        /// 指定的Port。常見值:587(STARTTLS)、465(隱含 SSL)、25(明文)。
        /// SMTP port. Common values: 587 (STARTTLS), 465 (implicit SSL), 25 (plain).
        /// </summary>
        public int Port { get; set; }

        /// <summary>
        /// 帳號。同時作為寄件者位址;留空則不進行 SMTP 認證。
        /// Account name, also used as the sender address. Leave empty to skip SMTP authentication.
        /// </summary>
        public string UserName { get; set; } = string.Empty;

        /// <summary>
        /// 密碼。
        /// Account password.
        /// </summary>
        public string Password { get; set; } = string.Empty;

        /// <summary>
        /// 寄件者名稱。
        /// Sender display name.
        /// </summary>
        public string Name { get; set; } = string.Empty;
    }
}
