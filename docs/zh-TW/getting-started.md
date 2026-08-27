---
title: 快速上手
description: 安裝 Ozakboy.Mail 1.1.0,加一個設定區段,寄出第一封信(同步與非同步)。
---

# 快速上手

## 安裝

```bash
dotnet add package Ozakboy.Mail --version 1.2.0
```

支援的目標框架:`netstandard2.0`、`netstandard2.1`、`net8.0`、`net9.0`、`net10.0`。

## 1. 設定 SMTP

在 `appsettings.json` 加上 `SmtpMailConfig` 區段。它必須放在組態的**最外層**——`Mail(IConfiguration)` 是從根節點往下找這個區段的。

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

`UserName` 同時作為寄件者位址;1.2.0 起可用選填的 `SenderAddress` 另行指定寄件者位址,`Name` 則是收件人看到的顯示名稱。完整欄位說明見[設定說明](./configuration.md)。

> **Gmail**:請用[應用程式密碼](https://myaccount.google.com/apppasswords),不是帳號密碼。1.1.0 起 587(STARTTLS)與 465(隱含 SSL)都可以用。

## 2. 註冊服務

### ASP.NET Core

```csharp
using Ozakboy.Mail;

builder.Services.AddScoped<IMail, Mail>();        // 同步
builder.Services.AddScoped<IMailAsync, Mail>();   // 非同步
```

要註冊哪一個、或兩個都註冊都可以。因為容器裡本來就有 `IConfiguration`,`Mail(IConfiguration)` 會被自動選用。

### Console 或其他類型專案

```csharp
using Microsoft.Extensions.Configuration;
using Ozakboy.Mail;

var configuration = new ConfigurationBuilder()
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json")
    .Build();

IMail mail = new Mail(configuration);
```

宿主專案需要額外安裝:

```bash
dotnet add package Microsoft.Extensions.Configuration
dotnet add package Microsoft.Extensions.Configuration.Json
```

### 不透過 `IConfiguration`

設定來自環境變數、祕密儲存或 Options 模式時,直接把 `VSmtpMailConfig` 交出去:

```csharp
using Ozakboy.Mail;
using Ozakboy.Mail.ViewModels;

IMailAsync mail = new Mail(new VSmtpMailConfig
{
    Host = Environment.GetEnvironmentVariable("SMTP_HOST"),
    Port = int.Parse(Environment.GetEnvironmentVariable("SMTP_PORT")),
    UserName = Environment.GetEnvironmentVariable("SMTP_USER"),
    Password = Environment.GetEnvironmentVariable("SMTP_PASSWORD"),
    Name = "寄件者顯示名稱",
});
```

## 3. 寄出第一封信

### 同步

```csharp
using Ozakboy.Mail;

var receivers = new List<MailInfo>
{
    new MailInfo("someone@example.com", "某某人"),
};

mail.SendMail(
    receivers,
    null,                       // 副本 — null 表示沒有
    null,                       // 附件 — null 表示沒有
    "來自 Ozakboy.Mail 的問候",
    "這是一封純文字信件。",
    false);                     // IsBodyHtml
```

### 非同步

```csharp
await mail.SendMailAsync(
    receivers,
    null,
    null,
    "來自 Ozakboy.Mail 的問候",
    "<h1>這是一封 HTML 信件</h1><p>內文寫在這裡。</p>",
    true,                       // IsBodyHtml
    cancellationToken);
```

## 4. 收件人、副本與附件

```csharp
using System.Net.Mime;
using Ozakboy.Mail;

var receivers = new List<MailInfo>
{
    new MailInfo("first@example.com", "收件者一"),
    new MailInfo("second@example.com"),          // 顯示名稱可以不給
};

var cc = new List<MailInfo>
{
    new MailInfo("manager@example.com", "主管"),
};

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

關於附件,有三件事要記住:

1. **串流會由套件釋放**——寄送成功後自動 Dispose。不要用 `using` 包起來,也不要拿同一個串流寄第二次,請重新開一份。
2. `FileStream` 為 `null` 的項目會被**靜默略過**。
3. `FileType` 空白或無法解析時,退回 `application/octet-stream`。

## 5. 處理失敗

```csharp
try
{
    await mail.SendMailAsync(receivers, null, null, subject, body);
}
catch (InvalidOperationException ex)
{
    // ex.Message       — 四點診斷清單,含你設定的 Host 與 Port
    // ex.InnerException — 原始的 MailKit / socket 例外
    logger.LogError(ex, "郵件寄送失敗");
}
```

`InvalidOperationException` 同時涵蓋「SMTP 設定未正確配置」與「寄送失敗」兩種情形。完整清單見 [API 文件](./api.md#例外)。

## 下一步

- [設定說明](./configuration.md)——每個欄位、環境變數、常見信箱商
- [API 文件](./api.md)——每個公開成員與例外
- [升級指南](./migration.md)——從 1.0.x 升上來
