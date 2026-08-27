using Microsoft.AspNetCore.Mvc;
using System.Net.Mime;

namespace Ozakboy.Mail.WebApiTest.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SendEmailController : ControllerBase
    {
        private readonly IMail _mail;
        private readonly IMailAsync _mailAsync;

        public SendEmailController(IMail mail, IMailAsync mailAsync)
        {
            _mail = mail;
            _mailAsync = mailAsync;
        }

        /// <summary>
        /// 同步寄信範例
        /// </summary>
        [HttpGet]
        public IActionResult Get()
        {
            _mail.SendMail(BuildReceivers(), BuildCC(), BuildAttachments(), "測試寄信標題（同步）", "測試寄信功能", false);
            return Ok();
        }

        /// <summary>
        /// 非同步寄信範例（1.1.0 新增）
        /// </summary>
        [HttpGet("async")]
        public async Task<IActionResult> GetAsync(CancellationToken cancellationToken)
        {
            await _mailAsync.SendMailAsync(BuildReceivers(), BuildCC(), BuildAttachments(), "測試寄信標題（非同步）", "<h1>測試寄信功能</h1>", true, cancellationToken);
            return Ok();
        }

        private static List<MailInfo> BuildReceivers()
            => new List<MailInfo> { new MailInfo("你的信箱") };

        private static List<MailInfo> BuildCC()
            => new List<MailInfo> { new MailInfo("你的信箱") };

        // 附件串流在寄送成功後會由套件自行釋放，因此每次寄送都重新開一份
        private static List<AttachmentsInfo> BuildAttachments()
        {
            var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json");
            return new List<AttachmentsInfo>
            {
                new AttachmentsInfo
                {
                    FileName = "測試檔案.json",
                    FileType = MediaTypeNames.Application.Json,
                    FileStream = new FileStream(path, FileMode.Open, FileAccess.Read),
                },
            };
        }
    }
}
