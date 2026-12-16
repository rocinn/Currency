# 隐私政策 / Privacy Policy

- **生效日期 / Effective Date**：2026-12-16
- **最近更新 / Last Updated**：2026-12-16
- **语言 / Language**：[中文](#zh) | [English](#en)

---

<a id="zh"></a>

## 中文

### 目录

1. [概述与适用范围](#zh-1)
2. [我们不收集的信息](#zh-2)
3. [本地存储的数据](#zh-3)
4. [网络访问与第三方汇率数据源](#zh-4)
5. [外部链接](#zh-5)
6. [数据保留、安全与删除](#zh-6)
7. [用户权利](#zh-7)
8. [儿童隐私](#zh-8)
9. [政策变更](#zh-9)
10. [联系我们](#zh-10)

### 1. 概述与适用范围 <a id="zh-1"></a>

Currency（以下简称「本应用」）是由个人开发者 **rocinn**（以下简称「我们」）开发并免费公开发布的汇率换算工具。本隐私政策适用于 Currency Windows 桌面版，以及我们后续发布的官方移动端（iOS、Android）和 Web 端。

我们高度重视用户隐私。本应用的设计原则是**最小化数据收集、数据本地留存、网络请求透明**。请在使用本应用前阅读本政策，了解我们如何处理（以及不处理）你的数据。

### 2. 我们不收集的信息 <a id="zh-2"></a>

本应用**不收集任何个人身份信息**，具体包括：

- **无需账号**：不要求注册或登录，不收集姓名、电子邮箱、手机号码等个人信息。
- **无设备追踪**：不收集 IMEI、IDFA、Android ID、MAC 地址等持久设备标识符，不获取精确地理位置。
- **无系统隐私访问**：不访问通讯录、相册、麦克风、摄像头或剪贴板内容。
- **无广告与遥测**：不包含任何广告 SDK，不集成第三方统计分析、用户行为埋点或远程崩溃上报服务，也不向我们的服务器回传任何使用数据（我们也没有用于收集用户数据的服务器）。

### 3. 本地存储的数据 <a id="zh-3"></a>

为了实现币种列表记忆、金额保留和汇率离线缓存，本应用会在你的设备本地保存以下数据：

- **应用状态**：包括你添加的币种及排列顺序、当前基准币种、输入的金额，以及最近一次成功获取的汇率快照。
  - Windows 桌面版保存于 `%APPDATA%\Currency\state.json`；若文件损坏，原文件会被备份为同目录下的 `state.json.bak`。
- **本地运行日志**：仅记录应用启动、汇率请求的开始/结果/耗时、状态保存失败及未处理的异常信息。**日志不会记录你输入的金额**。Windows 桌面版保存于 `%APPDATA%\Currency\logs\app-YYYYMMDD.log`，单个文件不超过 1 MB，最多保留最近 7 个文件。
- **后续移动端与 Web 端**：仅使用操作系统应用沙盒或浏览器本地存储（如 `localStorage`、IndexedDB）保存上述偏好设置与汇率缓存，不会同步到我们的服务器。

上述数据完全存储在你的设备上，我们及任何第三方均无法通过本应用远程读取。

### 4. 网络访问与第三方汇率数据源 <a id="zh-4"></a>

本应用仅在需要更新汇率时（启动时按需自动检查，或你手动点击刷新 / 按 F5、Ctrl+R）访问网络，且只从你的设备**直接连接**以下公开的汇率数据接口：

| 角色 | 服务方 | 请求地址 |
| --- | --- | --- |
| 主来源 | ExchangeRate-API 开放接口 | `https://open.er-api.com/v6/latest/USD` |
| 备用来源 | currency-api（Cloudflare Pages） | `https://latest.currency-api.pages.dev/v1/currencies/usd.json` |
| 备用来源 | currency-api（jsDelivr CDN） | `https://cdn.jsdelivr.net/npm/@fawazahmed0/currency-api@latest/v1/currencies/usd.json` |

- **发送的内容**：HTTPS GET 请求中仅包含固定的基准币种代码（当前固定为 `USD`）以及标准请求头 `User-Agent: Currency/<版本号>`（例如 `Currency/1.0.0`）。**不会上传你输入的金额、维护的币种列表或任何个人数据**。
- **第三方服务器日志**：与访问任何 HTTPS 网站一样，上述数据服务方及其 CDN 运营商可能会在提供服务时按其自身隐私政策记录你的 IP 地址、User-Agent 及请求时间等标准网络访问日志。这不受我们控制，请参阅以下第三方的政策：
  - ExchangeRate-API：[https://www.exchangerate-api.com/privacy](https://www.exchangerate-api.com/privacy)
  - currency-api：[https://github.com/fawazahmed0/exchange-api](https://github.com/fawazahmed0/exchange-api)
  - jsDelivr：[https://www.jsdelivr.com/terms/privacy-policy](https://www.jsdelivr.com/terms/privacy-policy)
  - Cloudflare（Pages）：[https://www.cloudflare.com/privacypolicy/](https://www.cloudflare.com/privacypolicy/)

### 5. 外部链接 <a id="zh-5"></a>

本应用状态栏提供汇率数据来源的署名链接。点击此类链接会调用你的系统默认浏览器打开对应网站。第三方网站的内容与隐私实践受其自身隐私政策约束，建议你在访问时查阅。

### 6. 数据保留、安全与删除 <a id="zh-6"></a>

- **保留期限**：你的偏好设置、输入金额和汇率缓存仅保留在你的本地设备上，直至你主动清除或卸载应用。
- **删除方式**：
  - Windows 桌面版：退出 Currency 后，删除 `%APPDATA%\Currency\` 文件夹即可清除全部本地状态与日志；直接删除解压的应用目录或卸载应用亦可完全移除本软件。
  - 移动端 / Web 端：清除应用数据、卸载应用或清除浏览器站点数据即可删除全部本地记录。
- **账号注销**：由于本应用没有服务器端账号体系，因此无需也无法申请注销账号。

### 7. 用户权利 <a id="zh-7"></a>

你对自己的本地数据拥有完全的控制权，可以随时查看、修改或删除本地文件。如果你对本隐私政策或本应用的数据处理方式有任何疑问、意见或请求，欢迎通过第 10 节的方式与我们联系。

### 8. 儿童隐私 <a id="zh-8"></a>

本应用是面向一般用户的通用工具，不专门针对 13 岁以下（或所在司法管辖区规定的最低年龄以下）的儿童。由于本应用不收集任何个人信息，我们也不会有意收集儿童的个人信息。

### 9. 政策变更 <a id="zh-9"></a>

我们可能会不时更新本隐私政策。更新后的版本会发布在 GitHub 仓库 [PRIVACY.md](https://github.com/rocinn/Currency/blob/main/PRIVACY.md) 及后续发布包中，并同步修改顶部的「最近更新」日期。

如果未来版本新增系统权限、第三方 SDK 或涉及任何数据收集行为，我们会提前在本政策中说明，并在法律或应用商店规则要求时征得你的明确同意。

### 10. 联系我们 <a id="zh-10"></a>

如果你对本隐私政策有任何疑问或建议，请联系：

- **开发者**：rocinn
- **电子邮箱**：rocinn@outlook.com
- **GitHub Issues**：[https://github.com/rocinn/Currency/issues](https://github.com/rocinn/Currency/issues)

---

<a id="en"></a>

## English

### Table of Contents

1. [Overview and Scope](#en-1)
2. [Information We Do Not Collect](#en-2)
3. [Data Stored Locally](#en-3)
4. [Network Access and Third-Party Exchange Rate Providers](#en-4)
5. [External Links](#en-5)
6. [Data Retention, Security, and Deletion](#en-6)
7. [Your Rights](#en-7)
8. [Children's Privacy](#en-8)
9. [Changes to This Policy](#en-9)
10. [Contact Us](#en-10)

### 1. Overview and Scope <a id="en-1"></a>

Currency (the "App") is a free, publicly available currency conversion tool developed by the independent developer **rocinn** ("we", "us", or "our"). This Privacy Policy applies to the Currency Windows desktop application and any future official mobile (iOS, Android) and Web versions we release.

We take your privacy seriously. The App is designed around three principles: **minimal data collection, local-only data retention, and transparent network requests**. Please read this policy to understand what we do—and do not do—with your data.

### 2. Information We Do Not Collect <a id="en-2"></a>

The App **does not collect any personally identifiable information**, including:

- **No accounts**: No registration or sign-in is required. We do not collect your name, email address, phone number, or similar personal details.
- **No device tracking**: We do not collect persistent device identifiers (such as IMEI, IDFA, Android ID, or MAC address) or precise location data.
- **No access to private system data**: We do not access your contacts, photos, microphone, camera, or clipboard contents.
- **No ads or telemetry**: The App contains no advertising SDKs, third-party analytics, behavioral tracking, or remote crash-reporting services. We do not operate servers that collect usage data from you.

### 3. Data Stored Locally <a id="en-3"></a>

To remember your currency list, preserve entered amounts, and cache exchange rates for offline use, the App stores the following data locally on your device:

- **App state**: Your selected currencies and their order, the base currency, entered amounts, and the most recent valid exchange-rate snapshot.
  - On Windows, this is saved at `%APPDATA%\Currency\state.json`. If the file becomes corrupted, the original file is backed up as `state.json.bak` in the same directory.
- **Local diagnostic logs**: Only app startup events, exchange-rate request start/result/duration, state-save failures, and unhandled exceptions are logged. **Entered amounts are never logged.** On Windows, logs are stored at `%APPDATA%\Currency\logs\app-YYYYMMDD.log`, capped at 1 MB per file with at most the 7 most recent files retained.
- **Future mobile and Web versions**: Preferences and rate caches will be stored solely in the OS app sandbox or browser local storage (such as `localStorage` or IndexedDB), never synced to our servers.

All of the above data remains on your device and cannot be read remotely by us or any third party through the App.

### 4. Network Access and Third-Party Exchange Rate Providers <a id="en-4"></a>

The App connects to the internet only when fetching exchange rates (automatically checked on startup when needed, or when you manually refresh via the refresh button, F5, or Ctrl+R). Requests go **directly from your device** over HTTPS to the following public exchange-rate endpoints:

| Role | Provider | Endpoint |
| --- | --- | --- |
| Primary | ExchangeRate-API Open Endpoint | `https://open.er-api.com/v6/latest/USD` |
| Fallback | currency-api (Cloudflare Pages) | `https://latest.currency-api.pages.dev/v1/currencies/usd.json` |
| Fallback | currency-api (jsDelivr CDN) | `https://cdn.jsdelivr.net/npm/@fawazahmed0/currency-api@latest/v1/currencies/usd.json` |

- **Data sent**: Each HTTPS GET request contains only a fixed base currency code (`USD`) in the URL path and the standard header `User-Agent: Currency/<version>` (e.g., `Currency/1.0.0`). **Your entered amounts, currency list, and personal data are never transmitted.**
- **Third-party server logs**: As with any HTTPS request, these providers and their CDN operators may log standard access metadata such as your IP address, User-Agent, and request timestamp under their own privacy policies. We do not control this logging; please refer to their policies:
  - ExchangeRate-API: [https://www.exchangerate-api.com/privacy](https://www.exchangerate-api.com/privacy)
  - currency-api: [https://github.com/fawazahmed0/exchange-api](https://github.com/fawazahmed0/exchange-api)
  - jsDelivr: [https://www.jsdelivr.com/terms/privacy-policy](https://www.jsdelivr.com/terms/privacy-policy)
  - Cloudflare (Pages): [https://www.cloudflare.com/privacypolicy/](https://www.cloudflare.com/privacypolicy/)

### 5. External Links <a id="en-5"></a>

The status bar in the App includes attribution links to the exchange-rate data sources. Clicking these links opens the corresponding website in your system's default browser. Third-party websites are governed by their own privacy policies, which we encourage you to review.

### 6. Data Retention, Security, and Deletion <a id="en-6"></a>

- **Retention**: Your preferences, entered amounts, and cached rates stay on your local device until you delete them or uninstall the App.
- **How to delete**:
  - **Windows**: Quit Currency and delete the `%APPDATA%\Currency\` folder to remove all local state and logs. Deleting the extracted app folder or uninstalling the App removes the software completely.
  - **Mobile / Web**: Clear the app data, uninstall the App, or clear site data in your browser to remove all local records.
- **Account deletion**: Because the App has no server-side accounts, there is no account to delete.

### 7. Your Rights <a id="en-7"></a>

You have full control over your local data and may inspect, modify, or delete local files at any time. If you have any questions, concerns, or requests regarding this Privacy Policy or how the App handles data, please contact us using the details in Section 10.

### 8. Children's Privacy <a id="en-8"></a>

The App is a general-purpose utility intended for a general audience and is not directed at children under 13 (or the minimum age required in your jurisdiction). Because the App does not collect any personal information, we do not knowingly collect personal information from children.

### 9. Changes to This Policy <a id="en-9"></a>

We may update this Privacy Policy from time to time. The latest version will be published in the GitHub repository at [PRIVACY.md](https://github.com/rocinn/Currency/blob/main/PRIVACY.md) and included in future release packages, with the "Last Updated" date at the top revised accordingly.

If a future version introduces new system permissions, third-party SDKs, or any form of data collection, we will disclose this in advance in this policy and obtain your explicit consent where required by law or app store rules.

### 10. Contact Us <a id="en-10"></a>

If you have any questions or suggestions about this Privacy Policy, please contact:

- **Developer**: rocinn
- **Email**: rocinn@outlook.com
- **GitHub Issues**: [https://github.com/rocinn/Currency/issues](https://github.com/rocinn/Currency/issues)
