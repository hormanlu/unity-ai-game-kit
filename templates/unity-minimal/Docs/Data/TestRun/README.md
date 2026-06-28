# TestRun

本目录存放 JSON-first 的自动化验证请求。

## 第一版默认请求

- `Framework/testrun-package-smoke.json`：校验 TestRun 协议、Bootstrap 场景路径和视频协议探测。

## 规则

- 新增自动化 case 时优先写 JSON request。
- 业务语义和断言可以在项目 runtime/editor 代码中实现，但 request 本身应保持可读、可 review。
- 运行报告、截图、录屏和日志输出到 `Generated/Reports/TestRun/`。
