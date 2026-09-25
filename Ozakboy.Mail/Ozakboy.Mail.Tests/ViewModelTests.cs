using Ozakboy.Mail;
using Ozakboy.Mail.ViewModels;

namespace Ozakboy.Mail.Tests
{
    /// <summary>
    /// 資料物件的預設值與建構子行為(屬公開契約,改動即為破壞性變更)。
    /// </summary>
    [TestClass]
    public class ViewModelTests
    {
        [TestMethod]
        public void MailInfo_無參數建構子_位址與名稱皆為空字串()
        {
            var info = new MailInfo();

            Assert.AreEqual(string.Empty, info.Address);
            Assert.AreEqual(string.Empty, info.Name);
        }

        [TestMethod]
        public void MailInfo_單一參數建構子_只設定位址名稱留空()
        {
            var info = new MailInfo("someone@example.com");

            Assert.AreEqual("someone@example.com", info.Address);
            Assert.AreEqual(string.Empty, info.Name);
        }

        [TestMethod]
        public void MailInfo_雙參數建構子_位址與名稱皆設定()
        {
            var info = new MailInfo("someone@example.com", "某人");

            Assert.AreEqual("someone@example.com", info.Address);
            Assert.AreEqual("某人", info.Name);
        }

        [TestMethod]
        public void AttachmentsInfo_預設值_串流為null檔名與類型為空字串()
        {
            var info = new AttachmentsInfo();

            Assert.IsNull(info.FileStream);
            Assert.AreEqual(string.Empty, info.FileName);
            Assert.AreEqual(string.Empty, info.FileType);
        }

        [TestMethod]
        public void VMailSettings_預設值_SmtpMailConfig為null()
        {
            var settings = new VMailSettings();

            Assert.IsNull(settings.SmtpMailConfig);
        }

        [TestMethod]
        public void VSmtpMailConfig_預設值_字串欄位為空字串Port為零()
        {
            var config = new VSmtpMailConfig();

            Assert.AreEqual(string.Empty, config.Host);
            Assert.AreEqual(string.Empty, config.UserName);
            Assert.AreEqual(string.Empty, config.Password);
            Assert.AreEqual(string.Empty, config.Name);
            Assert.AreEqual(0, config.Port);
        }
    }
}
