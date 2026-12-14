# Currency 项目规则

> 项目级规则，适用于本仓库（D:\self_programs\Currency）内的所有 DSH 会话。

## 构建验证

- 本目录代码每次修改完成后，必须重新生成 **Debug** 与 **Release** 两种配置，且两者都编译通过才算本次修改完成：
  - Debug：`dotnet build Currency.slnx`
  - Release：`dotnet build Currency.slnx -c Release`
- 任一配置构建失败时，先修复构建错误再继续，不得只验证其中一种配置就报告完成。
