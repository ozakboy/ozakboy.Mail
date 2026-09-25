---
title: 更新紀錄
description: Ozakboy.Mail 的所有重要變更。
---

# 更新紀錄

所有關於 Ozakboy.Mail 套件的重要變更都記錄在此。
版號遵循[語意化版本](https://semver.org/lang/zh-TW/)。

---

## [Unreleased]

> 只有建置基礎設施與相依套件的更新。**函式庫程式碼與公開 API 完全沒有變動**,套件版號維持 1.2.0。

### 技術改進

- **相依套件更新**:`MailKit` 4.17.0 → 4.18.0;`Microsoft.Extensions.Configuration.Abstractions` 8.0.0 → 10.0.12、`Microsoft.Extensions.Configuration.Binder` 8.0.2 → 10.0.12。兩個 10.x 套件仍提供 `netstandard2.0` 資產,目標框架清單(`netstandard2.0`、`netstandard2.1`、`net8.0`、`net9.0`、`net10.0`)維持不變。
- **SourceLink 改用 .NET SDK 內建支援**(`PublishRepositoryUrl` + `EmbedUntrackedSources`)。移除 `Microsoft.SourceLink.GitHub` 外掛套件,連帶消除它經由 `Microsoft.Build.Tasks.Git` 每次建置都出現的 `NU1902` 安全通報。
- **測試專案由 xUnit 2.9 + `Microsoft.NET.Test.Sdk` 改為 MSTest 4.4 + Microsoft.Testing.Platform**(`EnableMSTestRunner`、`TestingPlatformDotnetTestSupport`、repo 根目錄的 `global.json` 設定 `test.runner`)。29 個測試案例一對一移植(`[Fact]` / `[Theory]` + `[InlineData]` → `[TestMethod]` / `[DataRow]`);測試專案的遞移相依不再含 `Newtonsoft.Json` 與 `Microsoft.NET.Test.Sdk`。執行方式:`dotnet test --solution Ozakboy.Mail/Ozakboy.Mail.sln`。
- **新增 `Directory.Build.props`**,把版號、套件中繼資料、分析器等級、可重現建置與 SourceLink 設定集中管理,與其他 `Ozakboy.*` 套件一致;函式庫在五個目標框架下皆以 `TreatWarningsAsErrors` 建置。
- **CI**:新增 GitHub Actions 工作流程 `build.yml`(restore、Release 建置、`dotnet test --solution … --report-trx`、上傳 trx),每次 push 到 `main` 與每個 pull request 都會執行。網站部署的工作流程不受影響。
- **手動測試範例專案** `Ozakboy.Mail.TEST` 與 `Ozakboy.Mail.WebApiTest` 從 `net8.0`(2026 年 11 月終止支援)升到 `net10.0`。Web API 範例以 .NET 10 範本採用的第一方套件 `Microsoft.AspNetCore.OpenApi` 10.0.12 取代 `Swashbuckle.AspNetCore` 6.9.0;開發環境下文件位於 `/openapi/v1.json`。

---

## [1.2.0] - 2026-08-28

> 寄件者位址與認證帳號從此可以分離。**無破壞性變更**:`SenderAddress` 留空時行為與 1.1.0 完全相同。

### 新增功能

- **`VSmtpMailConfig.SenderAddress`(選填,預設空字串)**——非空時作為寄件者位址,`UserName` 僅用於 SMTP 認證;適用 SMTP 憑證不是信箱位址的服務(如 AWS SES)。留空時沿用 `UserName` 作為寄件者,與 1.1.0 行為一致。
- **免驗證中繼可帶合法寄件者**——`UserName` 留空(跳過認證,同 1.1.0)搭配 `SenderAddress` 填寄件位址,即可寄出帶正確 `From` 的信;1.1.0 這個組合會寄出沒有寄件者位址的訊息。

### 技術改進

- 新增寄件者選擇邏輯的 xUnit 測試:SenderAddress 非空、留空退回 UserName、UserName 留空搭配 SenderAddress 三種情境。

---

## [1.1.0] - 2026-08-28

> 底層由 `System.Net.Mail.SmtpClient` 換成 **MailKit**,並補上非同步 API。**無破壞性變更**:`IMail` 與所有既有公開成員的簽章、命名空間、例外訊息完全維持原樣。

### 新增功能

- **`IMailAsync` 介面**,提供 `SendMailAsync(...)` 並支援 `CancellationToken`。刻意獨立成新介面,既有的 `IMail` 實作者不會被破壞。`Mail` 現在同時實作 `IMail` 與 `IMailAsync`。
- **`Mail(VSmtpMailConfig)` 建構子**——設定來自環境變數或 Options 模式時,可以直接丟設定物件,完全不需要 `IConfiguration`。傳入 null 擲 `ArgumentNullException`。
- **多目標框架**:`netstandard2.0`、`netstandard2.1`、`net8.0`、`net9.0`、`net10.0`(1.0.x 只有 `net6.0`)。`netstandard2.0` 讓 .NET Framework 4.6.1+、.NET Core 2.0+ 與 Mono / Xamarin / Unity 都進入支援範圍。
- **xUnit 測試專案**(`Ozakboy.Mail.Tests`),離線涵蓋公開契約:設定驗證、訊息組裝、收件人與副本對應、HTML 與純文字內文切換、附件略過規則、類型退回機制、附件串流釋放,以及診斷例外的格式。

### 功能優化

- **465 埠可以用了。** `System.Net.Mail.SmtpClient` 只支援 STARTTLS,所以走隱含 SSL 的 465 埠一定失敗。MailKit 以 `SecureSocketOptions.Auto` 連線,465 / 587 / 25 會自動判斷正確的加密模式。
- **設定完全缺漏時不再是 `NullReferenceException`。** 組態綁不到任何東西時,`SendMail` / `SendMailAsync` 現在一樣擲 `InvalidOperationException("SMTP 設定未正確配置")`,與「缺少 SmtpMailConfig 區段」的行為一致。
- **附件類型空白或無法解析時**退回 `application/octet-stream`,不會因為類型填錯就整封寄不出去。
- **附件未填檔名仍可寄送**,與 1.0.x 的 `System.Net.Mail.Attachment` 行為一致。
- **`UserName` 留空時跳過 SMTP 認證**,讓允許免認證投遞的內部轉發主機可以直接使用。

### 技術改進

- 傳輸核心抽出為 `Ozakboy.Mail.Core.MailTransport`(`internal`)。同步與非同步共用同一套訊息組裝邏輯,兩者行為不可能各走各的。
- 同步路徑呼叫 MailKit 的同步 API,沒有在非同步呼叫外面包 `.Result` / `.Wait()`;函式庫內所有 `await` 一律 `ConfigureAwait(false)`。
- 導入可重現建置(Deterministic)、SourceLink、內嵌未追蹤原始碼,並產出 `.snupkg` 符號套件。
- 分析器提升至最新分析等級並開啟 `EnforceCodeStyleInBuild`;五個目標框架全數零警告建置。
- `Microsoft.Extensions.Configuration.Abstractions` 6.0.0 → 8.0.0、`Microsoft.Extensions.Configuration.Binder` 6.0.0 → 8.0.2。
- 新增相依套件:`MailKit` 4.17.0。
- Repo 整理:建置產物、`.vs/`、`*.user` 移出版控;更新紀錄改為雙語的 `docs/{en,zh-TW}/changelog.md`。

---

## [1.0.2] - 2025-12-24

### 問題修正
- 修正副本收件者 (CC) 錯誤使用 `Bcc`(密件副本)的問題,現在正確使用 `MailMessage.CC`。
- 修正 `VMailSettings` 和 `VSmtpMailConfig` 類別的存取修飾詞從 `internal` 改為 `public`,解決設定綁定失敗的問題。
- 新增 SMTP 設定的 null 檢查,當設定未正確配置時會拋出 `InvalidOperationException`。
- 新增附件 FileStream 的 null 檢查,避免 null 參考異常。

### 功能優化
- 移除所有 C# nullable 警告。
- 為所有 ViewModel 屬性添加預設值。
- 更新 Gmail SMTP 設定範例,使用正確的 Port 587。

### 文件
- 更新 README.md,包含更清楚的設定說明和 Gmail 專用設定範例。
- 新增 CHANGELOG.md 記錄版本變更。

---

## [1.0.1]

先前版本。

---

## [1.0.0]

首次發布。
