---
title: API Reference
description: Complete public API of Ozakboy.Mail 1.3.0 — IMail, IMailAsync, Mail, MailInfo, AttachmentsInfo, VSmtpMailConfig.
---

# API Reference

> Source of truth: [`Ozakboy.Mail/Ozakboy.Mail/`](https://github.com/ozakboy/ozakboy.Mail/tree/main/Ozakboy.Mail/Ozakboy.Mail). The generated XML documentation ships inside the NuGet package.

## Namespaces

| Namespace | Contents |
|---|---|
| `Ozakboy.Mail` | `IMail`, `IMailAsync`, `Mail`, `MailInfo`, `AttachmentsInfo` |
| `Ozakboy.Mail.ViewModels` | `VMailSettings`, `VSmtpMailConfig` |
| `Ozakboy.Mail.Core` | Internal transport. Not part of the public API — do not take a dependency on it. |

> `MailInfo` and `AttachmentsInfo` live in the `Ozakboy.Mail` namespace even though their source files sit in a `ViewModels/` folder. This is historical and is **not** going to be corrected — moving a type between namespaces is a breaking change.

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

The synchronous contract. Unchanged since 1.0.x, and it will stay unchanged — new capabilities go into new interfaces rather than new members here, so that existing implementations keep compiling.

### `SendMail`

| Parameter | Type | Description |
|---|---|---|
| `ReceiveInfos` | `List<MailInfo>` | Recipients. `null` is treated as an empty list. |
| `CCInfos` | `List<MailInfo>` | CC recipients. `null` is treated as an empty list. |
| `AttachmentsInfos` | `List<AttachmentsInfo>` | Attachments. `null` means none. Entries whose `FileStream` is `null` are skipped. |
| `MailSubject` | `string` | Subject line. `null` is treated as an empty subject. |
| `MailBody` | `string` | Body content. `null` is treated as an empty body. |
| `IsBodyHtml` | `bool` | `true` (default) sends the body as `text/html`; `false` sends it as `text/plain`. |

**Returns**: nothing. The method blocks until the server has accepted the message.

**Throws**: see [Exceptions](#exceptions).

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

Added in 1.1.0.

### `SendMailAsync`

Parameters are identical to `SendMail`, plus:

| Parameter | Type | Description |
|---|---|---|
| `cancellationToken` | `CancellationToken` | Cancels the connect / authenticate / send sequence. Cancellation surfaces as `OperationCanceledException` and is **not** wrapped in `InvalidOperationException`. |

**Returns**: a `Task` that completes once the server has accepted the message.

**Throws**: see [Exceptions](#exceptions).

> Cancelling a send in flight does not un-send a message the server has already accepted. Treat cancellation as "stop waiting", not "undo".

---

## 3. `Mail`

```csharp
namespace Ozakboy.Mail;

public class Mail : IMail, IMailAsync
```

The single implementation. It holds no connection between calls — every send opens its own SMTP connection and closes it afterwards, so an instance is safe to register as scoped, transient or singleton.

### 3.1 `Mail(IConfiguration _configuration)`

```csharp
IMail mail = new Mail(configuration);
```

Binds the configuration **root** to `VMailSettings` and keeps `SmtpMailConfig` from it. Present since 1.0.x; the parameter name `_configuration` is preserved for callers using named arguments.

A configuration that binds to nothing does **not** throw here — the failure surfaces on the first send, as `InvalidOperationException("SMTP 設定未正確配置")`.

### 3.2 `Mail(VSmtpMailConfig smtpConfig)`

```csharp
IMailAsync mail = new Mail(new VSmtpMailConfig { Host = "…", Port = 587, … });
```

Added in 1.1.0. Takes the settings object directly, with no `IConfiguration` involved — the natural fit when settings come from environment variables or the Options pattern.

**Throws** `ArgumentNullException` when `smtpConfig` is `null`.

### 3.3 `SendMail(...)` / `SendMailAsync(...)`

The implementations of `IMail` and `IMailAsync`. Both run the same sequence:

1. Resolve the SMTP settings; throw `InvalidOperationException` if they are missing.
2. Assemble the message — sender, recipients, CC, body, attachments. The sender address comes from `SenderAddress`, falling back to `UserName` when it is empty.
3. Connect with `SecureSocketOptions.Auto`, authenticate when `UserName` is non-empty, send, disconnect.
4. On success, dispose the attachment streams.

Steps 1 and 2 never touch the network, so a configuration or address mistake fails immediately rather than after a connection timeout.

---

## 4. `MailInfo`

```csharp
namespace Ozakboy.Mail;

public class MailInfo
{
    public MailInfo();
    public MailInfo(string _Address);
    public MailInfo(string _Address, string _Name);

    public string Address { get; set; }   // default ""
    public string Name    { get; set; }   // default ""
}
```

| Member | Description |
|---|---|
| `MailInfo()` | Both properties default to `""`. |
| `MailInfo(string _Address)` | Sets `Address`; `Name` stays `""`. |
| `MailInfo(string _Address, string _Name)` | Sets both. |
| `Address` | The email address. Required — an invalid address throws while the message is being assembled. |
| `Name` | Display name. Optional; an empty name sends the bare address. |

---

## 5. `AttachmentsInfo`

```csharp
namespace Ozakboy.Mail;

public class AttachmentsInfo
{
    public Stream? FileStream { get; set; }   // default null
    public string  FileName   { get; set; }   // default ""
    public string  FileType   { get; set; }   // default ""
}
```

| Member | Description |
|---|---|
| `FileStream` | The attachment content. When `null`, the whole entry is skipped silently. |
| `FileName` | The file name recipients see. May be empty — the attachment is then unnamed. |
| `FileType` | MIME content type, for example `application/pdf`. Empty or unparsable values fall back to `application/octet-stream`. |

`System.Net.Mime.MediaTypeNames` is a convenient source of correct values:

```csharp
FileType = MediaTypeNames.Application.Pdf;
FileType = MediaTypeNames.Application.Json;
FileType = MediaTypeNames.Text.Plain;
```

---

## Attachment stream ownership

**The library disposes the streams you hand it, once the send succeeds.** This has been true since 1.0.x (where `Attachment.Dispose()` closed the underlying stream) and is preserved deliberately in 1.1.0, because changing it would silently leak file handles in existing applications.

What follows from that:

```csharp
// Correct — hand over the stream and forget about it
attachments.Add(new AttachmentsInfo
{
    FileName = "report.pdf",
    FileType = MediaTypeNames.Application.Pdf,
    FileStream = File.OpenRead("report.pdf"),
});
await mail.SendMailAsync(receivers, null, attachments, subject, body);
// the stream is already disposed here
```

```csharp
// Wrong — double disposal, and the stream is unusable inside the using block's tail
using var stream = File.OpenRead("report.pdf");
```

```csharp
// Wrong — the second send gets a disposed stream
await mail.SendMailAsync(receivers, null, attachments, "First", body);
await mail.SendMailAsync(others,    null, attachments, "Second", body);   // throws

// Correct — build a fresh attachment list per send
```

**When a send fails, the streams are not disposed** — the exception propagates before the disposal step. Close them yourself in your error path if the failure is terminal.

---

## Exceptions

| Exception | When |
|---|---|
| `ArgumentNullException` | `new Mail(null)` with the `VSmtpMailConfig` overload. |
| `InvalidOperationException` | The SMTP settings are missing — message: `SMTP 設定未正確配置`. |
| `InvalidOperationException` | The send failed. Message is the four-point diagnostic below; `InnerException` holds the original MailKit / socket exception. |
| `OperationCanceledException` | The `CancellationToken` was cancelled. Propagates unwrapped. |
| `MimeKit.ParseException` | A recipient, CC or sender address is not a valid email address. Thrown during assembly, before any connection. |

### The send-failure message

```
郵件發送失敗。請檢查：
1. 網路連線是否正常
2. SMTP 設定是否正確 (Host: {Host}, Port: {Port})
3. 防火牆是否允許 Port {Port} 的對外連線
4. 帳號密碼是否正確
詳細錯誤：{inner exception message}
```

This wording is a public contract and is byte-for-byte identical to 1.0.x — applications that match on it keep working.

Wrapped inner exception types include `SmtpCommandException`, `SmtpProtocolException`, `MailKit.Security.AuthenticationException`, `SslHandshakeException`, `ServiceNotConnectedException`, `ServiceNotAuthenticatedException`, `SocketException`, `IOException` and `TimeoutException`.

---

## Null handling summary

| Input | Behaviour |
|---|---|
| `ReceiveInfos` is `null` | Treated as an empty list |
| `CCInfos` is `null` | Treated as an empty list |
| `AttachmentsInfos` is `null` | No attachments |
| An `AttachmentsInfo` entry is `null` | Skipped |
| `AttachmentsInfo.FileStream` is `null` | That entry is skipped |
| `AttachmentsInfo.FileName` is empty | Attachment is unnamed |
| `AttachmentsInfo.FileType` is empty or invalid | `application/octet-stream` |
| `MailSubject` is `null` | Empty subject |
| `MailBody` is `null` | Empty body |
| `VSmtpMailConfig.UserName` is empty | Authentication is skipped |
| `VSmtpMailConfig.SenderAddress` is empty | The sender falls back to `UserName` |

---

## See also

- [Getting Started](./getting-started.md)
- [Configuration](./configuration.md)
- [Migration](./migration.md)
