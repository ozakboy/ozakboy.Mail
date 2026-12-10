---
title: 更新紀錄
description: Ozakboy.Mail 的所有重要變更。
---

# 更新紀錄

所有關於 Ozakboy.Mail 套件的重要變更都記錄在此。
版號遵循[語意化版本](https://semver.org/lang/zh-TW/)。

---

## [1.3.0] - 2026-12-10

> 安全性更新:MailKit 相依由 4.17.0 升到 5.1.0。**Ozakboy.Mail 的公開 API 沒有任何變動**;之所以升 Minor,是因為你專案的相依樹會跟著改變,升級前請看下方「升級注意事項」。

### 問題修正

- **從相依樹移除有弱點的套件**:1.2.0 經 MailKit 4.17.0 → MimeKit 間接帶進 `System.Security.Cryptography.Pkcs` 8.0.1 / 10.0.0,受 CVE-2026-84008([GHSA-846f-f764-76mx](https://github.com/advisories/GHSA-846f-f764-76mx),高風險,阻斷服務)與 CVE-2026-70162([GHSA-2fmv-rv2c-59x7](https://github.com/advisories/GHSA-2fmv-rv2c-59x7),中風險,阻斷服務)影響。MailKit 5.1.0 改依賴 `MimeKit.Core`,不再用到 `System.Security.Cryptography.Pkcs` 與 BouncyCastle。

### 技術改進

- `Microsoft.SourceLink.GitHub` 10.0.300 → 10.0.303,修正 `Microsoft.Build.Tasks.Git` 的 CVE-2026-62900([GHSA-23fw-v26w-5fgq](https://github.com/advisories/GHSA-23fw-v26w-5fgq))。這個套件只在建置期使用,不會打包進 NuGet 套件。
- 範例專案 `Ozakboy.Mail.TEST`:`Microsoft.Extensions.Configuration.Json` 8.0.0 → 8.0.1,換掉有弱點的 `System.Text.Json` 8.0.0(範例專案不對外發佈)。

### 升級注意事項

- **你的專案自己也直接參考 MailKit 4.x**:請一併升到 5.1.0 以上,否則還原時會出現 NU1605(套件降級)錯誤。
- **你的專案靠 Ozakboy.Mail 間接帶進的 MimeKit 使用 S/MIME、OpenPGP、DKIM 或 BouncyCastle**:MailKit 5 不再帶進這些功能,請自行加入 `MimeKit.Cryptography`(或 `MimeKit`)套件。
- 寄信行為不變:伺服器拒收收件人時,`SendMail` / `SendMailAsync` 照樣擲出同樣的 `InvalidOperationException`。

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
