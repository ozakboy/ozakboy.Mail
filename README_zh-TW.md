<img src="https://raw.githubusercontent.com/ozakboy/ozakboy.Mail/main/logo.png" width="112" align="right" alt="Ozakboy.Mail" />

# Ozakboy.Mail

**一個設定區段、一行呼叫,信就寄出去了。**

[English](README.md) | [繁體中文](README_zh-TW.md) · [更新紀錄](docs/zh-TW/changelog.md) · [API 文件](docs/zh-TW/api.md) · [NuGet](https://www.nuget.org/packages/Ozakboy.Mail/)

通知信、報表信、驗證信——由**系統**寄出、不是人手動寄的那種信。Ozakboy.Mail 的存在理由只有一個:寄這種信,只該花掉你 `appsettings.json` 裡的一個 `SmtpMailConfig` 區段,加上一行呼叫。不必管 SMTP 連線生命週期、不必組 MIME 結構、也不必猜這台主機到底要用哪種 TLS。

✉ &nbsp;·&nbsp;·&nbsp;·&nbsp; ✈

## 寄一封信

```csharp
using Ozakboy.Mail;

IMail mail = new Mail(configuration);

var receivers = new List<MailInfo> { new MailInfo("someone@example.com", "某某人") };

mail.SendMail(
    receivers,
    null,                                       // 副本
    null,                                       // 附件
    "每日報表已完成",
    "<p>報表已於 03:00 產生完畢。</p>");
```

同一件事,非同步版本,支援取消:

```csharp
IMailAsync mail = new Mail(configuration);

await mail.SendMailAsync(
    receivers,
    null,
    null,
    "每日報表已完成",
    "<p>報表已於 03:00 產生完畢。</p>",
    true,
    cancellationToken);
```

加上副本與附件:

```csharp
var cc = new List<MailInfo> { new MailInfo("manager@example.com", "主管") };

var attachments = new List<AttachmentsInfo>
{
    new AttachmentsInfo
    {
        FileName = "報表.pdf",
        FileType = MediaTypeNames.Application.Pdf,
        FileStream = File.OpenRead("report.pdf"),
    },
};

await mail.SendMailAsync(receivers, cc, attachments, "月報表", "<p>詳見附件。</p>");
```

附件串流在寄送成功後由本套件釋放,你不需要(也不應該)再自己關一次——細節見 [串流所有權契約](docs/zh-TW/api.md#附件串流所有權契約)。

## 這是什麼

一個刻意做窄的 SMTP 寄信套件:

- `SendMail` / `SendMailAsync`——多收件人、副本、附件、HTML 或純文字內文
- 設定可以來自 `appsettings.json`,也可以直接丟一個 `VSmtpMailConfig` 物件(設定放在環境變數時特別好用)
- 兩個介面,想注入哪種風格都行:`IMail`(同步)與 `IMailAsync`(非同步)

以及它**不是**什麼:沒有密件副本、沒有樣板引擎、沒有排隊與重試機制、沒有大量寄送、沒有 IMAP/POP。真的需要這些,請直接用 [MailKit](https://github.com/jstedfast/MailKit)——本套件就是蓋在它上面的。

## 為什麼不一樣

**底層是 MailKit,不是 `System.Net.Mail`。** .NET 內建的 `SmtpClient` 只會講 STARTTLS,所以 465 埠(隱含 SSL)根本連不上——「設定明明都對卻寄不出去」這種下午,多半就是耗在這裡。1.1.0 起底層換成 MailKit 並採用 `SecureSocketOptions.Auto`,465 / 587 / 25 都由它自己判斷該用哪種加密模式,你不必指定。

**錯誤訊息會告訴你該去看哪裡。** 寄送失敗不會丟一個生的 socket 錯誤給你,而是擲出 `InvalidOperationException`,內容是真正值得檢查的四件事——網路、主機與埠、防火牆、帳密——並且把你設定的 Host / Port 直接填在訊息裡;原始例外完整保留在 `InnerException`,log 撈得到。

**沒有需要先攤提的學習成本。** MailKit 很好,但相對地也很大:`SmtpClient`、`MimeMessage`、`BodyBuilder`、`MimePart`、`ContentType`、`SecureSocketOptions`。只是要寄一封通知信,不該逼你先認識這幾個型別。在這裡你要記的字彙只有 `MailInfo`、`AttachmentsInfo`,和一個方法。

**同步就是真的同步。** 同步路徑呼叫的是 MailKit 的同步 API,裡面沒有藏 `.Result` 或 `.Wait()` 等著鎖死你的 UI 執行緒或 ASP.NET 內容。

## 安裝與第一封信

```bash
dotnet add package Ozakboy.Mail
```

**1. 在 `appsettings.json` 加上 SMTP 區段:**

```json
{
  "SmtpMailConfig": {
    "Host": "smtp.gmail.com",
    "Port": 587,
    "UserName": "your-email@gmail.com",
    "Password": "your-app-password",
    "Name": "寄件者顯示名稱"
  }
}
```

> Gmail 要用[應用程式密碼](https://myaccount.google.com/apppasswords),不是帳號密碼。587(STARTTLS)與 465(隱含 SSL)都可以用。

> 寄件者位址要跟登入帳號不同(AWS SES、免驗證中繼)?加上選填的 `"SenderAddress"` 欄位即可——1.2.0 新增,詳見[設定說明](docs/zh-TW/configuration.md)。

**2. 註冊服務(ASP.NET Core):**

```csharp
builder.Services.AddScoped<IMail, Mail>();
builder.Services.AddScoped<IMailAsync, Mail>();
```

Console 專案手動建立也行:

```csharp
var configuration = new ConfigurationBuilder()
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json")
    .Build();

IMail mail = new Mail(configuration);
```

設定放在環境變數?那連 `IConfiguration` 都可以跳過:

```csharp
IMailAsync mail = new Mail(new VSmtpMailConfig
{
    Host = Environment.GetEnvironmentVariable("SMTP_HOST"),
    Port = int.Parse(Environment.GetEnvironmentVariable("SMTP_PORT")),
    UserName = Environment.GetEnvironmentVariable("SMTP_USER"),
    Password = Environment.GetEnvironmentVariable("SMTP_PASSWORD"),
    Name = "寄件者顯示名稱",
});
```

**3. 寄出。** 設定到此為止。

✈ &nbsp;·&nbsp;·&nbsp;·&nbsp; ✉

## 相容性

| 目標框架 | 支援 |
|---|---|
| .NET 10.0 | ✅ |
| .NET 9.0 | ✅ |
| .NET 8.0 | ✅ |
| .NET Standard 2.1 | ✅ |
| .NET Standard 2.0 | ✅ |

.NET Standard 2.0 涵蓋 .NET Framework 4.6.1+、.NET Core 2.0+ 以及 Mono / Xamarin / Unity。

相依套件:`MailKit`、`Microsoft.Extensions.Configuration.Abstractions`、`Microsoft.Extensions.Configuration.Binder`。

從 1.0.x 升上來?程式碼不用改——見[升級指南](docs/zh-TW/migration.md)。

## 文件

| | |
|---|---|
| [快速上手](docs/zh-TW/getting-started.md) | 安裝、設定、第一封信(同步與非同步) |
| [設定說明](docs/zh-TW/configuration.md) | `SmtpMailConfig` 每個欄位、環境變數注入、常見信箱商設定 |
| [API 文件](docs/zh-TW/api.md) | 每個公開成員、參數與例外 |
| [升級指南](docs/zh-TW/migration.md) | 1.0.x → 1.1.0 |
| [更新紀錄](docs/zh-TW/changelog.md) | 版本歷史 |

## 授權

MIT。

## 問題回報

- [回報問題](https://github.com/ozakboy/ozakboy.Mail/issues)
- [送出 Pull Request](https://github.com/ozakboy/ozakboy.Mail/pulls)
