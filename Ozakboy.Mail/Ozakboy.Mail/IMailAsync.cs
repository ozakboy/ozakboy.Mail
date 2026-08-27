using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Ozakboy.Mail
{
    /// <summary>
    /// 非同步郵件發送介面。
    /// Asynchronous mail sending contract.
    /// </summary>
    /// <remarks>
    /// 1.1.0 新增。與 <see cref="IMail"/> 分離為獨立介面,避免對既有 <see cref="IMail"/> 實作者造成破壞性變更。
    /// Introduced in 1.1.0. Kept separate from <see cref="IMail"/> so existing implementers of
    /// <see cref="IMail"/> are not broken by a new interface member.
    /// </remarks>
    public interface IMailAsync
    {
        /// <summary>
        /// 非同步發送郵件。
        /// Sends an email asynchronously.
        /// </summary>
        /// <param name="ReceiveInfos">收件人清單,傳入 null 視同空清單。Recipient list; null is treated as an empty list.</param>
        /// <param name="CCInfos">副本收件人清單,傳入 null 視同空清單。CC recipient list; null is treated as an empty list.</param>
        /// <param name="AttachmentsInfos">附件清單,傳入 null 視同無附件。Attachment list; null means no attachment.</param>
        /// <param name="MailSubject">郵件主旨。Mail subject.</param>
        /// <param name="MailBody">郵件內文。Mail body.</param>
        /// <param name="IsBodyHtml">內文是否為 HTML 格式,預設 true。Whether the body is HTML; default is true.</param>
        /// <param name="cancellationToken">取消權杖。Cancellation token.</param>
        /// <returns>代表非同步發送作業的 <see cref="Task"/>。A <see cref="Task"/> representing the send operation.</returns>
        Task SendMailAsync(List<MailInfo> ReceiveInfos, List<MailInfo> CCInfos, List<AttachmentsInfo> AttachmentsInfos, string MailSubject, string MailBody, bool IsBodyHtml = true, CancellationToken cancellationToken = default);
    }
}
