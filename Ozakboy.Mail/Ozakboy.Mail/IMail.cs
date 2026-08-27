using System.Collections.Generic;

namespace Ozakboy.Mail
{
    /// <summary>
    /// 同步郵件發送介面。簽章自 1.0.x 起維持不變,新增能力一律另開介面(見 <see cref="IMailAsync"/>)。
    /// Synchronous mail sending contract. The signature is unchanged since 1.0.x; new capabilities go into separate interfaces (see <see cref="IMailAsync"/>).
    /// </summary>
    public interface IMail
    {
        /// <summary>
        /// 發送郵件。
        /// Sends an email.
        /// </summary>
        /// <param name="ReceiveInfos">收件人。Recipient list.</param>
        /// <param name="CCInfos">副本收件人。CC recipient list.</param>
        /// <param name="AttachmentsInfos">附件。Attachment list.</param>
        /// <param name="MailSubject">標題。Mail subject.</param>
        /// <param name="MailBody">內文。Mail body.</param>
        /// <param name="IsBodyHtml">內文是否是HTML 預設 =  true 。Whether the body is HTML; default is true.</param>
        void SendMail(List<MailInfo> ReceiveInfos, List<MailInfo> CCInfos, List<AttachmentsInfo> AttachmentsInfos, string MailSubject, string MailBody, bool IsBodyHtml = true);
    }
}
