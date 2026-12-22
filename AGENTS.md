## C# 字段命名

本仓库的框架、示例和测试代码统一遵循以下规则。

- 公共字段使用 PascalCase，例如 `Level`。
- 私有字段统一使用 `_camelCase`，包括 `static`、`readonly` 和 `static readonly` 字段，例如 `_storage`、`_directory`、`_cache`。
