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
        /// 帳號。<see cref="SenderAddress"/> 留空時同時作為寄件者位址;留空則不進行 SMTP 認證。
        /// Account name. Also used as the sender address when <see cref="SenderAddress"/> is empty. Leave empty to skip SMTP authentication.
        /// </summary>
        public string UserName { get; set; } = string.Empty;

        /// <summary>
        /// 密碼。
        /// Account password.
        /// </summary>
        public string Password { get; set; } = string.Empty;

        /// <summary>
        /// 寄件者位址(選填)。留空時沿用 <see cref="UserName"/> 作為寄件者位址(與 1.1.0 行為相同);非空時以此作為寄件者位址,<see cref="UserName"/> 僅用於 SMTP 認證,適用寄件者與認證帳號分離的服務(如 AWS SES)或免驗證中繼。
        /// Sender address (optional). When empty, <see cref="UserName"/> is used as the sender address (same behaviour as 1.1.0); when set, this value becomes the sender address and <see cref="UserName"/> is used for SMTP authentication only — for providers whose credentials differ from the mailbox (e.g. AWS SES) and for unauthenticated relays.
        /// </summary>
        public string SenderAddress { get; set; } = string.Empty;

        /// <summary>
        /// 寄件者名稱。
        /// Sender display name.
        /// </summary>
        public string Name { get; set; } = string.Empty;
    }
}
