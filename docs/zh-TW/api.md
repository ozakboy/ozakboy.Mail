---
title: API 文件
description: Ozakboy.Mail 1.2.0 完整公開 API——IMail、IMailAsync、Mail、MailInfo、AttachmentsInfo、VSmtpMailConfig。
---

# API 文件

> 以原始碼為準:[`Ozakboy.Mail/Ozakboy.Mail/`](https://github.com/ozakboy/ozakboy.Mail/tree/main/Ozakboy.Mail/Ozakboy.Mail)。產生的 XML 文件檔隨 NuGet 套件一起發佈。

## 命名空間

| 命名空間 | 內容 |
|---|---|
| `Ozakboy.Mail` | `IMail`、`IMailAsync`、`Mail`、`MailInfo`、`AttachmentsInfo` |
| `Ozakboy.Mail.ViewModels` | `VMailSettings`、`VSmtpMailConfig` |
| `Ozakboy.Mail.Core` | 內部傳輸實作。**不屬於公開 API**,請勿依賴。 |

> `MailInfo` 與 `AttachmentsInfo` 的原始檔雖然放在 `ViewModels/` 資料夾,命名空間卻是 `Ozakboy.Mail`。這是歷史遺留,而且**不會**去「修正」——把型別搬到別的命名空間是破壞性變更。

---

## 1. `IMail`

```csharp
namespace Ozakboy.Mail;

public interface IMail
{
    void SendMail(
        List<MailInfo> ReceiveInfos,
        List<MailInfo> CCInfos,
        List<AttachmentsInfo> AttachmentsInfos,
        string MailSubject,
        string MailBody,
        bool IsBodyHtml = true);
}
```

同步契約。自 1.0.x 起未曾改動,今後也不會改——新能力一律開新介面,不往這裡加成員,既有實作才不會突然編不過。

### `SendMail`

| 參數 | 型別 | 說明 |
|---|---|---|
| `ReceiveInfos` | `List<MailInfo>` | 收件人。傳 `null` 視同空清單。 |
| `CCInfos` | `List<MailInfo>` | 副本收件人。傳 `null` 視同空清單。 |
| `AttachmentsInfos` | `List<AttachmentsInfo>` | 附件。傳 `null` 表示沒有附件;`FileStream` 為 `null` 的項目會被略過。 |
| `MailSubject` | `string` | 主旨。傳 `null` 視同空主旨。 |
| `MailBody` | `string` | 內文。傳 `null` 視同空內文。 |
| `IsBodyHtml` | `bool` | `true`(預設)以 `text/html` 寄出,`false` 以 `text/plain` 寄出。 |

**回傳**:無。方法會一路阻塞到伺服器接受這封信為止。

**擲出**:見[例外](#例外)。

---

## 2. `IMailAsync`

```csharp
namespace Ozakboy.Mail;

public interface IMailAsync
{
    Task SendMailAsync(
        List<MailInfo> ReceiveInfos,
        List<MailInfo> CCInfos,
        List<AttachmentsInfo> AttachmentsInfos,
        string MailSubject,
        string MailBody,
        bool IsBodyHtml = true,
        CancellationToken cancellationToken = default);
}
```

1.1.0 新增。

### `SendMailAsync`

參數與 `SendMail` 完全相同,額外多一個:

| 參數 | 型別 | 說明 |
|---|---|---|
| `cancellationToken` | `CancellationToken` | 取消連線 / 認證 / 寄送這一連串動作。取消會以 `OperationCanceledException` 呈現,**不會**被包成 `InvalidOperationException`。 |

**回傳**:`Task`,在伺服器接受這封信之後完成。

**擲出**:見[例外](#例外)。

> 中途取消不會把伺服器已經收下的信收回來。取消的語意是「不等了」,不是「撤回」。

---

## 3. `Mail`

```csharp
namespace Ozakboy.Mail;

public class Mail : IMail, IMailAsync
```

唯一的實作。它在兩次呼叫之間不保留連線——每次寄送都自己開一條 SMTP 連線、寄完關掉,所以註冊成 scoped、transient 或 singleton 都安全。

### 3.1 `Mail(IConfiguration _configuration)`

```csharp
IMail mail = new Mail(configuration);
```

把組態**根節點**綁到 `VMailSettings`,取其中的 `SmtpMailConfig`。自 1.0.x 就存在;參數名 `_configuration` 保留原樣,使用具名引數的呼叫端不受影響。

組態綁不到東西時**不會**在這裡擲例外——失敗會在第一次寄送時以 `InvalidOperationException("SMTP 設定未正確配置")` 浮出來。

### 3.2 `Mail(VSmtpMailConfig smtpConfig)`

```csharp
IMailAsync mail = new Mail(new VSmtpMailConfig { Host = "…", Port = 587, … });
```

1.1.0 新增。直接吃設定物件,完全不經過 `IConfiguration`——設定來自環境變數或 Options 模式時最自然。

`smtpConfig` 為 `null` 時**擲出** `ArgumentNullException`。

### 3.3 `SendMail(...)` / `SendMailAsync(...)`

`IMail` 與 `IMailAsync` 的實作。兩者跑的是同一套流程:

1. 取出 SMTP 設定;缺漏就擲 `InvalidOperationException`。
2. 組裝訊息——寄件者、收件人、副本、內文、附件。寄件者位址取 `SenderAddress`,留空時退回 `UserName`。
3. 以 `SecureSocketOptions.Auto` 連線,`UserName` 非空時認證,寄出,中斷連線。
4. 成功後釋放附件串流。

第 1、2 步完全不碰網路,所以設定或位址填錯會立刻失敗,不必先等一次連線逾時。

---

## 4. `MailInfo`

```csharp
namespace Ozakboy.Mail;

public class MailInfo
{
    public MailInfo();
    public MailInfo(string _Address);
    public MailInfo(string _Address, string _Name);

    public string Address { get; set; }   // 預設 ""
    public string Name    { get; set; }   // 預設 ""
}
```

| 成員 | 說明 |
|---|---|
| `MailInfo()` | 兩個屬性都是 `""`。 |
| `MailInfo(string _Address)` | 只設定 `Address`,`Name` 維持 `""`。 |
| `MailInfo(string _Address, string _Name)` | 兩個都設定。 |
| `Address` | 電子郵件位址。必填——位址不合法會在組裝訊息階段擲例外。 |
| `Name` | 顯示名稱。可省略,留空就只寄出裸位址。 |

---

## 5. `AttachmentsInfo`

```csharp
namespace Ozakboy.Mail;

public class AttachmentsInfo
{
    public Stream? FileStream { get; set; }   // 預設 null
    public string  FileName   { get; set; }   // 預設 ""
    public string  FileType   { get; set; }   // 預設 ""
}
```

| 成員 | 說明 |
|---|---|
| `FileStream` | 附件內容。為 `null` 時整筆附件靜默略過。 |
| `FileName` | 收件人看到的檔名。可以留空,附件就沒有名稱。 |
| `FileType` | MIME 類型,例如 `application/pdf`。空白或無法解析時退回 `application/octet-stream`。 |

`System.Net.Mime.MediaTypeNames` 是取得正確值的方便來源:

```csharp
FileType = MediaTypeNames.Application.Pdf;
FileType = MediaTypeNames.Application.Json;
FileType = MediaTypeNames.Text.Plain;
```

---

## 附件串流所有權契約

**你交出去的串流,套件會在寄送成功後幫你 Dispose。** 這件事從 1.0.x 就是如此(當時是 `Attachment.Dispose()` 順手關掉底層串流),1.1.0 刻意保留——改掉的話,既有應用程式會無聲地漏檔案控制代碼。

由此推出的三條:

```csharp
// 正確——交出去之後就忘掉它
attachments.Add(new AttachmentsInfo
{
    FileName = "報表.pdf",
    FileType = MediaTypeNames.Application.Pdf,
    FileStream = File.OpenRead("report.pdf"),
});
await mail.SendMailAsync(receivers, null, attachments, subject, body);
// 執行到這一行時串流已經被釋放了
```

```csharp
// 錯誤——重複釋放
using var stream = File.OpenRead("report.pdf");
```

```csharp
// 錯誤——第二次寄送拿到的是已釋放的串流
await mail.SendMailAsync(receivers, null, attachments, "第一封", body);
await mail.SendMailAsync(others,    null, attachments, "第二封", body);   // 會擲例外

// 正確——每次寄送都重新組一份附件清單
```

**寄送失敗時串流不會被釋放**——例外會在釋放那一步之前就往上拋。如果這次失敗是終局的,請在錯誤處理路徑自己關掉。

---

## 例外

| 例外 | 時機 |
|---|---|
| `ArgumentNullException` | `VSmtpMailConfig` 多載傳入 `null`。 |
| `InvalidOperationException` | SMTP 設定未正確配置,訊息為 `SMTP 設定未正確配置`。 |
| `InvalidOperationException` | 寄送失敗。訊息是下方的四點診斷,`InnerException` 保留原始的 MailKit / socket 例外。 |
| `OperationCanceledException` | `CancellationToken` 被取消,原樣往上拋、不包裝。 |
| `MimeKit.ParseException` | 收件人、副本或寄件者位址不是合法的電子郵件位址。發生在組裝階段,連線之前。 |

### 寄送失敗訊息

```
郵件發送失敗。請檢查：
1. 網路連線是否正常
2. SMTP 設定是否正確 (Host: {Host}, Port: {Port})
3. 防火牆是否允許 Port {Port} 的對外連線
4. 帳號密碼是否正確
詳細錯誤：{原始例外訊息}
```

這段文字是公開契約,與 1.0.x 逐字相同——有應用程式在比對這段字串的話,升版後照樣運作。

會被包起來的內部例外型別包含 `SmtpCommandException`、`SmtpProtocolException`、`MailKit.Security.AuthenticationException`、`SslHandshakeException`、`ServiceNotConnectedException`、`ServiceNotAuthenticatedException`、`SocketException`、`IOException`、`TimeoutException`。

---

## Null 行為總表

| 輸入 | 行為 |
|---|---|
| `ReceiveInfos` 為 `null` | 視同空清單 |
| `CCInfos` 為 `null` | 視同空清單 |
| `AttachmentsInfos` 為 `null` | 沒有附件 |
| `AttachmentsInfo` 項目為 `null` | 略過 |
| `AttachmentsInfo.FileStream` 為 `null` | 該筆略過 |
| `AttachmentsInfo.FileName` 為空 | 附件無名稱 |
| `AttachmentsInfo.FileType` 為空或不合法 | `application/octet-stream` |
| `MailSubject` 為 `null` | 空主旨 |
| `MailBody` 為 `null` | 空內文 |
| `VSmtpMailConfig.UserName` 為空 | 跳過認證 |
| `VSmtpMailConfig.SenderAddress` 為空 | 寄件者退回 `UserName` |

---

## 延伸閱讀

- [快速上手](./getting-started.md)
- [設定說明](./configuration.md)
- [升級指南](./migration.md)
