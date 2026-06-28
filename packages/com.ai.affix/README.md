# AI 词缀系统

`com.ai.affix` 是独立词缀核心包，只表达“构筑变化”的通用数据与算法，不直接依赖 GAS、Battle、装备、天赋、存档或 UnityEngine。

## 边界

- `AffixDef`：词缀静态定义，包含 scope、category、kind、state、effects、权重、品质、互斥、等级区间和反向词缀。
- `AffixDefRegistry`：只读运行时注册表，重复 id、空 id 必须在启动期 fail-fast。
- `AffixSourceAggregator`：多来源聚合入口，用于 hero_base、equipment、talent、quality、event 等系统贡献 affix id。
- `AffixSampler` / `AffixPoolSampler` / `AffixDropPolicy`：确定性抽样、品质掉落和互斥规则。
- `AffixBuffMutator`：Buff/Debuff 叠层、反向抵消和时长合并。
- `IAffixCompiler<TOutput>`：跨系统编译预留入口，具体输出由 GAS、BattleRule、Ability、Loot 等执行系统实现。

## 依赖方向

- 允许：`GameplayAbility / Battle / Equipment / Talent / Save` 依赖 `AI.Affix.Runtime`。
- 禁止：`AI.Affix.Runtime` 依赖 GAS、Battle、装备、天赋、存档或项目业务表。
- `AffixAttributeId` 和 `AffixModifierOp` 是词缀层表达，GAS bridge 负责映射到 `AttributeId` / `ModifierOp`。

## 设计原则

- 词缀是变化层，不是全游戏唯一设计语言。
- 领域系统保留自己的真源，词缀只承载可构筑、可随机、可叠加、可解释的变化。
- 缺定义、空 id、重复 id、坏 tag、未知属性、source 异常都不吞掉；启动或编译阶段直接暴露。
