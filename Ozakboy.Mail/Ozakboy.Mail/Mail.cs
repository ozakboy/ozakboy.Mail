using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Ozakboy.Mail.Core;
using Ozakboy.Mail.ViewModels;

namespace Ozakboy.Mail
{
    /// <summary>
    /// 郵件發送實作。底層採用 MailKit,同時提供同步 (<see cref="IMail"/>) 與非同步 (<see cref="IMailAsync"/>) 兩種介面。
    /// Mail sender implementation. Built on MailKit and exposing both the synchronous (<see cref="IMail"/>) and asynchronous (<see cref="IMailAsync"/>) contracts.
    /// </summary>
    /// <remarks>
    /// 附件契約:寄送成功後,呼叫端傳入的 <c>AttachmentsInfo.FileStream</c> 會由本套件逐一釋放。
    /// Attachment contract: after a successful send, the caller supplied <c>AttachmentsInfo.FileStream</c> instances are disposed by this library.
    /// </remarks>
    public class Mail : IMail, IMailAsync
    {
        private readonly VMailSettings? _MailSettings;

        /// <summary>
        /// 以組態根節點建構,會綁定其下的 <c>SmtpMailConfig</c> 區段。
        /// Creates an instance from the configuration root, binding the <c>SmtpMailConfig</c> section beneath it.
        /// </summary>
        /// <param name="_configuration">組態根節點(通常為 appsettings.json 建立的 IConfiguration)。The configuration root, typically built from appsettings.json.</param>
        public Mail(IConfiguration _configuration)
        {
            _MailSettings = _configuration.Get<VMailSettings>();
        }

        /// <summary>
        /// 以 SMTP 設定物件直接建構,適合設定來自環境變數或 Options 模式的情境。
        /// Creates an instance directly from an SMTP settings object, suited to environment variable or Options based configuration.
        /// </summary>
        /// <param name="smtpConfig">SMTP 設定。SMTP settings.</param>
        /// <exception cref="ArgumentNullException"><paramref name="smtpConfig"/> 為 null 時擲出。Thrown when <paramref name="smtpConfig"/> is null.</exception>
        public Mail(VSmtpMailConfig smtpConfig)
        {
            if (smtpConfig == null)
                throw new ArgumentNullException(nameof(smtpConfig));

            _MailSettings = new VMailSettings { SmtpMailConfig = smtpConfig };
        }

        /// <summary>
        /// 發送信件。
        /// Sends an email synchronously.
        /// </summary>
        /// <param name="ReceiveInfos">收件人清單,傳入 null 視同空清單。Recipient list; null is treated as an empty list.</param>
        /// <param name="CCInfos">副本收件人清單,傳入 null 視同空清單。CC recipient list; null is treated as an empty list.</param>
        /// <param name="AttachmentsInfos">附件清單,FileStream 為 null 的項目會被略過;寄送成功後串流由本套件釋放。Attachment list; entries with a null FileStream are skipped, and the streams are disposed by this library after a successful send.</param>
        /// <param name="MailSubject">郵件主旨。Mail subject.</param>
        /// <param name="MailBody">郵件內文。Mail body.</param>
        /// <param name="IsBodyHtml">內文是否為 HTML 格式,預設 true。Whether the body is HTML; default is true.</param>
        /// <exception cref="InvalidOperationException">SMTP 設定未正確配置,或連線 / 認證 / 傳輸失敗時擲出。Thrown when the SMTP settings are missing, or on connection, authentication or transport failure.</exception>
        public void SendMail(List<MailInfo> ReceiveInfos, List<MailInfo> CCInfos, List<AttachmentsInfo> AttachmentsInfos, string MailSubject, string MailBody, bool IsBodyHtml = true)
        {
            var Smtp = ResolveSmtpConfig();

            var message = MailTransport.BuildMessage(Smtp, ReceiveInfos, CCInfos, AttachmentsInfos, MailSubject, MailBody, IsBodyHtml);

            MailTransport.Send(Smtp, message);

            MailTransport.DisposeAttachmentStreams(AttachmentsInfos);
        }

        /// <summary>
        /// 非同步發送信件。
        /// Sends an email asynchronously.
        /// </summary>
        /// <param name="ReceiveInfos">收件人清單,傳入 null 視同空清單。Recipient list; null is treated as an empty list.</param>
        /// <param name="CCInfos">副本收件人清單,傳入 null 視同空清單。CC recipient list; null is treated as an empty list.</param>
        /// <param name="AttachmentsInfos">附件清單,FileStream 為 null 的項目會被略過;寄送成功後串流由本套件釋放。Attachment list; entries with a null FileStream are skipped, and the streams are disposed by this library after a successful send.</param>
        /// <param name="MailSubject">郵件主旨。Mail subject.</param>
        /// <param name="MailBody">郵件內文。Mail body.</param>
        /// <param name="IsBodyHtml">內文是否為 HTML 格式,預設 true。Whether the body is HTML; default is true.</param>
        /// <param name="cancellationToken">取消權杖。Cancellation token.</param>
        /// <returns>代表非同步發送作業的 <see cref="Task"/>。A <see cref="Task"/> representing the send operation.</returns>
        /// <exception cref="InvalidOperationException">SMTP 設定未正確配置,或連線 / 認證 / 傳輸失敗時擲出。Thrown when the SMTP settings are missing, or on connection, authentication or transport failure.</exception>
        public async Task SendMailAsync(List<MailInfo> ReceiveInfos, List<MailInfo> CCInfos, List<AttachmentsInfo> AttachmentsInfos, string MailSubject, string MailBody, bool IsBodyHtml = true, CancellationToken cancellationToken = default)
        {
            var Smtp = ResolveSmtpConfig();

            var message = MailTransport.BuildMessage(Smtp, ReceiveInfos, CCInfos, AttachmentsInfos, MailSubject, MailBody, IsBodyHtml);

            await MailTransport.SendAsync(Smtp, message, cancellationToken).ConfigureAwait(false);

            MailTransport.DisposeAttachmentStreams(AttachmentsInfos);
        }

        /// <summary>
        /// 取出 SMTP 設定,未正確配置時擲出例外(訊息自 1.0.x 起維持不變)。
        /// Resolves the SMTP settings, throwing when they are missing. The message is unchanged since 1.0.x.
        /// </summary>
        /// <returns>SMTP 設定。The SMTP settings.</returns>
        /// <exception cref="InvalidOperationException">SMTP 設定未正確配置時擲出。Thrown when the SMTP settings are missing.</exception>
        private VSmtpMailConfig ResolveSmtpConfig()
        {
            var Smtp = _MailSettings?.SmtpMailConfig;
            if (Smtp == null)
            {
                throw new InvalidOperationException("SMTP 設定未正確配置");
            }

            return Smtp;
        }
    }
}
