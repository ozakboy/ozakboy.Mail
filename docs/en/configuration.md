---
title: Configuration
description: Every SmtpMailConfig field, how to inject settings from environment variables, and settings for common mail providers.
---

# Configuration

All configuration lives in a single object, `VSmtpMailConfig`. It reaches `Mail` in one of two ways:

| Constructor | Where the settings come from |
|---|---|
| `Mail(IConfiguration)` | The `SmtpMailConfig` section at the **root** of the configuration |
| `Mail(VSmtpMailConfig)` | An object you build yourself — environment variables, a secret store, the Options pattern |

---

## 1. `SmtpMailConfig` fields

| Field | Type | Default | Description |
|---|---|---|---|
| `Host` | `string` | `""` | SMTP server host name, for example `smtp.gmail.com`. |
| `Port` | `int` | `0` | SMTP port. `587` (STARTTLS), `465` (implicit SSL) and `25` (plain / internal relay) are all handled — the connection mode is negotiated automatically. |
| `UserName` | `string` | `""` | Account name. **Also used as the sender address** when `SenderAddress` is empty. When empty, SMTP authentication is skipped entirely. |
| `SenderAddress` | `string` | `""` | Sender address (since 1.2.0). When empty, `UserName` is used instead; when set, it becomes the sender address and `UserName` is used for authentication only. |
| `Password` | `string` | `""` | Account password, or an app password where the provider requires one. |
| `Name` | `string` | `""` | Sender display name shown to recipients. |

The section must sit at the root of the configuration:

```json
{
  "SmtpMailConfig": {
    "Host": "smtp.example.com",
    "Port": 587,
    "UserName": "no-reply@example.com",
    "Password": "…",
    "Name": "Example Notifications"
  }
}
```

If the section is missing — or the configuration binds to nothing at all — the first `SendMail` / `SendMailAsync` call throws `InvalidOperationException("SMTP 設定未正確配置")`. The check is deliberately deferred to send time, so constructing `Mail` never throws for a missing section.

---

## 2. Settings from environment variables

Never commit a password. When settings come from the environment, build `VSmtpMailConfig` yourself and use the 1.1.0 constructor:

```csharp
using Ozakboy.Mail;
using Ozakboy.Mail.ViewModels;

var smtp = new VSmtpMailConfig
{
    Host = Environment.GetEnvironmentVariable("SMTP_HOST"),
    Port = int.Parse(Environment.GetEnvironmentVariable("SMTP_PORT") ?? "587"),
    UserName = Environment.GetEnvironmentVariable("SMTP_USER"),
    Password = Environment.GetEnvironmentVariable("SMTP_PASSWORD"),
    SenderAddress = Environment.GetEnvironmentVariable("SMTP_SENDER_ADDRESS"), // optional since 1.2.0; empty falls back to UserName
    Name = Environment.GetEnvironmentVariable("SMTP_SENDER_NAME"),
};

IMailAsync mail = new Mail(smtp);
```

Registered in ASP.NET Core as a singleton settings object:

```csharp
builder.Services.Configure<VSmtpMailConfig>(builder.Configuration.GetSection("SmtpMailConfig"));

builder.Services.AddScoped<IMailAsync>(sp =>
    new Mail(sp.GetRequiredService<IOptions<VSmtpMailConfig>>().Value));
```

> ASP.NET Core's default configuration already reads environment variables, so `SmtpMailConfig__Password` in the environment overrides the JSON value without any code change. Use that if you prefer to keep `Mail(IConfiguration)`.

> **Do not register `VSmtpMailConfig` as a plain service** (`AddSingleton<VSmtpMailConfig>(...)`) while also registering `Mail` by type (`AddScoped<IMail, Mail>()`). With both `IConfiguration` and `VSmtpMailConfig` resolvable, the container cannot decide between the two constructors. Use the factory form shown above instead.

---

## 3. Common providers

### Gmail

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

- Two-step verification must be on, and the password must be an [app password](https://myaccount.google.com/apppasswords) — a normal account password is rejected.
- Port `465` works too, as implicit SSL. On 1.0.x it did not; that is the headline fix in 1.1.0.

### Outlook.com / Microsoft 365

```json
{
  "SmtpMailConfig": {
    "Host": "smtp-mail.outlook.com",
    "Port": 587,
    "UserName": "your-email@outlook.com",
    "Password": "your-app-password",
    "Name": "Sender display name"
  }
}
```

Business tenants normally use `smtp.office365.com`. Microsoft has been switching tenants to OAuth 2.0 for SMTP AUTH; this library authenticates with a user name and password, so a tenant with basic authentication disabled will not accept it. Ask your administrator whether SMTP AUTH is enabled, or use a relay.

### Yahoo Mail

```json
{
  "SmtpMailConfig": {
    "Host": "smtp.mail.yahoo.com",
    "Port": 465,
    "UserName": "your-email@yahoo.com",
    "Password": "your-app-password",
    "Name": "Sender display name"
  }
}
```

### Sender address separate from the login account (AWS SES-style services)

Some providers issue SMTP credentials that are not a mailbox address at all. AWS SES is the classic case: the user name is an access key ID that looks like `AKIA…`, while the sender has to be an address on a domain you verified in SES. 1.1.0 could not express that combination — `UserName` served as both the login and the sender address. Since 1.2.0, `SenderAddress` covers it.

```json
{
  "SmtpMailConfig": {
    "Host": "email-smtp.us-east-1.amazonaws.com",
    "Port": 587,
    "UserName": "AKIAXXXXXXXXXXXXXXXX",
    "Password": "your-smtp-secret-key",
    "SenderAddress": "no-reply@example.com",
    "Name": "Example Notifications"
  }
}
```

### Internal relay without authentication

```json
{
  "SmtpMailConfig": {
    "Host": "mail-relay.internal",
    "Port": 25,
    "UserName": "",
    "Password": "",
    "SenderAddress": "no-reply@example.com",
    "Name": "System Notifications"
  }
}
```

Leaving `UserName` empty skips the authentication step. On 1.1.0 that was a problem, because `UserName` also supplied the sender address: an empty value meant the message had no `From` address and most servers rejected it. Since 1.2.0, an empty `UserName` (skipping authentication) combined with `SenderAddress` sends a message with a valid `From`.

---

## 4. Connection security

There is no setting for this, by design. MailKit connects with `SecureSocketOptions.Auto`, which means:

| Port | What happens |
|---|---|
| `465` | Implicit SSL — the TLS handshake happens before any SMTP command |
| `587` | STARTTLS — plain connection, upgraded to TLS immediately |
| `25` | Plain, upgraded with STARTTLS when the server advertises it |

The certificate is validated against the system trust store. A self-signed certificate on an internal relay will therefore fail with an `SslHandshakeException` wrapped in `InvalidOperationException` — use a certificate the machine trusts, or a port that does not require TLS.

---

## See also

- [Getting Started](./getting-started.md)
- [API Reference](./api.md)
