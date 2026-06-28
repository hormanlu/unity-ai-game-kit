# Unity Package 架构与作用域说明

> 版本：v0.1
> 日期：2026-05-17
> 适用工程：`Game/UnityProject/`
> 结论：基础框架采用“核心生命周期内核 + 原子能力包 + Framework 组合层 + 业务层”的结构。原子包只做单一能力，`com.ai.framework` 负责跨原子能力组合、子系统门面和业务友好 API；`com.ai.core` 只在需要一键安装时作为空壳聚合包，不承载实现。

## 1. 设计目标

本说明用于约束后续所有 `com.ai.*` Unity Package 的设计、依赖和职责边界。

目标：

- 让每个 package 都有清晰作用域，避免“大杂烩基础包”。
- 让原子能力可以被其他 Unity 项目单独复用。
- 让业务层获得简单、稳定、组合好的使用接口。
- 避免 package 之间循环依赖。
- 明确什么时候进入 `com.ai.framework`，什么时候需要规划 `com.ai.core.common` 或空壳 `com.ai.core`。

非目标：

- 不把当前游戏的战斗、棋盘、技能、Buff 具体规则塞进基础包。
- 不为了“看起来统一”提前抽象没有真实复用需求的公共类型。
- 不把 `com.ai.core.subsystem` 扩成大而全的底层 core。

## 2. 分层原则

推荐四层：

```text
Layer 0: com.ai.core.subsystem
  最底层 Unity 子系统生命周期内核。

Layer 1: Atomic Packages
  com.ai.assets
  com.ai.event
  com.ai.gameplaytags
  com.ai.affix
  com.ai.ui
  com.ai.statemachine
  com.ai.debugtools

Layer 2: com.ai.framework
  原子能力组合层，提供跨包桥接、默认子系统和业务友好 API。

Layer 3: AI.ProjectUnity.Runtime / AI.Runtime
  当前项目业务层，承载《滑阵三国》的玩法实现。
```

依赖只能向下或同层单向：

```text
AI.Runtime
  -> com.ai.framework
  -> atomic packages
  -> com.ai.core.subsystem
```

原子包不能依赖 `com.ai.framework`，也不能依赖 `AI.Runtime`。

## 3. Package 分类

| 类型 | 定义 | 可以做 | 不可以做 |
|---|---|---|---|
| 核心生命周期内核 | 提供 Unity 运行时系统的生命周期、发现、依赖、Tick | 子系统基类、Host、依赖排序、内部 Component Bus | Event、Tag、UI、状态机、业务规则 |
| 原子能力包 | 单一基础能力，可独立安装和测试 | EventBus、Tag Registry、UI 栈、状态机核心 | 跨多个原子能力的默认组合、业务门面 |
| Framework 组合层 | 组合多个原子包，面向业务提供更高层 API | Tag 变化发 Event、默认子系统、统一门面 | 原子核心类型、具体游戏玩法 |
| 空壳聚合包 | 只声明 dependencies，方便新项目一键安装 | `package.json` dependencies | Runtime 实现代码 |
| 业务层 | 当前游戏真实玩法 | Battle、Board、Skill、Buff、关卡、业务 UI | 被基础包引用 |

## 4. 命名约定

Package 命名：

- `com.ai.core.subsystem`：已有底层生命周期内核，保留命名。
- `com.ai.assets`：资源加载原子包，默认后端接 Addressables，但上层只依赖资源抽象。
- `com.ai.event`：事件原子包。
- `com.ai.gameplaytags`：Gameplay Tag 原子包。
- `com.ai.affix`：词缀原子包，只承载词缀定义、来源聚合、抽样、掉落策略、叠层和编译协议，不依赖 GAS 或业务系统。
- `com.ai.framework`：组合框架包。
- `com.ai.ui`：UI 原子包。
- `com.ai.statemachine`：状态机原子包。
- `com.ai.debugtools`：调试工具包。
- `com.ai.core.common`：公共基础类型包，仅在多个原子包重复需要时创建。
- `com.ai.core`：空壳聚合包，仅在需要一键安装基础套件时创建。

程序集命名：

- 原子 Runtime：`AI.Event.Runtime`、`AI.GameplayTags.Runtime`、`AI.Affix.Runtime`。
- 原子 Subsystem Bridge：仅当 bridge 仍属于原子能力自身时使用，例如 `AI.Event.Subsystem.Runtime`。
- Framework：`AI.Framework.Runtime`。
- Tests：`AI.Event.Tests`、`AI.GameplayTags.Tests`、`AI.Affix.Tests`、`AI.Framework.Tests`。

命名空间：

- 原子能力：`AI.Assets`、`AI.Event`、`AI.GameplayTags`、`AI.Affix`、`AI.UI`。
- Framework 组合：`AI.Framework.*`，例如 `AI.Framework.GameplayTags`。
- 业务层：`AI.Runtime.*`。

## 5. 依赖规则

强制规则：

- `com.ai.core.subsystem` 不依赖任何其他 `com.ai.*` 包。
- 原子包不依赖 `com.ai.framework`。
- 原子包不依赖 `AI.Runtime`。
- `com.ai.gameplaytags` 不依赖 `com.ai.event` 或 `com.ai.core.subsystem`。
- `com.ai.affix` 只能依赖 `com.ai.gameplaytags`；不得依赖 `com.ai.gameplayability`、Battle、装备、天赋、存档或项目表。
- `com.ai.gameplayability` 可以依赖 `com.ai.affix`，但只允许提供 Affix → GAS 的编译桥，不反向拥有词缀生态。
- `com.ai.event` 不依赖 `com.ai.gameplaytags`、`com.ai.ui`、`com.ai.statemachine`。
- `com.ai.assets` 不依赖 UI、Event、GameplayTags、Framework 或业务层。
- `com.ai.ui` 不依赖 `com.ai.framework` 或 `AI.Runtime`。
- 跨原子能力组合进入 `com.ai.framework`。
- 业务层优先依赖 `com.ai.framework`，必要时可直接依赖原子包。

允许规则：

- 原子包可以依赖 `com.ai.core.subsystem`，前提是该 package 本身就是 Unity 子系统能力，例如 `com.ai.event` 的 `AIEventSystem` bridge。
- `com.ai.framework` 可以依赖多个原子包和 `com.ai.core.subsystem`。
- `com.ai.debugtools` 可以依赖多个原子包的只读 Debug Snapshot。
- 业务层可以同时依赖 Framework 和必要原子包，但不得被它们反向引用。

预警信号：

- 两个原子包互相需要对方类型。
- 某个原子包为了发布事件而依赖 Event，但这不是该能力成立的必要条件。
- 某个原子包开始提供业务门面或默认跨包流程。
- 某个类型在两个以上原子包中被复制。
- `AI.ProjectUnity.Runtime.asmdef` 引用越来越多，且业务代码需要手动拼装大量底层对象。

## 6. 当前 Package 作用域

### 6.1 `com.ai.core.subsystem`

定位：

- Unity 子系统生命周期内核。
- 为所有运行时系统提供一致的初始化、关闭、Tick 和依赖排序。

当前程序集：

- `AI.Core.Subsystem.Runtime`

包含：

- `AISubsystemBase`
- `AIGameInstanceSubsystem`
- `AIWorldSubsystem`
- `AIFeatureSubsystem`
- `AISubsystemManager`
- `AISubsystemHost`
- `AISubsystemDependencyAttribute`
- `AISubsystemMessageBus`
- `AIComponentBase`

可以做：

- 子系统发现与注册。
- 子系统作用域区分。
- 子系统优先级、阶段和依赖排序。
- 子系统内部 Component Bus。
- 子系统生命周期诊断基础数据。

不可以做：

- 全局事件总线。
- Gameplay Tag Registry。
- UI 路由。
- 状态机核心。
- Framework 门面。
- 具体游戏业务。

依赖：

- 无。

设计说明：

- 这是所有 Unity runtime subsystem 的底座，不应被上层能力污染。
- 内部 `AISubsystemMessageBus` 只用于单个 subsystem 内部组件通信，不替代跨系统 `AIEventSystem`。
- 未来如果需要公共基础类型，不直接塞进该包，先评估 `com.ai.core.common`。

### 6.2 `com.ai.event`

定位：

- 事件原子包，提供类型安全、低 GC 的跨系统事件能力。

当前程序集：

- `AI.Event.Runtime`
- `AI.Event.Subsystem.Runtime`

包含：

- `AIEventBus`
- `IAIEventBus`
- `AIEventHandler<TEvent>`
- `AIEventSubscription`
- `AIEventBusDebugSnapshot`
- `AIEventSystem`

可以做：

- 类型安全订阅/发布。
- `in TEvent` 结构体事件。
- 队列事件和 `FlushQueued()`。
- 订阅句柄 `Dispose()`。
- 事件总线 Debug Snapshot。
- 通过 `AIEventSystem` 接入子系统生命周期。

不可以做：

- 理解 Gameplay Tag、UI、状态机或业务含义。
- 承载 `GameplayTagAddedEvent` 这类跨包组合事件定义。
- 通过事件强行替代 Command 或明确 API。
- 在发布热路径使用 `DynamicInvoke()`、反射、装箱、LINQ 或快照数组。

依赖：

- Package：`com.ai.core.subsystem`
- Runtime Core：不依赖 UnityEngine 和业务代码。
- Subsystem Bridge：依赖 `AI.Core.Subsystem.Runtime`。

设计说明：

- `AI.Event.Runtime` 是纯事件核心。
- `AI.Event.Subsystem.Runtime` 是 Unity 子系统桥接。
- Event 只表达“已发生事实”，不承载请求/命令语义。
- 当前 package 级依赖 `com.ai.core.subsystem` 是因为同包包含 Subsystem Bridge；这不改变 `AI.Event.Runtime` 的原子核心定位。
- 若未来需要纯 EventBus 独立安装，优先拆 `com.ai.event` / `com.ai.event.subsystem`，或把 Subsystem Bridge 移入 `com.ai.framework`。

### 6.3 `com.ai.gameplaytags`

定位：

- Gameplay Tag 原子包，提供层级标签、注册表、容器和查询。

当前程序集：

- `AI.GameplayTags.Runtime`

包含：

- `AIGameplayTag`
- `AIGameplayTagDefinition`
- `AIGameplayTagRegistry`
- `AIGameplayTagContainer`
- `AIGameplayTagQuery`
- `AIGameplayTagDefaults`
- `AIGameplayTagRegistryDebugSnapshot`

可以做：

- 注册点分隔层级标签。
- 自动创建父标签。
- 使用 `int Id` 做运行时比较。
- 支持精确匹配和父级匹配。
- 支持 `All` / `Any` / `None` 基础 Query。
- 提供默认 MVP 标签集。
- 提供注册表 Debug Snapshot。

不可以做：

- 依赖 `com.ai.event`。
- 依赖 `com.ai.core.subsystem`。
- 发布全局事件。
- 管理 Unity 子系统生命周期。
- 承载 owner tag 的业务门面。
- 承载 UI、技能、Buff 的具体规则。

依赖：

- 无。

设计说明：

- 该包对齐 UE Gameplay Tags 的核心思想，但保持更轻。
- UE 的 GameplayTags 本体不依赖外部事件系统；标签变化通知主要在 GAS/AbilitySystem 层。因此本项目也保持 Tag Core 纯净。
- `HasTag(tag, registry)` 表示层级匹配；`HasTagExact(tag)` 表示精确匹配。
- 后续静态声明、动态声明来源管理、递归 Query 和 Registry Freeze 仍属于该原子包。

### 6.4 `com.ai.affix`

定位：

- 词缀原子包，表达“可构筑、可随机、可叠加、可解释”的变化层。
- 独立于 GAS、Battle、装备、天赋、存档和项目数据表。

当前程序集：

- `AI.Affix.Runtime`
- `AI.Affix.Tests`

包含：

- `AffixDef` / `AffixEffect`
- `AffixAttributeId` / `AffixModifierOp`
- `AffixDefRegistry`
- `IAffixSource` / `AffixSourceContext` / `AffixSourceAggregator`
- `AffixSampler` / `AffixPoolSampler` / `AffixDropPolicy`
- `AffixBuffMutator`
- `IAffixCompiler<TOutput>` / `AffixCompileContext`

可以做：

- 定义词缀静态模型、scope/category/kind/state、品质、互斥、等级区间、反向词缀。
- 合并 hero_base、equipment、talent、quality、event 等来源贡献的 affix id。
- 做确定性加权抽样、掉落品质、互斥过滤和 Buff/Debuff 叠层。
- 定义跨系统编译协议，让 GAS、BattleRule、Ability、Loot 等系统各自实现输出。

不可以做：

- 直接引用 `AI.GameplayAbility.Runtime`、Battle、装备、天赋、存档或项目表。
- 直接修改战斗数值或执行业务逻辑。
- 把装备、天赋、任务、剧情、商店等领域对象吞成词缀本身。
- 用兼容层吞掉缺定义、空 id、重复 id、坏 tag 或 source 异常。

依赖：

- `com.ai.gameplaytags`

设计说明：

- 词缀是变化层，不是全游戏唯一设计语言。
- `AffixAttributeId` 是词缀层属性槽，GAS bridge 才映射到 `AttributeId`。
- `AffixToGameplayEffectConverter` 属于 `com.ai.gameplayability`，不是 `com.ai.affix`。
- 后续装备、天赋、品质、敌人、章节都应保留各自真源，只通过 `IAffixSource` 贡献词缀。

### 6.5 `com.ai.framework`

定位：

- 组合框架包，依赖多个原子包，为业务层提供默认组合、子系统门面和跨包事件桥接。

当前程序集：

- `AI.Framework.Runtime`

当前包含：

- `AI.Framework.GameplayTags.AIGameplayTagSystem`
- `AI.Framework.GameplayTags.GameplayTagAddedEvent`
- `AI.Framework.GameplayTags.GameplayTagRemovedEvent`
- `AI.Framework.UI.UIScreenAttribute`
- `AI.Framework.UI.ScreenBase<TPanel>`
- `AI.Framework.UI.PanelBase`
- `AI.Framework.UI.SubPanelBase`
- `AI.Framework.UI.SubScreenBase<TPanel>`
- `AI.Framework.UI.UIScreenRuntime`
- `AI.Framework.UI.IUIScreenFactory`

可以做：

- 组合 `GameplayTags + Event + Core.Subsystem`。
- 注册默认标签集。
- 管理 owner tag container。
- 在 owner tag 添加/移除成功后发布事件。
- 组合 UI/Assets/Event/Tags/Core.Subsystem，提供 `ScreenBase<TPanel>`、`PanelBase` 和页面生命周期模板。
- 承担 UI 页面打开/关闭事件桥接、资源服务注入、业务侧 `AIUISystem` 可复用 runtime。
- 提供面向业务层的 subsystem 门面。

不可以做：

- 定义 `AIGameplayTag`、`AIEventBus` 等原子核心类型。
- 定义 Addressables 具体加载细节。
- 承载业务 `AIUISystem` 和具体业务页面。
- 承载具体游戏 Battle、Skill、Buff 规则。
- 反向要求原子包依赖 Framework。
- 成为所有逻辑都塞进去的上帝包。

依赖：

- `com.ai.core.subsystem`
- `com.ai.assets`
- `com.ai.event`
- `com.ai.gameplaytags`
- `com.ai.ui`

设计说明：

- `com.ai.framework` 是上层组合，不是底层 core。
- 当某个能力需要两个以上原子包协作，优先考虑进入 Framework。
- 当业务层反复手动拼装多个原子包对象，应考虑在 Framework 增加门面。
- Framework 只沉淀通用组合，不沉淀当前游戏的具体玩法。
- UI 中可复用的 `ScreenBase<TPanel>` / `PanelBase` 属于 Framework 组合层，因为它们聚合资源、事件、生命周期和业务友好 API；业务 `AIUISystem` 仍属于 `AI.Runtime`。

准入条件：

- 至少组合两个原子包，或组合一个原子包与 `com.ai.core.subsystem` 生命周期。
- 能为业务层减少重复拼装代码。
- 能被当前项目外的 Unity 项目复用。
- API 表达的是通用流程，不包含《滑阵三国》专属规则。

退出条件：

- 只服务某一个具体玩法系统，应回到 `AI.Runtime`。
- 只服务某一个原子能力内部，应回到该原子包。
- 只是为了减少业务引用数量，但没有真实组合逻辑，不应进入 Framework。
- 需要长期维护大量游戏配置和关卡逻辑，不能进入 Framework。

### 6.6 `AI.ProjectUnity.Runtime`

定位：

- 当前 Unity 项目业务运行时程序集。

包含：

- 当前项目系统。
- 战斗、棋盘、技能、Buff、关卡、业务 UI 等具体玩法代码。

可以做：

- 引用 Framework 和必要原子包。
- 定义业务事件、业务标签、业务状态。
- 组合基础框架完成具体玩法。
- 保存当前项目专属逻辑。

不可以做：

- 被任何 `com.ai.*` 基础包引用。
- 直接修改原子包内部状态绕过 API。
- 把可复用基础能力长期留在业务层不整理。

依赖：

- 当前已引用 `AI.Core.Subsystem.Runtime`、`AI.Assets.Runtime`、`AI.UI.Runtime`、`AI.Event.Runtime`、`AI.Event.Subsystem.Runtime`、`AI.GameplayTags.Runtime`、`AI.Framework.Runtime`。

设计说明：

- 业务层可以先孵化不稳定能力。
- 当某个业务能力被至少两个项目复用，或明显属于通用基础设施，再提取为 package。

## 7. 新增与规划中 Package 作用域

### 7.1 `com.ai.assets`

定位：

- 资源加载原子包，统一异步资源加载、缓存、句柄和释放策略。

可以做：

- `IAIAssetProvider` 资源加载抽象。
- `AIAssetHandle<T>` 资源句柄。
- `AIAssetLoadRequest<T>` 加载请求。
- Addressables 默认后端。
- 加载失败诊断。
- 缓存和引用计数策略。

不可以做：

- UI 页面生命周期。
- Event 事件发布。
- Gameplay Tag 逻辑。
- 业务资源规则。
- 具体页面 Prefab 配置。

依赖建议：

- Runtime Core 尽量无 `com.ai.*` 依赖。
- Addressables 后端可依赖 Unity Addressables package。
- 不依赖 `com.ai.ui`、`com.ai.framework` 或 `AI.Runtime`。

Framework 集成：

- Framework 通过 `IAIAssetProvider` 为 `ScreenBase<TPanel>` 提供资源异步加载。
- 业务层不直接持有 Addressables handle。
- 资源释放由 Framework 或业务系统生命周期统一驱动。
- 当前项目通过业务侧 `AIResSystem` 持有 `IAIAssetProvider`，再由 `AIUISystem` 注入 `UIScreenRuntime`。
- Framework 不引用 `AIResSystem`，避免 package 依赖业务层。

### 7.2 `com.ai.ui`

定位：

- UI 原子包，提供 UI 层级、页面状态、栈模型、注册表数据和 Debug Snapshot 基础结构。

可以做：

- 页面 ID、页面参数、页面类型。
- 页面/弹窗栈的纯数据模型。
- 页面栈和弹窗栈。
- Canvas 层级抽象。
- UI 缓存策略枚举。
- UI 注册表数据结构。
- UI Debug Snapshot。

不可以做：

- `ScreenBase<TPanel>`。
- `PanelBase`。
- 业务 `AIUISystem`。
- 具体 BattleScreen 表现。
- 具体 Prefab 资源。
- 具体战斗 HUD 规则。
- 依赖 `AI.Runtime`。

依赖建议：

- 尽量保持纯 UI 原子模型。
- 不依赖 `com.ai.event`。
- 不依赖 `com.ai.gameplaytags`。
- 不依赖 `com.ai.framework`。

Framework 集成：

- `ScreenBase<TPanel>`、`PanelBase`、`SubPanelBase` 放入 `com.ai.framework`。
- 默认 UI runtime 组合。
- UI 打开/关闭事件桥接。
- UI Tag 和 Event 的组合门面。

### 7.3 `com.ai.statemachine`

定位：

- 状态机原子包，提供状态、转换、转换表和历史记录。

可以做：

- 状态注册。
- 转换校验。
- 进入/退出回调。
- 转换历史。
- 状态机 Debug Snapshot。

不可以做：

- 具体 GameFlow/BattleFlow。
- 依赖 UI 或业务系统。
- 通过 Event 强制驱动状态切换。

依赖建议：

- Runtime Core 尽量无依赖。
- 如需发布状态切换事件，优先放到 Framework 或单独 bridge。

Framework 集成：

- GameFlow/BattleFlow 默认组合可以在业务层先孵化，稳定后再沉淀。
- 状态切换完成后可由 Framework 桥接为 Event。

### 7.4 `com.ai.debugtools`

定位：

- 调试工具包，提供统一 Editor Window 和运行时 Snapshot 展示。

可以做：

- Subsystem 列表。
- Event 订阅和队列快照。
- Gameplay Tag 注册表和 owner tags 快照。
- UI 栈快照。
- StateMachine 当前状态和历史。

不可以做：

- 改变业务状态的运行时逻辑。
- 成为业务功能入口。
- 让原子包反向依赖 DebugTools。

依赖建议：

- 可以依赖多个原子包的只读 Snapshot。
- 如果多个包需要统一 snapshot 接口，再评估 `com.ai.core.common`。

## 8. `com.ai.core.common` 与 `com.ai.core`

### 8.1 `com.ai.core.common`

定位：

- 多个原子包共同需要的基础类型包。

创建条件：

- 两个或以上原子包重复需要同一个值对象、句柄、结果类型或接口。
- 不抽会导致复制粘贴、循环依赖或依赖倒置困难。
- 类型足够稳定，不带具体系统语义。

候选类型：

- `AIResult`
- `AIHandle`
- `AIStringId`
- `IAIDebugSnapshotProvider`
- 轻量不可变数组/集合辅助类型

禁止：

- 放 EventBus。
- 放 GameplayTag。
- 放 UI Page。
- 放业务规则。

### 8.2 `com.ai.core`

定位：

- 空壳聚合包，只用于一键安装基础套件。

创建条件：

- 新项目需要快速安装统一基础框架。
- dependencies 已稳定。
- 不需要在其中写 Runtime 实现。

允许：

- `package.json` dependencies。
- README 和版本说明。

禁止：

- Runtime 代码。
- 业务门面。
- 具体系统实现。

## 9. 新增 Package 决策清单

新增 package 前必须回答：

- 它是原子能力、Framework 组合、DebugTools、Common，还是业务层？
- 它是否可以独立安装和测试？
- 它是否需要依赖两个以上原子包？
- 如果需要两个以上原子包，是否应该进入 `com.ai.framework`？
- 它是否引用了 `AI.Runtime`？如果是，不能作为基础包。
- 它的 API 是否服务多个项目，还是只服务《滑阵三国》当前玩法？
- 它是否引入了循环依赖风险？
- 它是否需要统一验证清单？

## 10. 查缺补漏清单

当前已知需要持续跟进：

- `com.ai.event` 当前同包包含 Runtime Core 和 Subsystem Bridge，因此 package 级依赖 `com.ai.core.subsystem`；当前可接受，若未来要求 Event Core 可完全独立安装，可再拆 `com.ai.event` / `com.ai.event.subsystem` 或把 bridge 移入 Framework。
- `com.ai.gameplaytags` 后续补静态声明、动态声明来源管理和 Registry Freeze。
- `com.ai.gameplaytags` 后续补递归组合 Query，必要时再编译为紧凑指令数组。
- `com.ai.framework` 后续随 UI/State 增加组合门面，但必须避免变成业务上帝包。
- `com.ai.ui` 开始前应先明确哪些能力属于 UI 原子包，哪些组合进入 Framework。
- `com.ai.debugtools` 开始前应确认 Event/Tag/UI/State 的 Snapshot 数据源。
- `com.ai.core.common` 暂不创建，等出现第二个以上真实公共类型需求。
- `com.ai.core` 暂不创建，等需要一键安装基础套件时作为空壳聚合包。
