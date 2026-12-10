---
title: Migration Guide
description: Upgrade Ozakboy.Mail from 1.2.x to 1.3.0 (MailKit 5 security update) and from 1.0.x to 1.1.0. No breaking changes in the Ozakboy.Mail API.
---

# Migration Guide — 1.2.x → 1.3.0

**Short version: bump the version number.** Your Ozakboy.Mail code does not change. 1.3.0 is a security update. The MailKit dependency moves from 4.17.0 to 5.1.0 to remove a vulnerable `System.Security.Cryptography.Pkcs` version. See the [changelog](./changelog.md) for the advisories.

```bash
dotnet add package Ozakboy.Mail --version 1.3.0
```

Check two cases after the upgrade:

1. **Your project references MailKit 4.x directly.** Upgrade that reference to 5.1.0 or later. If you do not, restore fails with NU1605 (package downgrade). Read the [MailKit porting guide](https://github.com/jstedfast/MailKit/blob/master/PortingGuide.md) if your own code calls MailKit.
2. **Your project uses S/MIME, OpenPGP, DKIM or BouncyCastle through the MimeKit package that Ozakboy.Mail brought in.** MailKit 5 depends on `MimeKit.Core`, which does not include those features. Add `MimeKit.Cryptography` (or `MimeKit`) to your project.

If neither case applies, no other change is necessary.

---

# Migration Guide — 1.0.x → 1.1.0

**Short version: bump the version number. Nothing else has to change.**

`IMail`, `Mail`, `MailInfo`, `AttachmentsInfo`, `VMailSettings` and `VSmtpMailConfig` all keep their exact signatures, namespaces and default values. Existing `appsettings.json` files keep working as-is, and the exception messages are byte-for-byte identical.

---

## 1. Update the package reference

```diff
- <PackageReference Include="Ozakboy.Mail" Version="1.0.2" />
+ <PackageReference Include="Ozakboy.Mail" Version="1.1.0" />
```

Or:

```bash
dotnet add package Ozakboy.Mail --version 1.1.0
```

Your code compiles and runs unchanged. Everything below is optional.

---

## 2. Behaviour differences worth knowing

### 2.1 Port 465 now works

This is the one behaviour change you might actually notice, and it is a fix rather than a regression.

1.0.x used `System.Net.Mail.SmtpClient` with `EnableSsl = true`, which only ever meant STARTTLS. A server on port 465 expects the TLS handshake *before* any SMTP conversation, so those connections always failed.

1.1.0 connects through MailKit with `SecureSocketOptions.Auto`:

| Port | 1.0.x | 1.1.0 |
|---|---|---|
| 587 (STARTTLS) | ✅ | ✅ |
| 465 (implicit SSL) | ❌ always failed | ✅ |
| 25 (plain / STARTTLS) | ⚠️ forced STARTTLS | ✅ upgrades when offered |

If you worked around this by forcing 587 on a provider that prefers 465, you can now switch back.

### 2.2 Certificate validation

MailKit validates the server certificate against the system trust store. `System.Net.Mail.SmtpClient` did too, so this is not new — but a self-signed certificate on an internal relay that previously slipped through a custom `ServicePointManager.ServerCertificateValidationCallback` will now fail, because that global hook does not apply to MailKit. Install a trusted certificate, or use a port that does not negotiate TLS.

### 2.3 Missing configuration

When the configuration bound to nothing at all, 1.0.x threw `NullReferenceException`. 1.1.0 throws `InvalidOperationException("SMTP 設定未正確配置")` — the same exception the "section is missing" case already threw. If you were catching `NullReferenceException` for this (you probably were not), catch `InvalidOperationException` instead.

### 2.4 Empty `UserName`

1.0.x always sent credentials. 1.1.0 skips authentication entirely when `UserName` is empty, which makes unauthenticated internal relays usable. Configurations with a `UserName` are unaffected.

### 2.5 Attachment content types

An empty or malformed `FileType` now falls back to `application/octet-stream` instead of failing the send.

---

## 3. Optional: move to the async API

The synchronous path is not deprecated and is not going away. But if you are sending from an ASP.NET Core request handler or a background service, the async path frees the thread while waiting on the network:

```diff
- builder.Services.AddScoped<IMail, Mail>();
+ builder.Services.AddScoped<IMailAsync, Mail>();
```

```diff
- _mail.SendMail(receivers, cc, attachments, subject, body);
+ await _mail.SendMailAsync(receivers, cc, attachments, subject, body, true, cancellationToken);
```

Register both interfaces if some call sites stay synchronous:

```csharp
builder.Services.AddScoped<IMail, Mail>();
builder.Services.AddScoped<IMailAsync, Mail>();
```

> The synchronous path calls MailKit's synchronous API directly. There is no `.Result` or `.Wait()` inside, so `SendMail` is safe to call from a UI thread or a legacy synchronous context — it will block, but it will not deadlock.

---

## 4. Optional: settings without `IConfiguration`

If your SMTP settings come from environment variables, you no longer need to build an `IConfiguration` just to satisfy the constructor:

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
+     Name = "Sender display name",
+ });
```

> **One DI caveat.** `Mail` now has two single-parameter constructors. If you register `VSmtpMailConfig` as a service *and* register `Mail` by type (`AddScoped<IMail, Mail>()`), the container can resolve both constructors and will refuse to choose. Use a factory registration instead — see [Configuration §2](./configuration.md#2-settings-from-environment-variables).

---

## 5. Target framework

1.0.x shipped `net6.0` only. 1.1.0 targets `netstandard2.0`, `netstandard2.1`, `net8.0`, `net9.0` and `net10.0`. Nothing was dropped — projects on .NET 6 and .NET 7 resolve the `netstandard2.1` assets and keep working, although both runtimes are out of support.

---

## 6. New dependency

`MailKit` 4.17.0 is now a package dependency (it brings `MimeKit` with it). `Microsoft.Extensions.Configuration.Abstractions` and `.Binder` moved from 6.0.0 to 8.0.x. If your project pins those packages at 6.x, NuGet will unify upward — check for a version conflict warning after restore.

---

## See also

- [Changelog](./changelog.md)
- [API Reference](./api.md)
