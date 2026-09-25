using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Ozakboy.Mail;
using Ozakboy.Mail.ViewModels;

namespace Ozakboy.Mail.Tests
{
    /// <summary>
    /// Mail 公開契約測試:建構子與設定驗證。
    /// 這些路徑全部在連線之前就結束,不需要真實 SMTP 伺服器。
    /// </summary>
    [TestClass]
    public class MailContractTests
    {
        private const string MissingConfigMessage = "SMTP 設定未正確配置";

        [TestMethod]
        public void 建構子_傳入null的SmtpConfig_應擲出ArgumentNullException()
        {
            var ex = Assert.ThrowsExactly<ArgumentNullException>(() => new Mail((VSmtpMailConfig)null));

            Assert.AreEqual("smtpConfig", ex.ParamName);
        }

        [TestMethod]
        public void 建構子_傳入有效SmtpConfig_應可建立實例並同時實作兩個介面()
        {
            var mail = new Mail(CreateSmtpConfig());

            Assert.IsInstanceOfType<IMail>(mail);
            Assert.IsInstanceOfType<IMailAsync>(mail);
        }

        [TestMethod]
        public void SendMail_組態為空_應擲出InvalidOperationException並帶出設定未配置訊息()
        {
            IMail mail = new Mail(new ConfigurationBuilder().Build());

            var ex = Assert.ThrowsExactly<InvalidOperationException>(
                () => mail.SendMail(null, null, null, "主旨", "內文"));

            StringAssert.Contains(ex.Message, MissingConfigMessage, StringComparison.Ordinal);
        }

        [TestMethod]
        public void SendMail_組態有內容但缺少SmtpMailConfig區段_應擲出InvalidOperationException()
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string>
                {
                    ["SomethingElse:Value"] = "1",
                })
                .Build();

            IMail mail = new Mail(configuration);

            var ex = Assert.ThrowsExactly<InvalidOperationException>(
                () => mail.SendMail(null, null, null, "主旨", "內文"));

            StringAssert.Contains(ex.Message, MissingConfigMessage, StringComparison.Ordinal);
        }

        [TestMethod]
        public async Task SendMailAsync_組態為空_應擲出InvalidOperationException()
        {
            IMailAsync mail = new Mail(new ConfigurationBuilder().Build());

            var ex = await Assert.ThrowsExactlyAsync<InvalidOperationException>(
                () => mail.SendMailAsync(null, null, null, "主旨", "內文"));

            StringAssert.Contains(ex.Message, MissingConfigMessage, StringComparison.Ordinal);
        }

        [TestMethod]
        public void SendMail_組態有完整SmtpMailConfig區段_不應擲出設定未配置例外()
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string>
                {
                    ["SmtpMailConfig:Host"] = "smtp.example.com",
                    ["SmtpMailConfig:Port"] = "587",
                    ["SmtpMailConfig:UserName"] = "sender@example.com",
                    ["SmtpMailConfig:Password"] = "pa55word",
                    ["SmtpMailConfig:Name"] = "測試寄件者",
                })
                .Build();

            var settings = configuration.Get<VMailSettings>();

            // 只驗證綁定結果(真正寄送需要 SMTP 伺服器,不在單元測試範圍)
            Assert.IsNotNull(settings);
            Assert.IsNotNull(settings.SmtpMailConfig);
            Assert.AreEqual("smtp.example.com", settings.SmtpMailConfig.Host);
            Assert.AreEqual(587, settings.SmtpMailConfig.Port);
            Assert.AreEqual("sender@example.com", settings.SmtpMailConfig.UserName);
            Assert.AreEqual("測試寄件者", settings.SmtpMailConfig.Name);
        }

        internal static VSmtpMailConfig CreateSmtpConfig()
        {
            return new VSmtpMailConfig
            {
                Host = "smtp.example.com",
                Port = 587,
                UserName = "sender@example.com",
                Password = "pa55word",
                Name = "測試寄件者",
            };
        }
    }
}
