---
title: Changelog
description: All notable changes to Ozakboy.Mail.
---

# Changelog

All notable changes to the **Ozakboy.Mail** package are recorded here.
Version numbers follow [Semantic Versioning](https://semver.org/).

---

## [1.3.0] - 2026-12-10

> Security update. The MailKit dependency moves from 4.17.0 to 5.1.0. **The Ozakboy.Mail public API does not change.** The version is a minor bump because the dependency tree changes for your project. Read the upgrade notes below.

### Fixed

- **Removed a vulnerable package from the dependency tree.** In 1.2.0, MailKit 4.17.0 → MimeKit brought in `System.Security.Cryptography.Pkcs` 8.0.1 / 10.0.0. Those versions are affected by CVE-2026-84008 ([GHSA-846f-f764-76mx](https://github.com/advisories/GHSA-846f-f764-76mx), high, denial of service) and CVE-2026-70162 ([GHSA-2fmv-rv2c-59x7](https://github.com/advisories/GHSA-2fmv-rv2c-59x7), moderate, denial of service). MailKit 5.1.0 depends on `MimeKit.Core`, which does not use `System.Security.Cryptography.Pkcs` or BouncyCastle.

### Technical

- `Microsoft.SourceLink.GitHub` 10.0.300 → 10.0.303. This fixes CVE-2026-62900 ([GHSA-23fw-v26w-5fgq](https://github.com/advisories/GHSA-23fw-v26w-5fgq)) in `Microsoft.Build.Tasks.Git`. This package runs at build time only and is not part of the NuGet package.
- Sample project `Ozakboy.Mail.TEST`: `Microsoft.Extensions.Configuration.Json` 8.0.0 → 8.0.1. This replaces the vulnerable `System.Text.Json` 8.0.0. The sample project is not published.

### Upgrade notes

- **Your project references MailKit 4.x directly:** upgrade that reference to 5.1.0 or later. If you do not, restore fails with NU1605 (package downgrade).
- **Your project uses S/MIME, OpenPGP, DKIM or BouncyCastle through the MimeKit package that Ozakboy.Mail brought in:** MailKit 5 no longer brings in those features. Add the `MimeKit.Cryptography` package (or `MimeKit`) to your project.
- Sending behaviour does not change. If the server rejects a recipient, `SendMail` / `SendMailAsync` still throws the same `InvalidOperationException`.

---

## [1.2.0] - 2026-08-28

> The sender address and the login account can now be separate. **No breaking changes**: with `SenderAddress` left empty, behaviour is identical to 1.1.0.

### Added

- **`VSmtpMailConfig.SenderAddress` (optional, defaults to an empty string)** — when set, it becomes the sender address and `UserName` is used for SMTP authentication only, which covers providers whose SMTP credentials are not a mailbox address (AWS SES, for example). When empty, `UserName` still supplies the sender address, exactly as in 1.1.0.
- **Unauthenticated relays can carry a valid sender** — leave `UserName` empty to skip authentication (as in 1.1.0) and set `SenderAddress` to the address to send from, and the message goes out with a correct `From`. On 1.1.0 that combination produced a message with no sender address.

### Technical

- xUnit tests for the sender selection logic, covering all three cases: `SenderAddress` set, `SenderAddress` empty falling back to `UserName`, and `UserName` empty combined with `SenderAddress`.

---

## [1.1.0] - 2026-08-28

> The transport moves from `System.Net.Mail.SmtpClient` to **MailKit**, and an asynchronous API arrives. **No breaking changes**: `IMail` and every existing public member keep their exact signatures, namespaces and exception messages.

### Added

- **`IMailAsync` interface** with `SendMailAsync(...)`, including `CancellationToken` support. Kept as a separate interface so existing `IMail` implementers are not broken. `Mail` now implements both `IMail` and `IMailAsync`.
- **`Mail(VSmtpMailConfig)` constructor** — build the sender straight from a settings object when the configuration comes from environment variables or the Options pattern, with no `IConfiguration` involved. Throws `ArgumentNullException` when the argument is null.
- **Multi-targeting**: `netstandard2.0`, `netstandard2.1`, `net8.0`, `net9.0`, `net10.0` (1.0.x shipped `net6.0` only). `netstandard2.0` brings .NET Framework 4.6.1+, .NET Core 2.0+ and Mono / Xamarin / Unity into range.
- **xUnit test project** (`Ozakboy.Mail.Tests`) covering the public contract offline: settings validation, message assembly, recipient and CC mapping, HTML vs plain-text body selection, attachment skipping, content-type fallback, attachment stream disposal and the diagnostic exception format.

### Improved

- **Port 465 now works.** `System.Net.Mail.SmtpClient` only ever supported STARTTLS, so implicit-SSL servers on port 465 always failed. MailKit connects with `SecureSocketOptions.Auto`, which picks the correct mode for 465, 587 and 25 automatically.
- **Missing configuration no longer produces a `NullReferenceException`.** When the configuration binds to nothing at all, `SendMail` / `SendMailAsync` now throw `InvalidOperationException("SMTP 設定未正確配置")` — the same exception the missing-section case already threw.
- **Attachments with an empty or unparsable content type** fall back to `application/octet-stream` instead of failing the whole send.
- **Attachments without a file name** are still accepted, matching the 1.0.x `System.Net.Mail.Attachment` behaviour.
- **SMTP authentication is skipped when `UserName` is empty**, which makes internal relay servers that accept unauthenticated submission usable.

### Technical

- Internal transport extracted to `Ozakboy.Mail.Core.MailTransport` (`internal`). The synchronous and asynchronous paths share one message-assembly implementation, so they cannot drift apart.
- The synchronous path calls MailKit's synchronous API — no `.Result` / `.Wait()` over an async call. Every `await` inside the library uses `ConfigureAwait(false)`.
- Deterministic builds, SourceLink, embedded untracked sources and a `.snupkg` symbol package.
- .NET analyzers at the latest analysis level with `EnforceCodeStyleInBuild`; the library builds warning-free across all five target frameworks.
- `Microsoft.Extensions.Configuration.Abstractions` 6.0.0 → 8.0.0, `Microsoft.Extensions.Configuration.Binder` 6.0.0 → 8.0.2.
- New dependency: `MailKit` 4.17.0.
- Repository housekeeping: build output, `.vs/` and `*.user` files removed from version control; the changelog moved to bilingual `docs/{en,zh-TW}/changelog.md`.

---

## [1.0.2] - 2025-12-24

### Fixed
- CC recipients were wrongly added to `Bcc`; they now go to `MailMessage.CC`.
- `VMailSettings` and `VSmtpMailConfig` were `internal`, which made configuration binding fail. They are now `public`.
- Added a null check for the SMTP settings — an `InvalidOperationException` is thrown when the configuration is missing.
- Added a null check for attachment `FileStream` values to avoid a null reference exception.

### Improved
- Removed all C# nullable warnings.
- Gave every view-model property a default value.
- Updated the Gmail SMTP example to use port 587.

### Documentation
- Rewrote `README.md` with clearer setup instructions and a Gmail-specific example.
- Added `CHANGELOG.md`.

---

## [1.0.1]

Earlier release.

---

## [1.0.0]

Initial release.
