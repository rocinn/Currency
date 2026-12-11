# Currency

免费公开发布的桌面汇率换算工具。维护一个币种列表，在任意一行输入金额，该行成为基准，其余行实时换算。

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
应用从用户设备直连，不含遥测。详见随包的 `README.txt` 与 `THIRD-PARTY-NOTICES.txt`。

## 许可证

MIT，见 [LICENSE](LICENSE)。
