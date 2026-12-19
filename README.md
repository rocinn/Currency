# Currency

免费公开发布的桌面汇率换算工具。维护一个币种列表，在任意一行输入金额，该行成为基准，其余行实时换算。

[![官网](https://img.shields.io/badge/官网-在线-0F6CBD)](https://currency.ok.kimi.link)

- 官网：https://currency.ok.kimi.link
- 设计文档：`docs/superpowers/specs/2026-12-10-Currency桌面版v1-design.md`
- 实现计划：`docs/superpowers/plans/2026-12-10-Currency桌面版v1.md`

## 开发

需要 .NET SDK 10.0.303（见 `global.json`）。

```bash
dotnet build Currency.slnx          # 构建，警告视为错误
dotnet test Currency.slnx           # 全部测试
dotnet run --project src/Currency.Desktop
```

## 发布

```bash
pwsh -File build/publish-win-x64.ps1
```

产物是 `artifacts/Currency-win-x64-<版本号>.zip`，自包含，用户无需安装 .NET。

### 微软商店 MSIX 包

```bash
pwsh -File build/publish-win-x64.ps1 -SkipZip
pwsh -File build/pack-msix.ps1 -Version 1.0.0 -InputDir artifacts/Currency-win-x64-1.0.0 `
    -IdentityName <Partner Center 分配的包标识名> -Publisher <CN=... 的发布者 ID>
```

产物是 `artifacts/store/win-x64/*.msixupload`，直接上传 Partner Center。商店包身份的默认值写在 workflow 里（Partner Center 分配的公开标识，可用同名仓库 Variables `MSIX_IDENTITY_NAME` / `MSIX_PUBLISHER` 覆盖）。本机打包需要 Windows SDK 的 makeappx。打 tag 的 CI 会同时发布安装器与 MSIX。

## 结构

| 工程 | 职责 |
|---|---|
| `src/Currency.Core` | 领域模型、币种目录、换算、汇率提供者、状态读写。不依赖任何界面框架 |
| `src/Currency.Presentation` | ViewModel、服务、本地化、组装 |
| `src/Currency.UI` | 共享视图与 Semi、Ursa 主题 |
| `src/Currency.Desktop` | Windows 桌面宿主 |
| `tools/Currency.CatalogGen` | 把 `data/currencies.csv` 生成 C# 数据文件 |

## 改币种数据

编辑 `data/currencies.csv`，然后：

```bash
dotnet run --project tools/Currency.CatalogGen -- data/currencies.csv src/Currency.Core/Currencies/CurrencyCatalogData.g.cs
dotnet test tests/Currency.Core.Tests
```

## 汇率数据

主来源是 ExchangeRate-API 开放接口（要求署名，禁止再分发），备用来源是 currency-api。
应用从用户设备直连，不含遥测。隐私政策见 [PRIVACY.md](PRIVACY.md)，发布包内附纯文本版 `PRIVACY.txt`。其余说明详见随包的 `README.txt` 与 `THIRD-PARTY-NOTICES.txt`。

## 开源项目致谢

感谢以下开源项目及其贡献者：

| 项目 | 用途 | 许可证 |
|---|---|---|
| [Avalonia](https://github.com/AvaloniaUI/Avalonia) | 跨平台 .NET UI 框架（含 Inter 字体、无头测试支持） | MIT |
| [Semi.Avalonia](https://github.com/irihitech/Semi.Avalonia) | Avalonia 的 Semi Design 主题 | MIT |
| [Ursa](https://github.com/irihitech/Ursa.Avalonia) | Avalonia 控件库（Irihi.Ursa） | MIT |
| [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) | MVVM 源生成器与工具包 | MIT |
| [.NET](https://github.com/dotnet/runtime) | 运行时（自包含发布时随包分发） | MIT |
| [xUnit.net v3](https://github.com/xunit/xunit) | 单元测试框架 | Apache-2.0 |

数据与汇率来源：

- 汇率：[ExchangeRate-API](https://www.exchangerate-api.com)（主来源）、[currency-api](https://github.com/fawazahmed0/exchange-api)（备用，CC0 1.0）。
- 币种：[Unicode CLDR](https://cldr.unicode.org)（币种中英文名称，Unicode License v3）、[维基百科「货币符号」](https://zh.wikipedia.org/wiki/货币符号)（币种符号，CC BY-SA 4.0）。

完整第三方组件声明见 `build/THIRD-PARTY-NOTICES.txt`。

## 许可证

MIT，见 [LICENSE](LICENSE)。
