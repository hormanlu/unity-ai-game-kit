# AI TestRun 核心协议

面向项目自动化测试的 JSON-first 协议模型。

本 package 只负责通用 TestRun request / result 记录。Battle、UI 等业务套件的 step 语义和断言应保留在项目 runtime / editor 代码中。

## 协议方向

- 通用 TestRun command / result / report 使用 JSON，便于阅读和 AI 构造。
- 当业务运行时契约稳定且已经属于项目数据管线时，可以继续使用 proto。
