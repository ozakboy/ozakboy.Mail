---
title: 升級指南
description: Ozakboy.Mail 從 1.2.x 升到 1.3.0(MailKit 5 安全性更新),以及從 1.0.x 升到 1.1.0。Ozakboy.Mail 的 API 無破壞性變更。
---

# 升級指南 — 1.2.x → 1.3.0

**一句話版本:把版號改掉就好,你呼叫 Ozakboy.Mail 的程式碼不用動。** 1.3.0 是安全性更新:MailKit 相依由 4.17.0 升到 5.1.0,藉此移除有弱點的 `System.Security.Cryptography.Pkcs`,通報細節見[更新紀錄](./changelog.md)。

```bash
dotnet add package Ozakboy.Mail --version 1.3.0
```

升級後檢查兩種情況:

1. **你的專案自己也直接參考 MailKit 4.x**:請一併升到 5.1.0 以上,否則還原時會出現 NU1605(套件降級)錯誤。你自己的程式碼若有直接呼叫 MailKit,請看 [MailKit 移植指南](https://github.com/jstedfast/MailKit/blob/master/PortingGuide.md)。
2. **你的專案靠 Ozakboy.Mail 間接帶進的 MimeKit 使用 S/MIME、OpenPGP、DKIM 或 BouncyCastle**:MailKit 5 改依賴 `MimeKit.Core`,不含這些功能,請自行加入 `MimeKit.Cryptography`(或 `MimeKit`)。

兩種情況都不符合的話,不需要任何其他調整。

---

# 升級指南 — 1.0.x → 1.1.0

**一句話版本:把版號改掉就好,其他都不用動。**

`IMail`、`Mail`、`MailInfo`、`AttachmentsInfo`、`VMailSettings`、`VSmtpMailConfig` 的簽章、命名空間、預設值全部維持原樣。既有的 `appsettings.json` 照用,例外訊息也逐字相同。

---

## 1. 更新套件版號

```diff
- <PackageReference Include="Ozakboy.Mail" Version="1.0.2" />
+ <PackageReference Include="Ozakboy.Mail" Version="1.1.0" />
```

或:

```bash
dotnet add package Ozakboy.Mail --version 1.1.0
```

程式碼不動就能編譯、能跑。以下全部是選配。

---

## 2. 值得知道的行為差異

### 2.1 465 埠可以用了

這是你唯一可能真的察覺到的行為變化,而且它是修好、不是弄壞。

1.0.x 用 `System.Net.Mail.SmtpClient` 搭 `EnableSsl = true`,而這個組合實際上只代表 STARTTLS。465 埠的伺服器期待在任何 SMTP 對話**之前**就完成 TLS 交握,所以那些連線一律失敗。

1.1.0 改由 MailKit 以 `SecureSocketOptions.Auto` 連線:

| 埠 | 1.0.x | 1.1.0 |
|---|---|---|
| 587(STARTTLS) | ✅ | ✅ |
| 465(隱含 SSL) | ❌ 必失敗 | ✅ |
| 25(明文 / STARTTLS) | ⚠️ 強制 STARTTLS | ✅ 伺服器有提供才升級 |

如果你當初是為了繞過這件事,才在偏好 465 的信箱商上硬改成 587,現在可以改回去了。

### 2.2 憑證驗證

MailKit 會拿伺服器憑證去對系統信任存放區驗證。`System.Net.Mail.SmtpClient` 本來也會,所以這不是新規則——但如果你之前是靠全域的 `ServicePointManager.ServerCertificateValidationCallback` 讓內部轉發主機的自簽憑證過關,現在會失敗,因為那個全域掛勾對 MailKit 無效。請改裝一張受信任的憑證,或改用不做 TLS 協商的埠。

### 2.3 設定完全缺漏

組態綁不到任何東西時,1.0.x 擲的是 `NullReferenceException`。1.1.0 擲 `InvalidOperationException("SMTP 設定未正確配置")`,與「缺少區段」的情況一致。如果你真的有在攔 `NullReferenceException`(多半沒有),改攔 `InvalidOperationException`。

### 2.4 `UserName` 留空

1.0.x 一律送出帳密。1.1.0 在 `UserName` 為空時完全跳過認證,讓免認證的內部轉發主機可以使用。有填 `UserName` 的設定不受影響。

### 2.5 附件類型

`FileType` 空白或格式錯誤時,現在退回 `application/octet-stream`,不會整封寄不出去。

---

## 3. 選配:改用非同步 API

同步路徑沒有被標為過時,也不會拿掉。但如果你是在 ASP.NET Core 的請求處理或背景服務裡寄信,非同步路徑可以在等網路時把執行緒還回去:

```diff
- builder.Services.AddScoped<IMail, Mail>();
+ builder.Services.AddScoped<IMailAsync, Mail>();
```

```diff
- _mail.SendMail(receivers, cc, attachments, subject, body);
+ await _mail.SendMailAsync(receivers, cc, attachments, subject, body, true, cancellationToken);
```

如果部分呼叫端維持同步,兩個介面都註冊即可:

```csharp
builder.Services.AddScoped<IMail, Mail>();
builder.Services.AddScoped<IMailAsync, Mail>();
```

> 同步路徑呼叫的是 MailKit 的同步 API,裡面沒有 `.Result` 或 `.Wait()`。所以 `SendMail` 在 UI 執行緒或舊的同步情境呼叫是安全的——會阻塞,但不會死鎖。

---

## 4. 選配:不再需要 `IConfiguration`

SMTP 設定來自環境變數的話,不必再為了滿足建構子而硬造一個 `IConfiguration`:

```diff
- var configuration = new ConfigurationBuilder()
-     .AddInMemoryCollection(new Dictionary<string, string>
-     {
-         ["SmtpMailConfig:Host"] = Environment.GetEnvironmentVariable("SMTP_HOST"),
-         // …
-     })
-     .Build();
- IMail mail = new Mail(configuration);
+ IMailAsync mail = new Mail(new VSmtpMailConfig
+ {
+     Host = Environment.GetEnvironmentVariable("SMTP_HOST"),
+     Port = int.Parse(Environment.GetEnvironmentVariable("SMTP_PORT")),
+     UserName = Environment.GetEnvironmentVariable("SMTP_USER"),
+     Password = Environment.GetEnvironmentVariable("SMTP_PASSWORD"),
+     Name = "寄件者顯示名稱",
+ });
```

> **DI 有一個要注意的地方。** `Mail` 現在有兩個單參數建構子。如果你把 `VSmtpMailConfig` 註冊成服務,**同時**又用型別註冊 `Mail`(`AddScoped<IMail, Mail>()`),容器兩個建構子都解析得出來,就會拒絕做選擇。請改用工廠註冊——見[設定說明 §2](./configuration.md#2-從環境變數注入設定)。

---

## 5. 目標框架

1.0.x 只有 `net6.0`。1.1.0 目標為 `netstandard2.0`、`netstandard2.1`、`net8.0`、`net9.0`、`net10.0`。沒有拿掉任何東西——.NET 6 與 .NET 7 的專案會解析到 `netstandard2.1` 資產,照樣可用,雖然這兩個執行階段本身都已終止支援。

---

## 6. 新增相依套件

`MailKit` 4.17.0 成為套件相依項(它會一併帶進 `MimeKit`)。`Microsoft.Extensions.Configuration.Abstractions` 與 `.Binder` 由 6.0.0 升到 8.0.x。如果你的專案把這兩個套件釘在 6.x,NuGet 會向上統一——還原後請留意有沒有版本衝突警告。

---

## 延伸閱讀

- [更新紀錄](./changelog.md)
- [API 文件](./api.md)
