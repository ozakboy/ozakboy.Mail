---
title: 設定說明
description: SmtpMailConfig 每個欄位、如何從環境變數注入設定,以及常見信箱商的設定值。
---

# 設定說明

所有設定都集中在一個物件 `VSmtpMailConfig`,它有兩條路進到 `Mail`:

| 建構子 | 設定來源 |
|---|---|
| `Mail(IConfiguration)` | 組態**最外層**的 `SmtpMailConfig` 區段 |
| `Mail(VSmtpMailConfig)` | 你自己組出來的物件——環境變數、祕密儲存、Options 模式 |

---

## 1. `SmtpMailConfig` 欄位

| 欄位 | 型別 | 預設值 | 說明 |
|---|---|---|---|
| `Host` | `string` | `""` | SMTP 主機名稱,例如 `smtp.gmail.com`。 |
| `Port` | `int` | `0` | SMTP 埠。`587`(STARTTLS)、`465`(隱含 SSL)、`25`(明文 / 內部轉發)都支援,連線模式會自動判斷。 |
| `UserName` | `string` | `""` | 帳號。`SenderAddress` 留空時**同時作為寄件者位址**。留空時完全跳過 SMTP 認證。 |
| `SenderAddress` | `string` | `""` | 寄件者位址(1.2.0 起)。留空沿用 `UserName`;非空時以此為寄件者,`UserName` 僅用於認證。 |
| `Password` | `string` | `""` | 密碼;信箱商要求時請填應用程式密碼。 |
| `Name` | `string` | `""` | 寄件者顯示名稱,收件人看到的就是這個。 |

區段必須放在組態最外層:

```json
{
  "SmtpMailConfig": {
    "Host": "smtp.example.com",
    "Port": 587,
    "UserName": "no-reply@example.com",
    "Password": "…",
    "Name": "Example 系統通知"
  }
}
```

區段缺漏——或組態根本綁不到任何東西——時,第一次呼叫 `SendMail` / `SendMailAsync` 會擲出 `InvalidOperationException("SMTP 設定未正確配置")`。這個檢查刻意延到寄送時才做,所以建立 `Mail` 實例本身永遠不會因為缺設定而擲例外。

---

## 2. 從環境變數注入設定

密碼絕不進版控。設定來自環境時,自己組 `VSmtpMailConfig`,用 1.1.0 新增的建構子:

```csharp
using Ozakboy.Mail;
using Ozakboy.Mail.ViewModels;

var smtp = new VSmtpMailConfig
{
    Host = Environment.GetEnvironmentVariable("SMTP_HOST"),
    Port = int.Parse(Environment.GetEnvironmentVariable("SMTP_PORT") ?? "587"),
    UserName = Environment.GetEnvironmentVariable("SMTP_USER"),
    Password = Environment.GetEnvironmentVariable("SMTP_PASSWORD"),
    SenderAddress = Environment.GetEnvironmentVariable("SMTP_SENDER_ADDRESS"), // 1.2.0 起選填;留空退回 UserName
    Name = Environment.GetEnvironmentVariable("SMTP_SENDER_NAME"),
};

IMailAsync mail = new Mail(smtp);
```

在 ASP.NET Core 走 Options 模式:

```csharp
builder.Services.Configure<VSmtpMailConfig>(builder.Configuration.GetSection("SmtpMailConfig"));

builder.Services.AddScoped<IMailAsync>(sp =>
    new Mail(sp.GetRequiredService<IOptions<VSmtpMailConfig>>().Value));
```

> ASP.NET Core 預設就會讀環境變數,所以設一個 `SmtpMailConfig__Password` 環境變數就能覆寫 JSON 裡的值,程式完全不用改。想繼續用 `Mail(IConfiguration)` 的話走這條最省事。

> **不要把 `VSmtpMailConfig` 註冊成一般服務**(`AddSingleton<VSmtpMailConfig>(...)`)之後又用型別註冊 `Mail`(`AddScoped<IMail, Mail>()`)。當 `IConfiguration` 與 `VSmtpMailConfig` 都能解析時,容器無法在兩個建構子之間做選擇。請改用上面的工廠寫法。

---

## 3. 常見信箱商設定

### Gmail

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

- 必須開啟兩步驟驗證,而且密碼要用[應用程式密碼](https://myaccount.google.com/apppasswords),一般帳號密碼會被拒絕。
- `465` 埠(隱含 SSL)也可以用。1.0.x 不行——這正是 1.1.0 最主要的修正。

### Outlook.com / Microsoft 365

```json
{
  "SmtpMailConfig": {
    "Host": "smtp-mail.outlook.com",
    "Port": 587,
    "UserName": "your-email@outlook.com",
    "Password": "your-app-password",
    "Name": "寄件者顯示名稱"
  }
}
```

企業租戶通常用 `smtp.office365.com`。微軟持續把租戶的 SMTP AUTH 切到 OAuth 2.0;本套件用的是帳號密碼認證,因此關閉基本驗證的租戶不會接受。請向管理員確認 SMTP AUTH 是否啟用,或改走轉發主機。

### Yahoo 信箱

```json
{
  "SmtpMailConfig": {
    "Host": "smtp.mail.yahoo.com",
    "Port": 465,
    "UserName": "your-email@yahoo.com",
    "Password": "your-app-password",
    "Name": "寄件者顯示名稱"
  }
}
```

### 寄件者位址與認證帳號分離(AWS SES 型服務)

有些服務發下來的 SMTP 憑證根本不是信箱位址——AWS SES 就是典型:帳號長得像 `AKIA…` 的存取金鑰 ID,而寄件者必須是你在 SES 驗證過的網域位址。1.1.0 沒辦法表達這種組合(`UserName` 一個欄位同時被當成認證帳號與寄件者位址),1.2.0 起填 `SenderAddress` 就解決了。

```json
{
  "SmtpMailConfig": {
    "Host": "email-smtp.us-east-1.amazonaws.com",
    "Port": 587,
    "UserName": "AKIAXXXXXXXXXXXXXXXX",
    "Password": "your-smtp-secret-key",
    "SenderAddress": "no-reply@example.com",
    "Name": "系統通知"
  }
}
```

### 免認證的內部轉發主機

```json
{
  "SmtpMailConfig": {
    "Host": "mail-relay.internal",
    "Port": 25,
    "UserName": "",
    "Password": "",
    "SenderAddress": "no-reply@example.com",
    "Name": "系統通知"
  }
}
```

`UserName` 留空會跳過認證步驟。1.1.0 的問題是 `UserName` 同時是寄件者位址,留空等於這封信沒有 `From`,多數伺服器會直接退件;1.2.0 起 `UserName` 留空(跳過認證)搭配 `SenderAddress` 填上寄件位址,就能寄出帶合法 `From` 的信。

---

## 4. 連線加密

這件事刻意沒有做成設定。MailKit 以 `SecureSocketOptions.Auto` 連線,行為是:

| 埠 | 實際行為 |
|---|---|
| `465` | 隱含 SSL——在任何 SMTP 指令之前先完成 TLS 交握 |
| `587` | STARTTLS——先明文連線,立刻升級為 TLS |
| `25` | 明文;伺服器有宣告 STARTTLS 時升級 |

憑證會對系統信任存放區驗證。因此內部轉發主機用自簽憑證會失敗,擲出被 `InvalidOperationException` 包住的 `SslHandshakeException`——請改用該機器信任的憑證,或改用不需 TLS 的埠。

---

## 延伸閱讀

- [快速上手](./getting-started.md)
- [API 文件](./api.md)
