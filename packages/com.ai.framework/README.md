# AI Framework（组合框架）

`com.ai.framework` 将多个 AI 原子能力包组合为面向 subsystem 的运行时服务。

## Package 职责

- 保持原子包聚焦：`com.ai.event` 处理事件，`com.ai.gameplaytags` 处理标签。
- 提供依赖多个原子包的集成系统。
- 为项目运行时代码暴露业务友好的 subsystem API。

## 当前集成

- `AIGameplayTagSystem`：注册默认 Tag，持有每个 owner 的 Tag Container，并通过 `AIEventSystem` 发布 Tag 变化事件。

原子包不得依赖本 framework package。
