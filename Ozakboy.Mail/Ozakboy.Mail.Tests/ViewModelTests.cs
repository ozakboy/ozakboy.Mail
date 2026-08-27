using Ozakboy.Mail;
using Ozakboy.Mail.ViewModels;
using Xunit;

namespace Ozakboy.Mail.Tests
{
    /// <summary>
    /// 資料物件的預設值與建構子行為(屬公開契約,改動即為破壞性變更)。
    /// </summary>
    public class ViewModelTests
    {
        [Fact]
        public void MailInfo_無參數建構子_位址與名稱皆為空字串()
        {
            var info = new MailInfo();

            Assert.Equal(string.Empty, info.Address);
            Assert.Equal(string.Empty, info.Name);
        }

        [Fact]
        public void MailInfo_單一參數建構子_只設定位址名稱留空()
        {
            var info = new MailInfo("someone@example.com");

            Assert.Equal("someone@example.com", info.Address);
            Assert.Equal(string.Empty, info.Name);
        }

        [Fact]
        public void MailInfo_雙參數建構子_位址與名稱皆設定()
        {
            var info = new MailInfo("someone@example.com", "某人");

            Assert.Equal("someone@example.com", info.Address);
            Assert.Equal("某人", info.Name);
        }

        [Fact]
        public void AttachmentsInfo_預設值_串流為null檔名與類型為空字串()
        {
            var info = new AttachmentsInfo();

            Assert.Null(info.FileStream);
            Assert.Equal(string.Empty, info.FileName);
            Assert.Equal(string.Empty, info.FileType);
        }

        [Fact]
        public void VMailSettings_預設值_SmtpMailConfig為null()
        {
            var settings = new VMailSettings();

            Assert.Null(settings.SmtpMailConfig);
        }

        [Fact]
        public void VSmtpMailConfig_預設值_字串欄位為空字串Port為零()
        {
            var config = new VSmtpMailConfig();

            Assert.Equal(string.Empty, config.Host);
            Assert.Equal(string.Empty, config.UserName);
            Assert.Equal(string.Empty, config.Password);
            Assert.Equal(string.Empty, config.Name);
            Assert.Equal(0, config.Port);
        }
    }
}
