Currency 桌面版（Windows x64）
==============================

用法
----
1. 解压到任意目录，双击 Currency.exe。不需要安装 .NET。
2. 在任意一行的金额框里输入，该行成为基准，其余币种实时换算。
3. 「添加币种」或 Ctrl+F：按代码、中文名、英文名或拼音搜索，Enter 添加，Esc 关闭。
4. 行尾的「⋯」按钮或右键：上移、下移、移除。
5. 刷新按钮或 F5：获取最新汇率。启动时只在数据方有更新时才自动刷新。
6. 币种列表、顺序、基准和金额自动保存在 %APPDATA%\Currency\state.json。

关于 SmartScreen 的提示
------------------------
本程序没有数字签名。首次运行时 Windows 可能提示「Windows 已保护你的电脑」。
点「更多信息」，再点「仍要运行」。这只是因为发布者未知，不代表程序有问题。

汇率数据
--------
汇率是国际中间价，由 ExchangeRate-API 开放接口每天更新一次，仅供参考。
数据来源：Rates By Exchange Rate API（https://www.exchangerate-api.com）
主来源不可用时自动切换到 currency-api（https://github.com/fawazahmed0/exchange-api）。
应用只从你的设备直接访问上述接口，不含任何遥测，也不收集个人数据。
状态栏显示汇率的数据更新时间，超过 24 小时会提示「数据可能已过期」。
完整的中英双语隐私政策见随包的 PRIVACY.txt。

遇到问题
--------
日志在 %APPDATA%\Currency\logs\。状态文件损坏时会被改名为 state.json.bak 并恢复默认。
第三方组件的许可见 THIRD-PARTY-NOTICES.txt。
