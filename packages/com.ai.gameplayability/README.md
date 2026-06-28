# AI Gameplay Ability（Unity 版能力系统）

参考 UE GameplayAbilitySystem (GAS) 的 Unity 异化版能力系统。统一表达：技能、被动、Buff、装备、词缀、天赋、伤害结算、扣血、朝向、召唤、打击感。

## 模块组成

- `AttributeSet` / `Attribute` / `Modifier`：可被修改的属性容器
- `GameplayAbility`：可激活的能力（主动/被动/触发）
- `GameplayEffect`：一次效果应用（数值修改 + Tag 增删 + 计时）
- `GameplayCue`：表现层信号（震动+特效+音效+语音+镜头+林克时间）
- `AbilitySystem`：挂在 Unit 上的能力容器

## 异化点

- 不做 PredictionKey / Replication（单机回合制）
- 不做 Tick（按回合数推进）
- ModifierMagnitude 用接口，不做 UE 字符串解析
- 纯 C#，**不依赖 UnityEngine**，可被 batchmode/headless 跑测

## 依赖

- `AI.GameplayTags.Runtime`（标签系统）

## 架构文档

详见 `Docs/Technical/Framework/AbilitySystem.md`（v0.2）。
