# Currency 桌面版 v1 设计

- 日期：2026-12-10
- 状态：设计共七节，已逐节确认，可据此编写实现计划
- 范围：Windows 桌面版 v1。移动端和 Web 只预留边界，不在 v1 交付。

## 1. 目标与范围

Currency 是一个免费公开发布的桌面汇率换算工具。用户维护一个币种列表，在任意一行输入金额，该行即成为基准，其余行实时换算。汇率取国际中间价，可以获取最新数据，可以搜索并添加币种。

### 1.1 v1 要做的

1. 币种列表：添加、移除、上移、下移，重启后保留。
2. 任意行输入金额即成为基准，其余行实时换算；每行同时显示对基准的汇率。
3. 搜索添加：代码、中文名、英文名、全拼、拼音首字母。
4. 获取最新汇率：启动时按需自动刷新，也可手动刷新；显示来源和更新时间，过期时提醒。
5. 中英文跟随系统，浅色和深色跟随系统。
6. 发布 Windows x64 便携版，自包含，解压即用。

### 1.2 v1 不做的

历史走势、涨跌提醒、换算历史、中行牌价、汇率来源手动切换、多窗口、托盘、剪贴板监听、自动更新、应用内语言或主题切换、窗口大小和位置记忆、单实例限制、macOS/Linux 安装包、移动端、Web。

### 1.3 验收标准

| # | 验收标准 |
|---|---|
| 1 | 有缓存时，启动到可交互不超过 2 秒，界面先用缓存汇率渲染 |
| 2 | 在任意行输入时，其余行在 50 毫秒内更新，输入中的文本不被重排，光标不跳动 |
| 3 | 添加对话框里输入 `日`、`JPY`、`yen`、`riyuan`、`ry` 都能找到日元 |
| 4 | 列表、顺序、基准币种和金额在重启后保持 |
| 5 | 刷新失败时保留旧数据并给出重试入口，不崩溃 |
| 6 | 主来源当前返回的 166 种法币都能添加和换算 |
| 7 | 浅色、深色和中英文随系统正确切换 |
| 8 | 在未装 .NET 的干净 Windows 10/11 x64 上解压即用 |
| 9 | 换算、输入解析、搜索、汇率解析、状态文件各有单元测试 |

## 2. 已核实的事实

以下数据均在 2026-12-10 从本机实测。

### 2.1 版本矩阵

| 组件 | 版本 | 包内程序集目录 |
|---|---|---|
| Avalonia、Avalonia.Desktop | 12.2.1 | `lib/net8.0`、`lib/net10.0` |
| Semi.Avalonia | 12.1.0.2 | `lib/net8.0`、`lib/net10.0` |
| Irihi.Ursa、Irihi.Ursa.Themes.Semi | 2.3.2 | `lib/net8.0`、`lib/net10.0` |
| Irihi.Avalonia.Shared | 0.5.0 | `lib/net8.0`、`lib/net10.0` |

- 六个包都没有 net11.0 构建，共同支持的最高版本是 .NET 10，所以目标框架定为 `net10.0`。
- .NET 10 和 .NET 11 的支持截止日都是 2028-11-14，选 10 不损失支持期。
- 本机已装 SDK 10.0.303，用 `global.json` 锁定。
- Semi 自述是面向 Avalonia 12.1.0 的纯主题库，不含控件，也不能和 Fluent 主题并存；它的兼容表声明对应 Avalonia `>= 12.1.0`。用在 12.2.1 上靠第 10.2 节的冒烟测试把关。

### 2.2 汇率源实测

| 源 | 结果 | 更新频率 | 条目数 |
|---|---|---|---|
| open.er-api.com | HTTP 200，1.5 秒 | 每天一次，08:02（北京时间） | 166，仅法币 |
| currency-api（pages.dev 地址） | HTTP 200，0.6 秒 | 每天一次 | 339，含加密货币和金属 |
| currency-api（jsDelivr 地址） | HTTP 404 | — | — |
| Frankfurter（欧央行参考价） | HTTP 200 | 每个工作日一次 | 29 |
| exchangerate.host（不带密钥） | 返回 HTML，不是 JSON | — | — |

前三个源都返回 `Access-Control-Allow-Origin: *`，以后做 Web 端可以直连。

### 2.3 硬约束

- ExchangeRate-API 开放接口要求署名并禁止再分发数据。应用必须从用户设备直连，界面显示「Rates By Exchange Rate API」并链接到 `https://www.exchangerate-api.com`。
- 该接口建议每 24 小时请求一次。超限返回 429，20 分钟后恢复。
- Windows 的系统字体不渲染 emoji 国旗，所以不用国旗做币种图标。
- Avalonia 12 只提供底层拖放 API，没有内置的列表拖拽排序，所以排序用菜单。

## 3. 架构

### 3.1 工程结构

```
Currency.sln
├─ src/
│  ├─ Currency.Core/            领域模型、币种目录、换算引擎、汇率提供者、存储接口
│  ├─ Currency.Presentation/    ViewModel、应用服务、本地化文案、服务组装
│  ├─ Currency.UI/              共享视图与样式（Semi + Ursa 主题）
│  └─ Currency.Desktop/         桌面宿主：启动、主窗口、文件存储、日志、致命错误提示、发布配置
├─ tests/
│  ├─ Currency.Core.Tests/
│  ├─ Currency.Presentation.Tests/
│  └─ Currency.UI.Tests/        界面冒烟测试
└─ tools/
   └─ Currency.CatalogGen/      币种目录生成器
```

依赖只允许向下：Desktop → UI → Presentation → Core。

### 3.2 依赖规则

| 规则 | 原因 |
|---|---|
| Core 没有任何 NuGet 依赖；Core 和 Presentation 不引用 Avalonia | 逻辑可以脱离界面测试，也能被移动端和 Web 宿主复用 |
| 平台差异收敛到两个接口，由宿主实现：`IAppStateStore` 读写状态，`IAppLogger` 写日志 | 文件读写留在桌面宿主，Web 以后换 localStorage 实现 |
| 弹层一律在主窗口内（Ursa `OverlayDialogHost`），不开第二个窗口 | Web 端只支持单窗口 |
| 服务用手写的组装代码 `AppServices` 连接，不用依赖注入容器 | 服务只有五六个，容器没有回报 |
| 时间一律通过 `TimeProvider` 获取 | 过期判定可以用假时钟测试 |

### 3.3 固定版本

| 包 | 版本 | 用在 |
|---|---|---|
| Avalonia | 12.2.1 | UI |
| Avalonia.Desktop | 12.2.1 | Desktop |
| Semi.Avalonia | 12.1.0.2 | UI |
| Irihi.Ursa、Irihi.Ursa.Themes.Semi | 2.3.2 | UI |
| CommunityToolkit.Mvvm | 8.4.2 | Presentation |
| xunit.v3 | 3.2.2 | 全部测试工程 |
| Avalonia.Headless.XUnit | 12.2.1 | UI.Tests |

测试框架选 xunit.v3 而不是 xUnit 2.x：`Avalonia.Headless.XUnit` 12.2.1 依赖 `xunit.v3.extensibility.core 3.2.2`，两者混用会冲突。xunit.v3 3.2.2 走 Microsoft Testing Platform，所以测试工程是 `Exe`，`global.json` 里声明 `"test": { "runner": "Microsoft.Testing.Platform" }`，`dotnet test` 才能找到测试；不需要 `xunit.runner.visualstudio` 和 `Microsoft.NET.Test.Sdk`。

### 3.4 主要类型

| 程序集 | 类型 | 职责 |
|---|---|---|
| Core | `CurrencyInfo`、`CurrencyCatalog` | 币种记录、目录、搜索 |
| Core | `RateSnapshot`、`IRateProvider`、`ExchangeRateApiProvider`、`CurrencyApiProvider` | 汇率快照与两个来源 |
| Core | `AmountParser`、`AmountFormatter`、`ConversionTable` | 输入解析、显示位数、折算系数 |
| Core | `AppState`、`StateRepository` | 状态模型与读写 |
| Core | `IAppStateStore`、`IAppLogger` | 宿主实现的两个接口 |
| Presentation | `MainViewModel`、`CurrencyRowViewModel`、`AddCurrencyViewModel` | 界面状态 |
| Presentation | `ExchangeRateService`、`AppStateService`、`Localizer` | 刷新编排、状态、文案 |
| Presentation | `AppServices` | 组装 |
| UI | `CurrencyAppBase`、`MainView`、`CurrencyRowView`、`AddCurrencyView` | 共享界面与主题 |
| Desktop | `Program`、`App`、`MainWindow`、`FileStateStore`、`FileAppLogger` | 桌面宿主 |

### 3.5 数据流

1. 启动：宿主创建 `FileStateStore` 和 `FileAppLogger`，交给 `AppServices` 组装出 `MainViewModel`。
2. `AppStateService` 读状态文件；有缓存快照就立刻渲染。
3. `ExchangeRateService` 按第 6.2 节的条件决定是否后台刷新。
4. 用户在任意行输入：行 ViewModel 解析文本，调用 `MainViewModel.SetBaseAmount`，后者换基准、重算各行显示值、保存状态。
5. 用户增删移币种或刷新汇率，都走 `MainViewModel` 的命令，结果同样落盘。

## 4. 术语

| 术语 | 含义 |
|---|---|
| 快照 | 一次成功获取的完整汇率表，外加来源和时间信息 |
| 基准行 | 当前金额由用户输入的那一行 |
| 折算系数 | 1 单位基准币能换多少行币种 |
| 数据更新时间 | 数据方生成这份汇率的时间，即快照的 `AsOfUtc` |
| 下一次更新时间 | 数据方公布的下一次更新时间，即快照的 `NextUpdateUtc` |

## 5. 核心逻辑（Currency.Core）

### 5.1 币种目录

- 字段：`Code`（三位大写字母）、`MinorUnits`（小数位，取 0、2、3、4）、`EnglishName`、`ChineseName`、`Symbol`、`Pinyin`（小写、不带声调、音节连写）、`PinyinInitials`（各音节首字母）。
- 数据源文件是仓库内人工维护的 `data/currencies.csv`。首次内容取自 ISO 4217 现行代码表的代码和小数位，中英文名称取自 CLDR，货币符号取自中文维基百科[《货币符号》](https://zh.wikipedia.org/wiki/货币符号)表（多符号取第一个，SDG/SVC/ZWG/TRY/IDR 按对应词条信息框订正；CLDR 已有 `CA$`、`HK$`、`NT$` 等消歧符号的保留），入库后不再联网更新。
- 生成器 `tools/Currency.CatalogGen` 读取 CSV，校验后生成 `src/Currency.Core/Currencies/CurrencyCatalogData.g.cs`。生成文件入库，运行时不读 CSV。
- 校验项：代码唯一且匹配 `^[A-Z]{3}$`；名称、拼音非空；拼音只含小写字母。
- 纳入规则：ISO 4217 现行流通货币。排除贵金属（XAU、XAG、XPD、XPT）、特别提款权（XDR）、记账单位和基金代码（XBA、XBB、XBC、XBD、XSU、XUA、XFO、XFU）、测试与空代码（XTS、XXX）。
- `CurrencyCatalog` 提供 `All`（按代码排序）、`TryGet(code)`、`Search(query)`。

### 5.2 搜索

- 输入去首尾空白，不区分大小写。
- 匹配范围：代码前缀；中文名或英文名包含；全拼前缀；拼音首字母前缀。
- 排序：代码完全匹配最先，其后依次是代码前缀、中文名前缀、英文名前缀、拼音前缀，最后是其余包含项。同级按代码字母序。

### 5.3 快照与换算

`RateSnapshot` 的字段：

| 字段 | 含义 |
|---|---|
| `SourceId` | `exchange-rate-api-open` 或 `currency-api` |
| `BaseCurrency` | 固定为 USD |
| `AsOfUtc` | 数据更新时间 |
| `NextUpdateUtc` | 下一次更新时间，来源没有给出时为空 |
| `EolUtc` | 来源公布的停用时间，没有时为空 |
| `FetchedUtc` | 本机获取成功的时间 |
| `Rates` | 每 1 单位 `BaseCurrency` 兑换各币种的数量，只含目录内的代码 |

- 始终拉取一张以 USD 为基准的完整汇率表。任意两种币种的比例由表内两个值相除得到，切换基准不需要重新请求。
- 全程用 `decimal`。
- 快照校验：汇率值必须大于 0；USD 必须在表内；有效条目至少 2 个。不满足的快照视为无效，等同获取失败。
- 表里出现目录外的代码，忽略。
- `ConversionTable` 在快照或基准变化时重建，为每一行算好折算系数：`factor = Rates[row] / Rates[base]`。输入时只做乘法：`行金额 = 基准金额 × factor`。

### 5.4 输入解析

按顺序执行：

1. 去首尾空白。全角数字、全角句点 `．`、全角逗号 `，`、全角负号 `－` 转半角。
2. 删除千分位用的空格（U+0020、U+00A0、U+202F）、下划线、撇号（`'`、`’`）。
3. 逗号和句点都出现：最后出现的那一个是小数点，其余删除。
4. 只出现逗号或只出现句点：该字符与当前系统文化的小数点相同就是小数点，否则删除。
5. 允许开头一个负号。
6. 用不变文化解析成 `decimal`。原始输入超过 40 个字符、解析失败或溢出，都判为无效并返回空。

例：`1,234` 在中文和英文系统下是 1234，在德文系统下是 1.234。`１２３．４５` 是 123.45。

### 5.5 显示位数

- 小数位数取「至少保留 4 位有效数字」所需的最小值，不小于币种自身的小数位，不超过 8 位。值为 0 时取币种小数位。
- 四舍五入（`MidpointRounding.AwayFromZero`），千分位和小数点符号随系统文化。
- 同一条规则用于行金额和每行的汇率。

| 实际数值 | 币种 | 显示 |
|---|---|---|
| 24.089 | JPY | 24.09 |
| 2408904.33 | JPY | 2,408,904 |
| 149.4601 | USD | 149.46 |
| 0.149512 | USD | 0.1495 |

### 5.6 基准切换

- 任意行解析成功，该行即成为基准，并记住用户输入的原始金额。
- 正在输入的行只由用户驱动，程序不回写。失焦后才按显示规则补全格式，聚焦时全选。
- 每行显示「1 基准币 = x 行币种」。
- 输入为空或无效时，其余行显示「—」。

### 5.7 增删移

- 添加：追加到列表末尾。列表原为空时，该行成为基准，金额为 1。
- 移除：不弹确认。移除的是基准行且列表还有其他行时，优先取下一行，否则取上一行作为新基准，新基准的金额取该行当前的显示值；该值无法解析时金额为 1。
- 上移、下移：与相邻行交换。首行不能上移，末行不能下移。
- 每次变化后立即保存状态。

## 6. 汇率数据

### 6.1 来源

| | 主来源 | 备用来源 |
|---|---|---|
| `SourceId` | `exchange-rate-api-open` | `currency-api` |
| 地址 | `https://open.er-api.com/v6/latest/USD` | 先 `https://latest.currency-api.pages.dev/v1/currencies/usd.json`，失败再试 `https://cdn.jsdelivr.net/npm/@fawazahmed0/currency-api@latest/v1/currencies/usd.json` |
| 时间字段 | `time_last_update_unix`、`time_next_update_unix`、`time_eol_unix` | `date`（UTC 日期），作为 `AsOfUtc` 取当天 00:00 UTC；没有下一次更新时间和停用时间 |
| 条款 | 必须署名，禁止再分发，建议每 24 小时请求一次，超限返回 429 | CC0 1.0，不要求署名，不限流 |
| 界面链接 | 「Rates By Exchange Rate API」→ `https://www.exchangerate-api.com` | 「currency-api」→ `https://github.com/fawazahmed0/exchange-api` |

备用来源的键是小写币种代码，解析时转成大写再匹配目录。两个来源的汇率值可能出现在 JSON 数字或字符串里，两种都接受。

### 6.2 刷新策略

- 启动时先读状态。有缓存快照就立刻渲染，再判断是否后台刷新；没有缓存就立刻请求。
- 自动刷新条件，满足其一即可：
  - 没有缓存快照。
  - 快照有 `NextUpdateUtc`，且当前 UTC 时间不早于它。
  - 快照没有 `NextUpdateUtc`，且距 `FetchedUtc` 已满 1 小时。
- 手动刷新的入口：工具栏按钮、F5、Ctrl+R、横幅上的「重试」。
- 刷新进行中禁用刷新入口并显示加载图标。
- 距上一次成功获取不足 10 秒时不再发请求，用 Toast 提示「已是最新数据」。
- 刷新成功但数据更新时间没变，同样提示「已是最新数据」。
- 不做定时轮询。窗口重新获得焦点、系统从睡眠恢复时都不自动刷新，需要时手动刷新。
- 每次请求超时 15 秒，请求头 `User-Agent: Currency/<版本号>`，响应体上限 2 MB。

### 6.3 主备切换

- 每次刷新先请求主来源，失败（含 429）再请求备用来源。两个都失败才算刷新失败。
- 同一时刻只用一个来源的数据，不合并。
- 主来源快照的 `EolUtc` 有值且还没到：界面提示「数据源将于某日期停用」。
- `EolUtc` 有值且已过：以后每次刷新改为先请求备用来源。
- 刷新失败后保留旧快照。

### 6.4 过期提醒与署名

- 工具栏右侧常显「更新于 某时间」。时间按系统文化的短日期加短时间格式显示。没有快照时显示「尚未获取汇率」，也不显示来源链接。
- 状态栏左侧显示当前快照来源的链接（见 6.1），右侧常显「汇率仅供参考」。
- 当前 UTC 时间比 `AsOfUtc` 晚 24 小时或更多：琥珀色横幅「数据可能已过期」。
- 没有可用快照：红色横幅「无法获取汇率」，带「重试」按钮，金额列显示「—」。此时只显示这一条横幅。
- 多条提示同时满足条件时，从上到下依次是：无法获取汇率、数据可能已过期、数据源将停用。
- 首次加载且没有缓存时，金额列显示「…」。
- 快照里没有某个币种：该行金额显示「—」，带「暂无汇率」标签。
- 状态栏显示当前快照来源的链接（见 6.1），右侧常显「汇率仅供参考」。

「更新于 某时间」放在工具栏右侧而不是状态栏：状态栏的来源署名必须完整显示，窄窗口下会被免责声明挤掉。

## 7. 持久化

- 路径：`%APPDATA%\Currency\state.json`，通过 `Environment.GetFolderPath(ApplicationData)` 取得。
- 保存内容：币种顺序、基准币种和金额、最近一次成功的快照。
- 写入：先写临时文件再替换。每次变更后立即异步保存，多次保存串行执行。窗口关闭前等待写完，最多等 2 秒。
- 文件格式示例：

```json
{
  "schemaVersion": 1,
  "currencies": ["CNY", "USD", "EUR", "JPY", "GBP", "HKD"],
  "base": { "code": "CNY", "amount": "1000" },
  "ratesCache": {
    "sourceId": "exchange-rate-api-open",
    "baseCurrency": "USD",
    "asOfUtc": "2026-12-10T00:02:32Z",
    "nextUpdateUtc": "2026-12-11T00:02:32Z",
    "eolUtc": null,
    "fetchedUtc": "2026-12-10T08:02:40Z",
    "rates": { "USD": "1", "CNY": "6.68555" }
  }
}
```

- 十进制数用字符串保存，避免任何精度歧义。
- 解析失败或 `schemaVersion` 比程序新：把原文件改名为 `state.json.bak`，恢复默认，Toast 提示一次「设置文件已损坏，已恢复默认」。
- `schemaVersion` 比程序旧：先走迁移函数再加载。
- 加载时校验：丢弃目录里没有的币种代码；基准不在列表里就取第一行；列表为空就用默认列表；快照校验不通过就丢弃快照。
- 默认列表：基准取系统地区的货币，取不到用 USD；加上 USD、EUR、JPY、GBP、HKD 去重，基准排第一，金额为 1。
- 列表为空是合法状态，此时没有基准。

## 8. 界面

### 8.1 主窗口

- 单窗口，标题 `Currency`，带应用图标。
- 默认 480×720，最小 360×520，居中，可缩放。
- 标准系统标题栏，不记忆大小和位置。

### 8.2 布局

```
┌──────────────────────────────────────────────┐
│ [+ 添加币种]                  ⟳  更新于 12/10 08:02 │ 工具栏
├──────────────────────────────────────────────┤
│ ⚠ 数据可能已过期（更新于 12/08 08:02）   [重试]   │ 横幅，仅异常时出现
├──────────────────────────────────────────────┤
│ ▌[CNY]  人民币                               │
│ ▌       1 CNY = 0.1496 USD         [ 1,000  ] │ 基准行
│ ──────────────────────────────────────────── │
│  [USD]  美元                                 │
│         1 CNY = 0.1496 USD         [ 149.58] ⋯│
│  [EUR]  欧元                                 │
│         1 CNY = 0.1375 EUR         [ 137.47] ⋯│
│  …                                           │
├──────────────────────────────────────────────┤
│ 数据来源 ExchangeRate-API · 汇率仅供参考          │ 状态栏
└──────────────────────────────────────────────┘
```

从上到下四个区域：工具栏固定在顶；横幅区仅在异常时占位；列表区可滚动；状态栏固定在底。整个主视图包在 Ursa `OverlayDialogHost` 里。

### 8.3 行

| 元素 | 做法 |
|---|---|
| 代码徽标 | Semi `Label` 的 `TagLabel` 主题，显示三位代码 |
| 币种名 | 本地化名称，较粗 |
| 汇率行 | Semi `TextBlock` 的 `Secondary` 类，显示「1 基准币 = x 行币种」 |
| 金额框 | Semi `LooklessTextBox`，右对齐，占位符「…」或「—」 |
| 更多按钮 | Ursa `IconButton`，点开菜单「上移、下移、移除」 |
| 行分隔线 | 行与行之间一条细线 |

- 基准行：左侧主题色色条加淡色背景。正在输入的行就是基准行。
- 在行上右键弹出同一个菜单。
- 菜单项在不能上移或下移时置灰。
- 「暂无汇率」用 Semi `Label` 的 `TagLabel` 主题显示在汇率行末尾。

### 8.4 工具栏与快捷键

- 工具栏左侧：添加按钮，Semi `Button` 的 `Primary` 类。
- 工具栏右侧：刷新图标按钮（Ursa `IconButton`）和「更新于」文本。
- 快捷键：

| 按键 | 动作 |
|---|---|
| Ctrl+F | 打开添加对话框 |
| F5、Ctrl+R | 刷新 |
| Esc | 关闭添加对话框 |

- 空状态：列表为空时，列表区中央显示「还没有币种」和一个添加按钮。

### 8.5 添加币种对话框

```
┌─ 添加币种 ─────────────────────────── ✕ ─┐
│ [ 搜索代码、名称或拼音                   ] │
│ ┌──────────────────────────────────────┐ │
│ │ [JPY] 日元 · Japanese Yen       已添加 │ │
│ │ [JMD] 牙买加元                        │ │
│ │ [JEP] 泽西岛镑                        │ │
│ └──────────────────────────────────────┘ │
│ ↑↓ 选择 · Enter 添加 · Esc 关闭            │
└──────────────────────────────────────────┘
```

- 用 Ursa `OverlayDialog` 的自定义内容，窗口内浮层，约 480×560。
- 打开即聚焦搜索框，输入即过滤，默认选中第一项。
- ↑↓ 选择，Enter 或单击添加，Esc 或 ✕ 关闭。
- 添加后对话框保持打开，可以连续添加。
- 已添加的币种置灰并带「已添加」标签，不可选。
- 当前快照里没有的币种置灰并带「暂无汇率」标签，不可选。没有快照时不置灰。
- 每项显示：代码徽标、本地化名称、另一种语言的名称。中文界面显示英文名，英文界面显示中文名。
- 无匹配时显示「没有匹配的币种」。
- 键盘提示显示在底部。

### 8.6 反馈

| 类型 | 载体 | 用于 |
|---|---|---|
| 错误和过期 | Ursa `Banner`，可带「重试」按钮 | 获取失败、数据过期、数据源将停用 |
| 瞬时提示 | Ursa `Toast`，3 秒后消失 | 已是最新数据、设置文件已恢复默认 |
| 进行中 | 刷新按钮显示加载图标并禁用 | 请求发出后 |

### 8.7 主题与语言

- Semi 主题加 Ursa Semi 主题，在 `CurrencyAppBase` 里用代码创建并加入 `Styles`，不引入 Fluent 主题。
- `RequestedThemeVariant` 保持 `Default`，浅色深色跟随系统。
- 系统界面语言以 `zh` 开头就用中文，否则用英文。只把 `CurrentUICulture` 和 `DefaultThreadCurrentUICulture` 设成 `zh-Hans` 或 `en`，数字和日期格式仍随系统文化。
- 两个主题的 `Locale` 按语言设为 `zh-CN` 或 `en-US`。
- 界面文案放 `Currency.Presentation/Localization/Strings.resx`（英文，默认）和 `Strings.zh-Hans.resx`，由 `Localizer` 提供强类型访问。
- 币种名称来自币种目录。

## 9. 错误处理与日志

### 9.1 错误分类

| 情况 | 处理 |
|---|---|
| 网络不通、15 秒超时、DNS 失败 | 主来源失败后试备用；都失败则保留旧数据，横幅提示并给「重试」 |
| HTTP 429 | 同上走备用来源；都失败则横幅提示「请求过于频繁，请 20 分钟后再试」 |
| HTTP 非 200、响应不是合法 JSON、超过 2 MB | 视同该来源失败 |
| `result` 不是 `success`、缺基准币种、汇率表为空或无效 | 视同该来源失败 |
| 汇率表里出现目录外的代码 | 忽略 |
| 目录里的币种在汇率表中缺失 | 该行金额显示「—」，带「暂无汇率」标签 |
| 状态文件损坏或版本比程序新 | 备份原文件，恢复默认，Toast 提示一次 |
| 状态保存失败 | 记日志，Toast 提示「设置保存失败」 |
| 未处理的异常 | 写日志，弹系统提示框告知日志位置，然后退出 |

### 9.2 日志

- 路径 `%APPDATA%\Currency\logs\app-YYYYMMDD.log`，单个不超过 1 MB，保留最近 7 个。
- 只记事件和错误：启动、汇率请求的开始、结果和耗时、状态保存失败、未处理异常。
- 不记录用户输入的金额。
- 自己写极简文件日志 `FileAppLogger`，不引入第三方日志库。
- 未观测到的任务异常只记日志，不退出。

## 10. 测试

### 10.1 单元测试（xunit.v3）

| 测试对象 | 覆盖点 |
|---|---|
| `AmountParser` | 全角、混合分隔符、文化差异、负号、溢出、无效输入 |
| `AmountFormatter` | 位数规则的表驱动用例 |
| `ConversionTable` | 往返一致性、零与负数、大额、缺汇率 |
| `CurrencyCatalog` | 代码唯一、名称非空、排除项不存在、搜索与排序 |
| 两个汇率提供者 | 录制的 JSON 样本；错误响应；429；超时；备用来源两个地址的回退 |
| `StateRepository` | 往返、损坏文件备份、版本迁移、非法代码丢弃 |
| `MainViewModel` | 编辑即基准、输入不被回写、增删移、刷新成功与失败、过期判定、自动刷新条件 |
| `AddCurrencyViewModel` | 过滤、排序、键盘选择 |

- 时间相关的测试用一个只覆盖 `GetUtcNow` 的极简假时钟，不引入额外测试包。
- 网络相关的测试用假的 `HttpMessageHandler`。

### 10.2 界面冒烟测试（Avalonia.Headless.XUnit）

- 加载 Semi 和 Ursa 主题，实例化 `MainView` 和 `AddCurrencyView`。
- 断言：不抛异常；界面上的金额框数量与 ViewModel 的行数一致。主题资源缺失这类错误在加载时就会抛出。
- 另需人工运行一次，目视检查浅色和深色两套主题下的主视图和对话框，因为样式错位不会抛异常。
- 这是 Semi 和 Ursa 在 Avalonia 12.2.1 上的兼容性验证。如果出现样式或模板错误，Avalonia 降到 12.1.6 再试一次；那是 Semi 官方测试线。

### 10.3 手工验收

- 按第 1.3 节的 9 条标准逐条走查。
- 在一台未装 .NET 的 Windows 10/11 x64 机器上验证便携版。

## 11. 构建与发布

- `global.json` 锁定 SDK 10.0.303。
- `Directory.Build.props` 统一开启可空引用类型和隐式 using，警告视为错误，集中管理版本号。
- JSON 序列化用 `System.Text.Json` 的源生成，不依赖反射。
- 发布命令：`dotnet publish src/Currency.Desktop -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=false -p:PublishTrimmed=true -p:TrimMode=full -p:PublishReadyToRun=true`。
- 开启 `TrimMode=full` 程序集裁剪以缩小体积；`Currency.*`、`Avalonia*`、`Semi.Avalonia`、`Ursa*` 在 `Currency.Desktop.csproj` 中通过 `TrimmerRootAssembly` 保护，避免运行时 XAML 资源与主题样式被误裁（详见 `docs/superpowers/specs/2026-12-16-安装包体积优化-design.md`）。
- 开启 ReadyToRun 把裁剪后的 IL 预编译成原生代码，启动时间维持在约 1.4～2 秒，满足验收标准 1 的「不超过 2 秒」。裁剪后 exe 约 82 MB。
- 原生库（Skia、HarfBuzz）随包分发，不在每次启动时解压。解压要多花 0.5～1 秒。
- 产物 `Currency-win-x64-<版本号>.zip`，由 `build/publish-win-x64.ps1` 一条命令生成，包含：
  - `Currency.exe` 和三个原生库 dll
  - `README.txt`：用法、数据来源与署名、SmartScreen 提示的处理方法
  - `THIRD-PARTY-NOTICES.txt`：Avalonia、Semi、Ursa、CLDR 的许可声明
- 调试符号（pdb）不入包，zip 约 41.4 MB（安装包 Inno Setup LZMA2 压缩后约 29.4 MB）。
- 应用图标 `Currency.ico`（8 倍超采样生成 16/20/24/32/40/48/64/128/256 九档）通过 `<ApplicationIcon>` 编译进 exe，窗口和任务栏图标在代码里从 `avares://Currency/Assets/currency.ico` 加载，让 Windows 按 DPI 选用精确尺寸。
- 不做代码签名。首次运行时 SmartScreen 会提示未知发布者，README 写明处理方法。
- 首个版本号 1.0.0。发布到 GitHub Releases 由用户操作。

## 12. 后续平台预留

实现 v1 时必须守住以下约束，保证以后加宿主工程即可适配其他平台：

1. Core 和 Presentation 不引用 Avalonia，也不直接读写文件。
2. 所有弹层都在主窗口内，不创建第二个窗口。
3. 最小窗口宽度 360，布局在窄宽度下不截断。
4. 打开外链用 `TopLevel.Launcher.LaunchUriAsync`，不直接启动进程。
5. 不用依赖注入容器，组装集中在 `AppServices`。
6. 移动端的数字键盘提示、Web 端的存储实现，留到各自的宿主工程里做。

以后新增的宿主工程：`Currency.Mobile`（iOS、Android）和 `Currency.Web`（WebAssembly）。

## 13. 决策记录

| 问题 | 决定 |
|---|---|
| 给谁用 | 免费公开发布 |
| 汇率口径 | 国际中间价 |
| 「对比」的含义 | 多币种金额互算 |
| 币种范围 | 仅法定货币 |
| 编辑模型 | 编辑哪行，哪行即基准 |
| .NET 版本 | .NET 10，三个库共同支持的最高版本 |
| Avalonia 版本 | 12.2.1，用冒烟测试把关 |
| 后续平台 | macOS/Linux、iOS/Android、Web 都要；v1 只发桌面版但代码分层 |
| 币种图标 | 币种代码徽标，不用国旗 |
| 列表排序 | 更多按钮菜单里的上移、下移 |
| 发布形态 | 便携版 zip，自包含 |
| 语言 | 中英双语，跟随系统 |
| 应用名 | Currency，命名空间 `Currency.*` |
| 架构 | 方案 B：分层多宿主，手写组装代码 |
| 备用汇率来源 | 做，主来源失败时自动切换 |
