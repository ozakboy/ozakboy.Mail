using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using MimeKit;
using Ozakboy.Mail;
using Ozakboy.Mail.Core;
using Ozakboy.Mail.ViewModels;
using Xunit;

namespace Ozakboy.Mail.Tests
{
    /// <summary>
    /// 訊息組裝核心測試。只驗證本套件負責的組裝結果,不驗證 MailKit 自身行為,
    /// 因此完全不需要連線到 SMTP 伺服器。
    /// </summary>
    public class MailTransportTests
    {
        private static VSmtpMailConfig Smtp => MailContractTests.CreateSmtpConfig();

        private static MimeMessage Build(
            List<MailInfo> receivers = null,
            List<MailInfo> cc = null,
            List<AttachmentsInfo> attachments = null,
            string subject = "主旨",
            string body = "內文",
            bool isBodyHtml = true)
        {
            return MailTransport.BuildMessage(Smtp, receivers, cc, attachments, subject, body, isBodyHtml);
        }

        private static AttachmentsInfo CreateAttachment(string fileName, string fileType, string content = "{}")
        {
            return new AttachmentsInfo
            {
                FileName = fileName,
                FileType = fileType,
                FileStream = new MemoryStream(Encoding.UTF8.GetBytes(content)),
            };
        }

        [Fact]
        public void BuildMessage_寄件者取自SmtpUserName與Name()
        {
            var message = Build();

            var from = Assert.IsType<MailboxAddress>(Assert.Single(message.From));
            Assert.Equal("sender@example.com", from.Address);
            Assert.Equal("測試寄件者", from.Name);
            Assert.Equal("主旨", message.Subject);
        }

        [Fact]
        public void BuildMessage_SenderAddress非空_寄件者取自SenderAddress()
        {
            var config = MailContractTests.CreateSmtpConfig();
            config.SenderAddress = "no-reply@example.com";

            var message = MailTransport.BuildMessage(config, null, null, null, "主旨", "內文", true);

            var from = Assert.IsType<MailboxAddress>(Assert.Single(message.From));
            Assert.Equal("no-reply@example.com", from.Address);
            Assert.Equal("測試寄件者", from.Name);
        }

        [Fact]
        public void BuildMessage_SenderAddress留空_寄件者退回UserName()
        {
            var config = MailContractTests.CreateSmtpConfig();

            var message = MailTransport.BuildMessage(config, null, null, null, "主旨", "內文", true);

            var from = Assert.IsType<MailboxAddress>(Assert.Single(message.From));
            Assert.Equal("sender@example.com", from.Address);
        }

        [Fact]
        public void BuildMessage_UserName留空且SenderAddress非空_可組出合法寄件者()
        {
            var config = MailContractTests.CreateSmtpConfig();
            config.UserName = string.Empty;
            config.Password = string.Empty;
            config.SenderAddress = "no-reply@example.com";

            var message = MailTransport.BuildMessage(config, null, null, null, "主旨", "內文", true);

            var from = Assert.IsType<MailboxAddress>(Assert.Single(message.From));
            Assert.Equal("no-reply@example.com", from.Address);
        }

        [Fact]
        public void BuildMessage_收件人與副本_數量與位址皆正確()
        {
            var message = Build(
                receivers: new List<MailInfo>
                {
                    new MailInfo("a@example.com", "甲"),
                    new MailInfo("b@example.com"),
                },
                cc: new List<MailInfo>
                {
                    new MailInfo("cc@example.com", "副本"),
                });

            Assert.Equal(2, message.To.Count);
            Assert.Single(message.Cc);

            var to = message.To.OfType<MailboxAddress>().ToList();
            Assert.Equal("a@example.com", to[0].Address);
            Assert.Equal("甲", to[0].Name);
            Assert.Equal("b@example.com", to[1].Address);
            Assert.Equal(string.Empty, to[1].Name);

            var cc = Assert.IsType<MailboxAddress>(Assert.Single(message.Cc));
            Assert.Equal("cc@example.com", cc.Address);
        }

        [Fact]
        public void BuildMessage_收件人與副本傳入null_視同空清單()
        {
            var message = Build(receivers: null, cc: null);

            Assert.Empty(message.To);
            Assert.Empty(message.Cc);
        }

        [Fact]
        public void BuildMessage_IsBodyHtml為true_內文寫入HtmlBody()
        {
            var message = Build(body: "<h1>標題</h1>", isBodyHtml: true);

            Assert.Equal("<h1>標題</h1>", message.HtmlBody);
            Assert.Null(message.TextBody);
        }

        [Fact]
        public void BuildMessage_IsBodyHtml為false_內文寫入TextBody()
        {
            var message = Build(body: "純文字內文", isBodyHtml: false);

            Assert.Equal("純文字內文", message.TextBody);
            Assert.Null(message.HtmlBody);
        }

        [Fact]
        public void BuildMessage_附件檔名與類型正確()
        {
            var message = Build(attachments: new List<AttachmentsInfo>
            {
                CreateAttachment("測試檔案.json", "application/json"),
            });

            var part = Assert.IsAssignableFrom<MimePart>(Assert.Single(message.Attachments));
            Assert.Equal("測試檔案.json", part.FileName);
            Assert.Equal("application/json", part.ContentType.MimeType);
        }

        [Fact]
        public void BuildMessage_附件串流為null的項目應被略過()
        {
            var message = Build(attachments: new List<AttachmentsInfo>
            {
                new AttachmentsInfo { FileName = "沒有內容.txt", FileType = "text/plain", FileStream = null },
                CreateAttachment("有內容.json", "application/json"),
            });

            var part = Assert.IsAssignableFrom<MimePart>(Assert.Single(message.Attachments));
            Assert.Equal("有內容.json", part.FileName);
        }

        [Fact]
        public void BuildMessage_附件清單傳入null_不產生任何附件()
        {
            var message = Build(attachments: null);

            Assert.Empty(message.Attachments);
        }

        [Theory]
        [InlineData("")]
        [InlineData("這不是合法的MIME類型")]
        public void BuildMessage_附件類型空白或無法解析_退回OctetStream(string fileType)
        {
            var message = Build(attachments: new List<AttachmentsInfo>
            {
                CreateAttachment("檔案.bin", fileType),
            });

            var part = Assert.IsAssignableFrom<MimePart>(Assert.Single(message.Attachments));
            Assert.Equal("application/octet-stream", part.ContentType.MimeType);
        }

        [Fact]
        public void BuildMessage_多個附件_全部保留且順序不變()
        {
            var message = Build(attachments: new List<AttachmentsInfo>
            {
                CreateAttachment("第一個.txt", "text/plain", "one"),
                CreateAttachment("第二個.json", "application/json", "{\"n\":2}"),
            });

            var parts = message.Attachments.OfType<MimePart>().ToList();
            Assert.Equal(2, parts.Count);
            Assert.Equal("第一個.txt", parts[0].FileName);
            Assert.Equal("第二個.json", parts[1].FileName);
        }

        [Fact]
        public void DisposeAttachmentStreams_應釋放呼叫端傳入的串流()
        {
            var attachments = new List<AttachmentsInfo>
            {
                CreateAttachment("檔案.json", "application/json"),
                new AttachmentsInfo { FileName = "沒有內容.txt", FileStream = null },
            };
            var stream = attachments[0].FileStream;

            MailTransport.DisposeAttachmentStreams(attachments);

            Assert.False(stream.CanRead);
        }

        [Fact]
        public void DisposeAttachmentStreams_傳入null_不應擲出例外()
        {
            MailTransport.DisposeAttachmentStreams(null);
        }

        [Fact]
        public void CreateSendFailure_訊息含四點診斷與主機資訊並保留原始例外()
        {
            var inner = new SocketException(10060);

            var ex = MailTransport.CreateSendFailure(Smtp, inner);

            Assert.Same(inner, ex.InnerException);
            Assert.Contains("郵件發送失敗。請檢查：", ex.Message, StringComparison.Ordinal);
            Assert.Contains("1. 網路連線是否正常", ex.Message, StringComparison.Ordinal);
            Assert.Contains("2. SMTP 設定是否正確 (Host: smtp.example.com, Port: 587)", ex.Message, StringComparison.Ordinal);
            Assert.Contains("3. 防火牆是否允許 Port 587 的對外連線", ex.Message, StringComparison.Ordinal);
            Assert.Contains("4. 帳號密碼是否正確", ex.Message, StringComparison.Ordinal);
            Assert.Contains("詳細錯誤：" + inner.Message, ex.Message, StringComparison.Ordinal);
        }
    }
}
