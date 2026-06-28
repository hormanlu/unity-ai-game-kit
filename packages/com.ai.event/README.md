# AI 事件系统

`com.ai.event` 为 AI Unity 项目提供可复用的跨系统事件层。

## Package 结构

- `Runtime/Core`：类型安全事件总线、订阅、队列派发和 debug snapshot。
- `Runtime/Subsystem`：接入 `com.ai.core.subsystem` 生命周期的 `AIEventSystem` 桥接层。
- `Tests/Runtime`：事件总线核心行为测试。
- `Samples~`：面向未来 package 使用方的小型样例。

## 用法

```csharp
AIEventSubscription subscription = eventSystem.Subscribe<BattleStartedEvent>(OnBattleStarted);
var eventData = new BattleStartedEvent(1001);
eventSystem.Publish(in eventData);
subscription.Dispose();
```

热路径发布使用按事件类型分离的泛型存储；在订阅稳定时，避免快照数组、LINQ、反射派发和装箱。

接入 `com.ai.core.subsystem` 时使用 `AI.Event.Subsystem.AIEventSystem`；纯 C# 测试或非 subsystem 使用方可以直接使用 `AI.Event.AIEventBus`。
