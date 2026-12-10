---
title: Getting Started
description: Install Ozakboy.Mail 1.1.0, add one configuration section and send your first mail — synchronously or asynchronously.
---

# Getting Started

## Install

```bash
dotnet add package Ozakboy.Mail --version 1.3.0
```

Supported target frameworks: `netstandard2.0`, `netstandard2.1`, `net8.0`, `net9.0`, `net10.0`.

## 1. Configure SMTP

Add an `SmtpMailConfig` section to `appsettings.json`. It must sit at the **root** of the configuration — that is where `Mail(IConfiguration)` looks for it.

```json
{
  "SmtpMailConfig": {
    "Host": "smtp.gmail.com",
    "Port": 587,
    "UserName": "your-email@gmail.com",
    "Password": "your-app-password",
    "Name": "Sender display name"
  }
}
```

`UserName` doubles as the sender address unless the optional `SenderAddress` (1.2.0+) overrides it, and `Name` is the display name recipients see. Full field reference: [Configuration](./configuration.md).

> **Gmail**: use an [app password](https://myaccount.google.com/apppasswords), not your account password. Port 587 (STARTTLS) and 465 (implicit SSL) both work since 1.1.0.

## 2. Register the service

### ASP.NET Core

```csharp
using Ozakboy.Mail;

builder.Services.AddScoped<IMail, Mail>();        // synchronous
builder.Services.AddScoped<IMailAsync, Mail>();   // asynchronous
```

Register either or both. `Mail(IConfiguration)` is resolved automatically because `IConfiguration` is already in the container.

### Console or any other project type

```csharp
using Microsoft.Extensions.Configuration;
using Ozakboy.Mail;

var configuration = new ConfigurationBuilder()
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json")
    .Build();

IMail mail = new Mail(configuration);
```

You will need these packages in the host project:

```bash
dotnet add package Microsoft.Extensions.Configuration
dotnet add package Microsoft.Extensions.Configuration.Json
```

### Without `IConfiguration`

When the settings come from environment variables, a secret store or the Options pattern, hand over a `VSmtpMailConfig` directly:

```csharp
using Ozakboy.Mail;
using Ozakboy.Mail.ViewModels;

IMailAsync mail = new Mail(new VSmtpMailConfig
{
    Host = Environment.GetEnvironmentVariable("SMTP_HOST"),
    Port = int.Parse(Environment.GetEnvironmentVariable("SMTP_PORT")),
    UserName = Environment.GetEnvironmentVariable("SMTP_USER"),
    Password = Environment.GetEnvironmentVariable("SMTP_PASSWORD"),
    Name = "Sender display name",
});
```

## 3. Send your first mail

### Synchronous

```csharp
using Ozakboy.Mail;

var receivers = new List<MailInfo>
{
    new MailInfo("someone@example.com", "Someone"),
};

mail.SendMail(
    receivers,
    null,                       // CC — null means none
    null,                       // attachments — null means none
    "Hello from Ozakboy.Mail",
    "This is a plain text mail.",
    false);                     // IsBodyHtml
```

### Asynchronous

```csharp
await mail.SendMailAsync(
    receivers,
    null,
    null,
    "Hello from Ozakboy.Mail",
    "<h1>This is an HTML mail</h1><p>Body goes here.</p>",
    true,                       // IsBodyHtml
    cancellationToken);
```

## 4. Recipients, CC and attachments

```csharp
using System.Net.Mime;
using Ozakboy.Mail;

var receivers = new List<MailInfo>
{
    new MailInfo("first@example.com", "First recipient"),
    new MailInfo("second@example.com"),          // display name is optional
};

var cc = new List<MailInfo>
{
    new MailInfo("manager@example.com", "Manager"),
};

var attachments = new List<AttachmentsInfo>
{
    new AttachmentsInfo
    {
        FileName = "report.pdf",
        FileType = MediaTypeNames.Application.Pdf,
        FileStream = File.OpenRead("report.pdf"),
    },
};

await mail.SendMailAsync(receivers, cc, attachments, "Monthly report", "<p>Attached.</p>");
```

Three things worth knowing about attachments:

1. **The stream is disposed for you** once the send succeeds. Do not wrap it in a `using` block, and do not reuse it for a second send — open a fresh stream instead.
2. Entries whose `FileStream` is `null` are **skipped silently**.
3. An empty or unparsable `FileType` falls back to `application/octet-stream`.

## 5. Handle failures

```csharp
try
{
    await mail.SendMailAsync(receivers, null, null, subject, body);
}
catch (InvalidOperationException ex)
{
    // ex.Message  — the four-point diagnostic checklist with your host and port
    // ex.InnerException — the original MailKit / socket exception
    logger.LogError(ex, "Mail send failed");
}
```

`InvalidOperationException` covers both "the SMTP settings are missing" and "the send failed". See [API Reference](./api.md#exceptions) for the full list.

## Next steps

- [Configuration](./configuration.md) — every field, environment variables, common providers
- [API Reference](./api.md) — every public member and exception
- [Migration](./migration.md) — upgrading from 1.0.x
