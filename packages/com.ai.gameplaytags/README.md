# AI Gameplay Tags（玩法标签）

`com.ai.gameplaytags` 为 AI Unity 项目提供层级 Gameplay Tags、Tag Container 和 Tag Query。

## Package 结构

- `Runtime/Core`：Tag 值对象、注册表、容器、查询和 debug snapshot。
- `Runtime/Definitions`：默认 MVP Tag 集合。
- `Tests/Runtime`：Tag 核心行为测试。
- `Samples~`：面向未来 package 使用方的小型样例。

## 用法

```csharp
var registry = new AIGameplayTagRegistry();
registry.RegisterDefaults(AIGameplayTagDefaults.Definitions);

AIGameplayTag faction = registry.GetRequiredTag("Faction");
AIGameplayTag shu = registry.GetRequiredTag("Faction.Shu");

var container = new AIGameplayTagContainer();
container.AddTag(shu);

bool matchesFaction = container.MatchesTag(faction, registry);
```

运行时比较使用整数 Tag ID。字符串路径只用于注册、配置和 debug 输出。

Subsystem 集成和 Tag 变化事件放在 `com.ai.framework`，确保本 package 专注于原子 Tag 能力。
