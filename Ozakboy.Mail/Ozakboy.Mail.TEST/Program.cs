using Microsoft.Extensions.Configuration;
using Ozakboy.Mail;
using Ozakboy.Mail.ViewModels;
using System.Net.Mime;

// 手動測試程式：需先把 appsettings.json 的 SmtpMailConfig 換成真實設定，
// 並把下方 ReceiverAddress 換成自己的收件信箱，才會真的寄出。
const string ReceiverAddress = "receiver@example.com";
const string HostPlaceholder = "你的SMTP HOST";

var configuration = new ConfigurationBuilder()
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json")
    .Build();

var smtpConfig = configuration.Get<VMailSettings>()?.SmtpMailConfig;

if (smtpConfig is null || string.IsNullOrWhiteSpace(smtpConfig.Host) || smtpConfig.Host == HostPlaceholder)
{
    Console.WriteLine("appsettings.json 的 SmtpMailConfig 尚未填寫真實設定，已跳過寄信。");
    Console.WriteLine("填好 Host / Port / UserName / Password / Name 之後再執行一次即可實際寄出。");
    return;
}

var receivers = new List<MailInfo> { new MailInfo(ReceiverAddress, "收件者") };
var ccReceivers = new List<MailInfo> { new MailInfo(ReceiverAddress) };

// 1. 同步寄送：沿用 IConfiguration 建構子
IMail mail = new Mail(configuration);
mail.SendMail(receivers, ccReceivers, BuildAttachments(), "測試寄信標題（同步）", "測試寄信功能", false);
Console.WriteLine("同步寄送完成。");

// 2. 非同步寄送：示範 1.1.0 新增的 VSmtpMailConfig 建構子與 SendMailAsync
IMailAsync mailAsync = new Mail(smtpConfig);
await mailAsync.SendMailAsync(receivers, ccReceivers, BuildAttachments(), "測試寄信標題（非同步）", "<h1>測試寄信功能</h1>");
Console.WriteLine("非同步寄送完成。");

// 附件串流在寄送成功後會由套件自行釋放，因此每次寄送都重新開一份
static List<AttachmentsInfo> BuildAttachments()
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
