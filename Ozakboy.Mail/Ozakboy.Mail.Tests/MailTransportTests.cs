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

namespace Ozakboy.Mail.Tests
{
    /// <summary>
    /// 訊息組裝核心測試。只驗證本套件負責的組裝結果,不驗證 MailKit 自身行為,
    /// 因此完全不需要連線到 SMTP 伺服器。
    /// </summary>
    [TestClass]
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

        /// <summary>
        /// 斷言集合恰有一個元素且為指定型別,並回傳該元素(對應 xUnit 的 Assert.IsType(Assert.Single(...)))。
        /// </summary>
        private static T AssertSingleOfType<T>(IEnumerable<object> items)
            where T : class
        {
            var single = Assert.ContainsSingle(items);
            Assert.IsInstanceOfType<T>(single);
            return (T)single;
        }

        [TestMethod]
        public void BuildMessage_寄件者取自SmtpUserName與Name()
        {
            var message = Build();

            var from = AssertSingleOfType<MailboxAddress>(message.From);
            Assert.AreEqual("sender@example.com", from.Address);
            Assert.AreEqual("測試寄件者", from.Name);
            Assert.AreEqual("主旨", message.Subject);
        }

        [TestMethod]
        public void BuildMessage_SenderAddress非空_寄件者取自SenderAddress()
        {
            var config = MailContractTests.CreateSmtpConfig();
            config.SenderAddress = "no-reply@example.com";

            var message = MailTransport.BuildMessage(config, null, null, null, "主旨", "內文", true);

            var from = AssertSingleOfType<MailboxAddress>(message.From);
            Assert.AreEqual("no-reply@example.com", from.Address);
            Assert.AreEqual("測試寄件者", from.Name);
        }

        [TestMethod]
        public void BuildMessage_SenderAddress留空_寄件者退回UserName()
        {
            var config = MailContractTests.CreateSmtpConfig();

            var message = MailTransport.BuildMessage(config, null, null, null, "主旨", "內文", true);

            var from = AssertSingleOfType<MailboxAddress>(message.From);
            Assert.AreEqual("sender@example.com", from.Address);
        }

        [TestMethod]
        public void BuildMessage_UserName留空且SenderAddress非空_可組出合法寄件者()
        {
            var config = MailContractTests.CreateSmtpConfig();
            config.UserName = string.Empty;
            config.Password = string.Empty;
            config.SenderAddress = "no-reply@example.com";

            var message = MailTransport.BuildMessage(config, null, null, null, "主旨", "內文", true);

            var from = AssertSingleOfType<MailboxAddress>(message.From);
            Assert.AreEqual("no-reply@example.com", from.Address);
        }

        [TestMethod]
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

            Assert.AreEqual(2, message.To.Count);
            Assert.ContainsSingle(message.Cc);

            var to = message.To.OfType<MailboxAddress>().ToList();
            Assert.AreEqual("a@example.com", to[0].Address);
            Assert.AreEqual("甲", to[0].Name);
            Assert.AreEqual("b@example.com", to[1].Address);
            Assert.AreEqual(string.Empty, to[1].Name);

            var cc = AssertSingleOfType<MailboxAddress>(message.Cc);
            Assert.AreEqual("cc@example.com", cc.Address);
        }

        [TestMethod]
        public void BuildMessage_收件人與副本傳入null_視同空清單()
        {
            var message = Build(receivers: null, cc: null);

            Assert.IsEmpty(message.To);
            Assert.IsEmpty(message.Cc);
        }

        [TestMethod]
        public void BuildMessage_IsBodyHtml為true_內文寫入HtmlBody()
        {
            var message = Build(body: "<h1>標題</h1>", isBodyHtml: true);

            Assert.AreEqual("<h1>標題</h1>", message.HtmlBody);
            Assert.IsNull(message.TextBody);
        }

        [TestMethod]
        public void BuildMessage_IsBodyHtml為false_內文寫入TextBody()
        {
            var message = Build(body: "純文字內文", isBodyHtml: false);

            Assert.AreEqual("純文字內文", message.TextBody);
            Assert.IsNull(message.HtmlBody);
        }

        [TestMethod]
        public void BuildMessage_附件檔名與類型正確()
        {
            var message = Build(attachments: new List<AttachmentsInfo>
            {
                CreateAttachment("測試檔案.json", "application/json"),
            });

            var part = AssertSingleOfType<MimePart>(message.Attachments);
            Assert.AreEqual("測試檔案.json", part.FileName);
            Assert.AreEqual("application/json", part.ContentType.MimeType);
        }

        [TestMethod]
        public void BuildMessage_附件串流為null的項目應被略過()
        {
            var message = Build(attachments: new List<AttachmentsInfo>
            {
                new AttachmentsInfo { FileName = "沒有內容.txt", FileType = "text/plain", FileStream = null },
                CreateAttachment("有內容.json", "application/json"),
            });

            var part = AssertSingleOfType<MimePart>(message.Attachments);
            Assert.AreEqual("有內容.json", part.FileName);
        }

        [TestMethod]
        public void BuildMessage_附件清單傳入null_不產生任何附件()
        {
            var message = Build(attachments: null);

            Assert.IsEmpty(message.Attachments);
        }

        [TestMethod]
        [DataRow("")]
        [DataRow("這不是合法的MIME類型")]
        public void BuildMessage_附件類型空白或無法解析_退回OctetStream(string fileType)
        {
            var message = Build(attachments: new List<AttachmentsInfo>
            {
                CreateAttachment("檔案.bin", fileType),
            });

            var part = AssertSingleOfType<MimePart>(message.Attachments);
            Assert.AreEqual("application/octet-stream", part.ContentType.MimeType);
        }

        [TestMethod]
        public void BuildMessage_多個附件_全部保留且順序不變()
        {
            var message = Build(attachments: new List<AttachmentsInfo>
            {
                CreateAttachment("第一個.txt", "text/plain", "one"),
                CreateAttachment("第二個.json", "application/json", "{\"n\":2}"),
            });

            var parts = message.Attachments.OfType<MimePart>().ToList();
            Assert.HasCount(2, parts);
            Assert.AreEqual("第一個.txt", parts[0].FileName);
            Assert.AreEqual("第二個.json", parts[1].FileName);
        }

        [TestMethod]
        public void DisposeAttachmentStreams_應釋放呼叫端傳入的串流()
        {
            var attachments = new List<AttachmentsInfo>
            {
                CreateAttachment("檔案.json", "application/json"),
                new AttachmentsInfo { FileName = "沒有內容.txt", FileStream = null },
            };
            var stream = attachments[0].FileStream;

            MailTransport.DisposeAttachmentStreams(attachments);

            Assert.IsFalse(stream.CanRead);
        }

        [TestMethod]
        public void DisposeAttachmentStreams_傳入null_不應擲出例外()
        {
            MailTransport.DisposeAttachmentStreams(null);
        }

        [TestMethod]
        public void CreateSendFailure_訊息含四點診斷與主機資訊並保留原始例外()
        {
            var inner = new SocketException(10060);

            var ex = MailTransport.CreateSendFailure(Smtp, inner);

            Assert.AreSame(inner, ex.InnerException);
            StringAssert.Contains(ex.Message, "郵件發送失敗。請檢查：", StringComparison.Ordinal);
            StringAssert.Contains(ex.Message, "1. 網路連線是否正常", StringComparison.Ordinal);
            StringAssert.Contains(ex.Message, "2. SMTP 設定是否正確 (Host: smtp.example.com, Port: 587)", StringComparison.Ordinal);
            StringAssert.Contains(ex.Message, "3. 防火牆是否允許 Port 587 的對外連線", StringComparison.Ordinal);
            StringAssert.Contains(ex.Message, "4. 帳號密碼是否正確", StringComparison.Ordinal);
            StringAssert.Contains(ex.Message, "詳細錯誤：" + inner.Message, StringComparison.Ordinal);
        }
    }
}
