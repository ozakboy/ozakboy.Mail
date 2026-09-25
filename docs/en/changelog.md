---
title: Changelog
description: All notable changes to Ozakboy.Mail.
---

# Changelog

All notable changes to the **Ozakboy.Mail** package are recorded here.
Version numbers follow [Semantic Versioning](https://semver.org/).

---

## [Unreleased]

> Build-infrastructure and dependency refresh only. **No changes to the library's code or public API**; the package version stays 1.2.0.

### Technical

- **Dependencies refreshed**: `MailKit` 4.17.0 → 4.18.0; `Microsoft.Extensions.Configuration.Abstractions` 8.0.0 → 10.0.12 and `Microsoft.Extensions.Configuration.Binder` 8.0.2 → 10.0.12. Both 10.x packages still ship `netstandard2.0` assets, so the target framework list (`netstandard2.0`, `netstandard2.1`, `net8.0`, `net9.0`, `net10.0`) is unchanged.
- **SourceLink via the .NET SDK** (`PublishRepositoryUrl` + `EmbedUntrackedSources`). The `Microsoft.SourceLink.GitHub` plug-in package is gone, and with it the `NU1902` security advisory its `Microsoft.Build.Tasks.Git` dependency raised on every build.
- **Tests moved from xUnit 2.9 + `Microsoft.NET.Test.Sdk` to MSTest 4.4 on Microsoft.Testing.Platform** (`EnableMSTestRunner`, `TestingPlatformDotnetTestSupport`, repo-level `global.json` with `test.runner`). All 29 test cases were ported one-to-one (`[Fact]` / `[Theory]` + `[InlineData]` → `[TestMethod]` / `[DataRow]`); the test project's transitive package graph no longer contains `Newtonsoft.Json` or `Microsoft.NET.Test.Sdk`. Run with `dotnet test --solution Ozakboy.Mail/Ozakboy.Mail.sln`.
- **`Directory.Build.props`** now centralises the version, package metadata, analyzer level, deterministic build and SourceLink settings, matching the other `Ozakboy.*` packages; the library builds with `TreatWarningsAsErrors` across all five target frameworks.
- **CI**: new GitHub Actions workflow `build.yml` (restore, Release build, `dotnet test --solution … --report-trx`, trx upload) runs on every push to `main` and every pull request. The site deployment workflow is untouched.
- **Manual sample projects** `Ozakboy.Mail.TEST` and `Ozakboy.Mail.WebApiTest` moved from `net8.0` (end of support November 2026) to `net10.0`. The Web API sample replaces `Swashbuckle.AspNetCore` 6.9.0 with the first-party `Microsoft.AspNetCore.OpenApi` 10.0.12 that the .NET 10 template uses; the document is served at `/openapi/v1.json` in Development.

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
