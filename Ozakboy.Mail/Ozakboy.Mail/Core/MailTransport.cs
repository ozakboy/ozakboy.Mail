using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using Ozakboy.Mail.ViewModels;

namespace Ozakboy.Mail.Core
{
    /// <summary>
    /// 郵件傳輸核心。負責把呼叫端資料組成 <see cref="MimeMessage"/>,並透過 MailKit 送出。
    /// Mail transport core. Builds a <see cref="MimeMessage"/> from caller data and delivers it through MailKit.
    /// </summary>
    /// <remarks>
    /// 同步與非同步路徑共用同一套組裝邏輯,確保兩者行為完全一致。
    /// 內部型別,不屬於公開 API,可自由調整。
    /// The sync and async paths share the same message-building logic so both behave identically.
    /// This is an internal type and is not part of the public API surface.
    /// </remarks>
    internal static class MailTransport
    {
        /// <summary>
        /// 附件未指定類型(或類型無法解析)時採用的預設 MIME 類型。
        /// Default MIME type used when an attachment has no (or an unparsable) content type.
        /// </summary>
        private const string DefaultAttachmentMimeType = "application/octet-stream";

        /// <summary>
        /// 依呼叫端資料組出可直接送出的 <see cref="MimeMessage"/>。
        /// Builds a ready-to-send <see cref="MimeMessage"/> from the caller supplied data.
        /// </summary>
        /// <param name="smtpConfig">SMTP 設定。寄件者位址取 SenderAddress,留空時退回 UserName;顯示名稱取 Name。SMTP settings. The sender address comes from SenderAddress, falling back to UserName when it is empty; the display name comes from Name.</param>
        /// <param name="receiveInfos">收件人清單,null 視同空清單。Recipient list; null is treated as an empty list.</param>
        /// <param name="ccInfos">副本收件人清單,null 視同空清單。CC list; null is treated as an empty list.</param>
        /// <param name="attachmentsInfos">附件清單,FileStream 為 null 的項目會被略過。Attachment list; entries whose FileStream is null are skipped.</param>
        /// <param name="mailSubject">郵件主旨。Mail subject.</param>
        /// <param name="mailBody">郵件內文。Mail body.</param>
        /// <param name="isBodyHtml">true 時寫入 HtmlBody,false 時寫入 TextBody。Writes HtmlBody when true, TextBody when false.</param>
        /// <returns>組裝完成的郵件。The assembled message.</returns>
        internal static MimeMessage BuildMessage(
            VSmtpMailConfig smtpConfig,
            List<MailInfo> receiveInfos,
            List<MailInfo> ccInfos,
            List<AttachmentsInfo> attachmentsInfos,
            string mailSubject,
            string mailBody,
            bool isBodyHtml)
        {
            var message = new MimeMessage();

            // 寄件者:SenderAddress 非空時優先,否則沿用 UserName(1.1.0 行為)
            // Sender: SenderAddress wins when set; otherwise falls back to UserName (1.1.0 behaviour).
            var senderAddress = string.IsNullOrEmpty(smtpConfig.SenderAddress)
                ? smtpConfig.UserName
                : smtpConfig.SenderAddress;
            message.From.Add(new MailboxAddress(smtpConfig.Name, senderAddress));

            // 主旨
            message.Subject = mailSubject ?? string.Empty;

            // 收件者
            if (receiveInfos != null)
            {
                foreach (var item in receiveInfos)
                {
                    if (item == null)
                        continue;

                    message.To.Add(new MailboxAddress(item.Name, item.Address));
                }
            }

            // 副本收件者
            if (ccInfos != null)
            {
                foreach (var item in ccInfos)
                {
                    if (item == null)
                        continue;

                    message.Cc.Add(new MailboxAddress(item.Name, item.Address));
                }
            }

            var builder = new BodyBuilder();
            if (isBodyHtml)
            {
                builder.HtmlBody = mailBody ?? string.Empty;
            }
            else
            {
                builder.TextBody = mailBody ?? string.Empty;
            }

            // 附件:FileStream 為 null 的項目直接略過(與 1.0.x 行為一致)
            if (attachmentsInfos != null)
            {
                foreach (var item in attachmentsInfos)
                {
                    if (item == null || item.FileStream == null)
                        continue;

                    builder.Attachments.Add(CreateAttachmentPart(item.FileStream, item.FileName, item.FileType));
                }
            }

            message.Body = builder.ToMessageBody();
            return message;
        }

        /// <summary>
        /// 同步送出郵件。
        /// Sends the message synchronously.
        /// </summary>
        /// <param name="smtpConfig">SMTP 設定。SMTP settings.</param>
        /// <param name="message">已組裝完成的郵件。The assembled message.</param>
        /// <exception cref="InvalidOperationException">連線 / 認證 / 傳輸失敗時擲出,InnerException 保留原始例外。Thrown on connection, authentication or transport failure; the original exception is kept as InnerException.</exception>
        internal static void Send(VSmtpMailConfig smtpConfig, MimeMessage message)
        {
            using (var client = new SmtpClient())
            {
                try
                {
                    // SecureSocketOptions.Auto:465 隱含 SSL 與 587 STARTTLS 皆可自動判定
                    client.Connect(smtpConfig.Host, smtpConfig.Port, SecureSocketOptions.Auto);

                    if (!string.IsNullOrEmpty(smtpConfig.UserName))
                        client.Authenticate(smtpConfig.UserName, smtpConfig.Password);

                    client.Send(message);
                    client.Disconnect(true);
                }
                catch (Exception ex) when (IsTransportFailure(ex))
                {
                    throw CreateSendFailure(smtpConfig, ex);
                }
            }
        }

        /// <summary>
        /// 非同步送出郵件。
        /// Sends the message asynchronously.
        /// </summary>
        /// <param name="smtpConfig">SMTP 設定。SMTP settings.</param>
        /// <param name="message">已組裝完成的郵件。The assembled message.</param>
        /// <param name="cancellationToken">取消權杖。Cancellation token.</param>
        /// <returns>代表非同步發送作業的 <see cref="Task"/>。A <see cref="Task"/> representing the send operation.</returns>
        /// <exception cref="InvalidOperationException">連線 / 認證 / 傳輸失敗時擲出,InnerException 保留原始例外。Thrown on connection, authentication or transport failure; the original exception is kept as InnerException.</exception>
        internal static async Task SendAsync(VSmtpMailConfig smtpConfig, MimeMessage message, CancellationToken cancellationToken)
        {
            using (var client = new SmtpClient())
            {
                try
                {
                    await client.ConnectAsync(smtpConfig.Host, smtpConfig.Port, SecureSocketOptions.Auto, cancellationToken).ConfigureAwait(false);

                    if (!string.IsNullOrEmpty(smtpConfig.UserName))
                        await client.AuthenticateAsync(smtpConfig.UserName, smtpConfig.Password, cancellationToken).ConfigureAwait(false);

                    await client.SendAsync(message, cancellationToken).ConfigureAwait(false);
                    await client.DisconnectAsync(true, cancellationToken).ConfigureAwait(false);
                }
                catch (Exception ex) when (IsTransportFailure(ex))
                {
                    throw CreateSendFailure(smtpConfig, ex);
                }
            }
        }

        /// <summary>
        /// 釋放呼叫端傳入的附件串流(公開行為契約:寄送成功後由本套件關閉)。
        /// Disposes the caller supplied attachment streams (public contract: this library closes them after a successful send).
        /// </summary>
        /// <param name="attachmentsInfos">附件清單,可為 null。Attachment list; may be null.</param>
        internal static void DisposeAttachmentStreams(List<AttachmentsInfo> attachmentsInfos)
        {
            if (attachmentsInfos == null)
                return;

            foreach (var item in attachmentsInfos)
            {
                if (item == null || item.FileStream == null)
                    continue;

                item.FileStream.Dispose();
            }
        }

        /// <summary>
        /// 產生與 1.0.x 完全相同格式的診斷例外。
        /// Creates the diagnostic exception using the exact wording shipped since 1.0.x.
        /// </summary>
        /// <param name="smtpConfig">SMTP 設定。SMTP settings.</param>
        /// <param name="innerException">原始例外。The original exception.</param>
        /// <returns>包裝後的例外。The wrapped exception.</returns>
        internal static InvalidOperationException CreateSendFailure(VSmtpMailConfig smtpConfig, Exception innerException)
        {
            return new InvalidOperationException(
                $"郵件發送失敗。請檢查：\n" +
                $"1. 網路連線是否正常\n" +
                $"2. SMTP 設定是否正確 (Host: {smtpConfig.Host}, Port: {smtpConfig.Port})\n" +
                $"3. 防火牆是否允許 Port {smtpConfig.Port} 的對外連線\n" +
                $"4. 帳號密碼是否正確\n" +
                $"詳細錯誤：{innerException.Message}",
                innerException);
        }

        /// <summary>
        /// 判斷例外是否屬於「應包裝成診斷訊息」的傳輸失敗。取消(<see cref="OperationCanceledException"/>)不在此列,會原樣往上拋。
        /// Determines whether an exception is a transport failure that should be wrapped. Cancellation is excluded and propagates as-is.
        /// </summary>
        /// <param name="ex">待判斷的例外。The exception to inspect.</param>
        /// <returns>true 表示應包裝。true when the exception should be wrapped.</returns>
        private static bool IsTransportFailure(Exception ex)
        {
            return ex is CommandException          // 含 SmtpCommandException
                || ex is ProtocolException         // 含 SmtpProtocolException
                || ex is AuthenticationException
                || ex is SslHandshakeException
                || ex is ServiceNotConnectedException
                || ex is ServiceNotAuthenticatedException
                || ex is SocketException
                || ex is IOException
                || ex is TimeoutException;
        }

        /// <summary>
        /// 由 <see cref="AttachmentsInfo"/> 的欄位建立附件 MIME 區段。
        /// Creates the attachment MIME part from the fields of an <see cref="AttachmentsInfo"/>.
        /// </summary>
        /// <param name="fileStream">附件內容串流,呼叫端已確認非 null。Attachment content stream; the caller has verified it is non-null.</param>
        /// <param name="fileName">附件檔名,可為空。Attachment file name; may be empty.</param>
        /// <param name="fileType">附件 MIME 類型,可為空。Attachment MIME type; may be empty.</param>
        /// <returns>附件區段。The attachment part.</returns>
        private static MimePart CreateAttachmentPart(Stream fileStream, string fileName, string fileType)
        {
            var part = new MimePart(ResolveContentType(fileType))
            {
                Content = new MimeContent(fileStream),
                ContentDisposition = new ContentDisposition(ContentDisposition.Attachment),
                ContentTransferEncoding = ContentEncoding.Base64,
            };

            // 檔名可省略(與 1.0.x 的 System.Net.Mail.Attachment 行為一致)
            if (!string.IsNullOrEmpty(fileName))
                part.FileName = fileName;

            return part;
        }

        /// <summary>
        /// 解析附件 MIME 類型,未指定或無法解析時退回 application/octet-stream。
        /// Resolves the attachment MIME type, falling back to application/octet-stream when missing or unparsable.
        /// </summary>
        /// <param name="fileType">附件類型字串。The raw content type string.</param>
        /// <returns>解析結果。The resolved content type.</returns>
        private static ContentType ResolveContentType(string fileType)
        {
            if (!string.IsNullOrEmpty(fileType))
            {
                try
                {
                    return ContentType.Parse(fileType);
                }
                catch (ParseException)
                {
                    // 無法解析時退回預設類型,不讓呼叫端因為填錯類型就完全寄不出去
                }
                catch (ArgumentException)
                {
                    // 同上
                }
            }

            return ContentType.Parse(DefaultAttachmentMimeType);
        }
    }
}
