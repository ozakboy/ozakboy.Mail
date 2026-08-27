using System.IO;

namespace Ozakboy.Mail
{
    /// <summary>
    /// 附件內容。
    /// An email attachment.
    /// </summary>
    /// <remarks>
    /// 串流所有權契約:寄送成功後,<see cref="FileStream"/> 會由本套件呼叫 Dispose 釋放,呼叫端不需(也不應)重複釋放。
    /// Stream ownership contract: after a successful send this library disposes <see cref="FileStream"/>; callers neither need to nor should dispose it again.
    /// </remarks>
    public class AttachmentsInfo
    {
        /// <summary>
        /// 檔案內容。為 null 時該筆附件會被略過。
        /// Attachment content. When null, the entry is skipped.
        /// </summary>
        public Stream? FileStream { get; set; }

        /// <summary>
        /// 檔案名稱。
        /// Attachment file name.
        /// </summary>
        public string FileName { get; set; } = string.Empty;

        /// <summary>
        /// 檔案類型(MIME type),未填或無法解析時採用 application/octet-stream。
        /// MIME content type; falls back to application/octet-stream when empty or unparsable.
        /// </summary>
        public string FileType { get; set; } = string.Empty;
    }
}
