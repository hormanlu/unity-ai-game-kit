# Unity 引擎与代码最佳实践

> 适用工程：`Game/UnityProject/`
> 目标：为任意新 Unity 游戏项目建立统一工程准则，覆盖引擎使用、代码结构、代码风格、资源协作、目录规范、性能红线和插件选型边界。

## 1. 文档定位

本文件是 Unity 工程的总基线之一，需要同时回答三类问题：

- 团队写 C# 和 Unity 代码时，默认遵循什么风格。
- Unity 工程资源、`.meta`、场景、Prefab、配置和插件如何协作。
- 工程已有的子系统思想如何延续，避免把工程写散。

## 2. 工程基线

### 2.1 目录职责

Unity 工程位于 `Game/UnityProject/`，主要目录职责如下：

| 目录 | 职责 | 建议 |
|---|---|---|
| `Assets/Scripts/Runtime/` | 运行时代码 | 放游戏逻辑、系统、组件、数据结构和运行时工具 |
| `Assets/Scripts/Editor/` | 编辑器扩展 | 放仅编辑器使用的菜单、导入器、校验器和自动化工具 |
| `Assets/Scripts/Shared/` | 跨 Runtime/Editor 的共享代码 | 仅放确实需要共享的纯 C# 类型，避免变成杂物目录 |
| `Assets/Scripts/Tests/EditMode/` | 编辑器测试 | 放数据校验、纯逻辑、导入校验和工具测试 |
| `Assets/Scripts/Tests/PlayMode/` | 运行时测试 | 放场景流程、MonoBehaviour、协程、输入和表现联调测试 |
| `Assets/Res/` | 项目资源根 | 放原始/导入后的常规资产，按资源类型或业务域继续细分 |
| `Assets/Res/Prefabs/` | Prefab 真源 | 所有处理后的可实例化 Prefab 统一放这里，再按资产分类细分 |
| `Assets/Shaders/` | 项目级 Shader | 放项目自研或改造后的 Shader/ShaderGraph，不混入普通资源目录 |
| `Assets/Settings/` | Unity/渲染/运行时配置资产 | 放 RenderPipeline、VolumeProfile、项目级 ScriptableObject 设置 |
| `Assets/Resources/` | Unity `Resources` 目录 | 只放启动阶段必须直接 `Resources.Load` 的极少资源 |
| `Assets/StreamingAssets/` | 原样随包资源 | 放必须以文件形式读取的外部数据，不滥用 |
| `Assets/Plugins/` | Native 插件/DLL | 只放必要插件，并明确平台导入设置 |
| `Packages/com.ai.core.subsystem/` | 内嵌子系统内核包 | 作为工程运行时架构核心，不放具体业务玩法 |
| `ProjectSettings/` | Unity 项目设置 | 必须入库，保证团队打开工程一致 |

### 2.2 资产目录细则

资产目录遵循“原始资产按类型或业务域沉淀，处理后的 Prefab 统一收口”的原则：

| 目录 | 放置内容 | 约束 |
|---|---|---|
| `Assets/Res/Animation/` | AnimationClip、AnimatorController、Timeline 片段依赖 | 按角色、UI、战斗或业务域继续细分 |
| `Assets/Res/Audio/BGM/` | 背景音乐 | 使用可读业务名，避免临时编号直接入库 |
| `Assets/Res/Audio/SFX/` | 音效 | 可按 `UI`、`Battle`、`Unit`、`Item` 等领域细分 |
| `Assets/Res/Characters/` | 角色原始/导入资产 | 每个角色或资产包下可放 `FBX/`、`Materials/`、`Textures/`、`Animations/` |
| `Assets/Res/Environment/` | 场景环境原始/导入资产 | 地形、建筑、装饰、场景贴图按环境包或关卡域归档 |
| `Assets/Res/Texture/` | 通用贴图 | 不属于 UI、角色、VFX 或场景局部资产的贴图才放这里 |
| `Assets/Res/UI/` | UI 图集、图标、字体资源 | 页面 Prefab 不放这里，统一放 `Assets/Res/Prefabs/UI/` |
| `Assets/Res/VFX/` | 特效原始/导入资源 | 公共依赖放 `Assets/Res/VFX/Shared/Materials|Textures|Shaders/` |
| `Assets/Res/Fonts/` | 字体、TMP FontAsset、字符集 | 字体授权说明必须保留在同目录或文档中 |
| `Assets/Res/Scenes/` | 业务场景资源 | 可按 `Battle`、`Home`、`Puzzle`、`Shared` 等域拆分 |
| `Assets/Res/ContentPacks/` | 内容包资源 | DLC、章节、活动等增量资源按 pack id 隔离 |
| `Assets/Res/Prefabs/Characters/` | 角色 Prefab | 由角色原始资产处理得到，不能散落在角色源目录里 |
| `Assets/Res/Prefabs/UI/` | UI Prefab | 页面、通用组件、弹窗、HUD 按 UI 域继续细分 |
| `Assets/Res/Prefabs/VFX/` | VFX Prefab | 特效成品 Prefab，依赖资源仍留在 `Assets/Res/VFX/` |
| `Assets/Res/Prefabs/Environment/` | 环境/装饰 Prefab | 由 Environment、Decorations 等源资产组装得到 |
| `Assets/Res/Prefabs/Scene/` | 场景组合 Prefab | 关卡块、场景模板、可复用布景组合 |
| `Assets/Res/Prefabs/Gameplay/` | 玩法对象 Prefab | 道具、机关、棋子、投射物等玩法实例 |
| `Assets/Res/Prefabs/Shared/` | 跨域共享 Prefab | 仅放确实被多个域复用的成品 Prefab |
| `Assets/Shaders/` | 项目级 Shader/ShaderGraph | 公共或项目级 Shader 单独管理；VFX 包私有 Shader 可在 `Assets/Res/VFX/Shared/Shaders/` |
| `Assets/Settings/` | 配置资产 | 渲染管线、Volume、项目级 profile 和全局 ScriptableObject |

默认渲染管线使用 URP；`GraphicsSettings.asset` 和所有 Quality level 必须指向 `Assets/Settings/RenderPipeline/GameKit_URP_Asset.asset`，不得回退到 Built-in Render Pipeline。

硬性规则：

- 原始模型、贴图、音频、字体、VFX 包和场景素材先进入 `Assets/Res/<资源类型或业务域>/...`。
- 所有处理、组装、裁剪、绑定脚本后的 Prefab 成品必须进入 `Assets/Res/Prefabs/<分类>/...`。
- 不在 `Assets/Res/` 根目录直接堆文件；根目录只保留分类目录和必要说明文件。
- 不把 Shader 散落在 Prefab、Material 或业务目录；项目级 Shader 放 `Assets/Shaders/`，包内共享 VFX Shader 才放 `Assets/Res/VFX/Shared/Shaders/`。
- Materials 优先贴近所属资产域，例如角色材质在 `Characters/<AssetId>/Materials/`，VFX 公共材质在 `VFX/Shared/Materials/`；只有跨全项目复用的材质才进入 `Assets/Res/Materials/`。
- `Assets/Resources/` 只能作为启动兜底，不作为常规资源管理方案；常规加载应走直接引用、Addressables 或资源索引。

### 2.3 子系统架构思想

kit 提供 `com.ai.core.subsystem` 内嵌包，核心思想包括：

- 通过 `AISubsystemBase`、`AIGameInstanceSubsystem`、`AIWorldSubsystem`、`AIFeatureSubsystem` 表达不同生命周期和作用域。
- 通过 `AISubsystemAttribute` 描述优先级、阶段和自动初始化。
- 通过 `AISubsystemDependencyAttribute` 表达系统依赖，启动时做依赖排序。
- 通过 `AITickMode` 将需要 Tick 的系统加入缓存列表，避免每帧扫描所有系统。
- 通过 `AIComponentBase` 和组件绑定机制把系统内部能力拆成可组合部件。
- 通过 `AISubsystemMessageBus` 进行系统内消息通信，降低直接引用。

因此不建议另起一套全局单例框架，而应优先沿用“子系统 + 组件 + 数据配置 + 事件/消息 + 明确生命周期”的架构路线。

kit 模板必须自带以下通用预置系统，避免每个新项目重复适配启动基础设施：

- `AILogSystem`：统一日志入口。
- `AISettingsSystem`：提供默认 `AIUISettings` 与 `AIGameDataSettings`。
- `AIResSystem`：默认封装 Addressables `IAIAssetProvider`。
- `AIUISystem`：负责 `UIRoot` 加载/兜底创建、`UIScreenRuntime` 注入、UI 层级解析和页面打开关闭。
- `AIGameDataSystem`：默认读取 `StreamingAssets/GameData/*.bytes`，为项目业务表解析提供统一入口。
- `Assets/Res/Prefabs/UI/UIRoot.prefab`：提供可编辑的 UGUI 根节点、CanvasScaler、SafeArea 和 `Static/Hud/Screen/Popup/Overlay/Floating` 层级。

## 3. 宏观架构原则

### 3.1 推荐分层

```mermaid
flowchart TD
    Boot[Bootstrap.unity / BootstrapEntry] --> Runtime[AISubsystemRuntime]
    Runtime --> Core[Core Systems]
    Core --> Gameplay[Gameplay Systems]
    Core --> UI[UI Systems]
    Core --> Data[Data/Config Systems]
    Gameplay --> Presentation[View / Feedback / Animation]
    UI --> Presentation
    Data --> Gameplay
```

推荐按以下层次组织：

| 层级 | 关注点 | 约束 |
|---|---|---|
| Bootstrap | 启动、初始化、入口场景 | 只做启动和等待，不写玩法细节 |
| Core Systems | 日志、事件、配置、Tick、场景、UI、语言 | 可被玩法依赖，不依赖具体玩法 |
| Gameplay Systems | 玩法规则、状态、流程 | 管规则和状态，不直接绑 UI 表现 |
| Data/Config | 静态表、运行时配置、调参、校验 | 数据先于逻辑，支持可验证 |
| Presentation | UI、动画、特效、音效、震动 | 订阅状态或事件，不反向驱动核心规则 |
| Editor Tools | 校验、导入、批处理、开发菜单 | 不进入运行时程序集 |

### 3.2 经典架构思想的取舍

| 思想/架构 | 可借鉴点 | 建议 |
|---|---|---|
| MVC/MVP/MVVM | UI 展示与数据状态分离 | UI 可使用 View + Presenter/ViewModel，但不强推完整 MVVM 框架 |
| ECS/DOTS | 数据导向、批量处理、低 GC | 默认不引入 DOTS；在性能核心中借鉴“纯数据 + 批处理”思想 |
| Service/Subsystem | 生命周期集中管理，依赖清晰 | 主路线，优先沿用 `AISubsystem` |
| Event Bus | 解耦系统通信 | 用于跨系统通知，但核心规则调用不应全部事件化 |
| State Machine | 控制流程阶段、UI 页面、引导流程 | 强烈建议用于流程和页面流转 |
| Command Pattern | 输入、操作、回放、撤销、复现 | 操作和回放复现可逐步采用 |
| Object Pool | 降低频繁生成销毁成本 | 高频实例、飘字、特效、音效源必须考虑池化 |
| ScriptableObject Config | 编辑器友好、可视化配置 | 适合小规模配置和引用关系；大表仍建议外部表导入 |
| Dependency Injection | 显式依赖、易测试 | 默认不引入大型 DI 框架；用子系统依赖和构造/初始化注入解决 |

## 4. 代码结构最佳实践

### 4.1 程序集边界

- Runtime 代码必须放入运行时 asmdef，避免被 Editor 代码污染。
- Editor 代码必须放入 Editor asmdef，并引用 Runtime asmdef。
- Tests 应拆分 EditMode 和 PlayMode asmdef，避免测试依赖进入正式包。
- 插件包优先以 UPM Package 或 `Packages/` 内嵌包管理，少量项目特定代码才放 `Assets/Scripts/Runtime/`。
- 新增第三方插件前必须先确认是否会引入全局命名污染、反射/AOT 风险、移动端包体风险和维护风险。

### 4.2 命名空间

建议使用清晰的层级命名空间结构：

| 类型 | 命名空间示例 | 说明 |
|---|---|---|
| 内核包 | `AI.Core.Subsystem` | 已存在，不放业务 |
| 项目运行时 | `AI.Runtime` | 项目运行时根命名空间 |
| 业务子系统 | `AI.Runtime.<Domain>` | 按领域细分，如 `AI.Runtime.Gameplay` |
| UI 系统 | `AI.Runtime.UI` | UI 运行时逻辑 |
| 编辑器工具 | `AI.Editor` 或 `AI.Editor.*` | 仅 Editor 程序集 |
| 测试 | `AI.Tests.EditMode` / `AI.Tests.PlayMode` | 测试专用 |

### 4.3 文件和类型

- 一个 `.cs` 文件默认只放一个公开类型，文件名与公开类型名一致。
- MonoBehaviour、Subsystem、Component、Config、Data、View、Presenter 等后缀应表达职责。
- 不使用 `Manager` 作为默认命名，除非它确实负责生命周期和注册表；系统类优先用 `System` 后缀。
- 工具类避免无意义的 `Utils` 聚合，按领域命名，例如 `BoardIndexUtility`、`SkillTargetResolver`。
- 纯数据类型优先使用 `readonly struct`、`struct`、`class` 或 `record` 时，需要结合 Unity 序列化/AOT/GC 风险判断。

### 4.4 推荐目录模板

业务玩法代码可按领域拆分，例如：

```text
Assets/Scripts/Runtime/Systems/
  Core/
  Gameplay/
    <Domain>/
      Components/
      Data/
      Events/
      Runtime/
      Views/
  UI/
  Data/
```

目录命名建议：

| 目录 | 放置内容 |
|---|---|
| `Components/` | 绑定到子系统的能力组件，或 MonoBehaviour 组件 |
| `Data/` | 数据结构、配置结构、快照、运行时状态 |
| `Events/` | 事件消息、命令、通知载荷 |
| `Runtime/` | 领域运行时逻辑，避免与 Unity `Runtime` 根目录混淆时可改为 `Logic/` |
| `Views/` | UI、表现层脚本 |
| `Definitions/` | ScriptableObject、常量定义、枚举、表结构 |
| `Editor/` | 领域内编辑器工具，必须位于 Editor 程序集 |

## 5. 代码风格最佳实践

### 5.1 基础格式

`.editorconfig` 约定：

- UTF-8。
- LF 换行。
- 文件末尾保留换行。
- 去除行尾空格。
- C# 使用 4 空格缩进。
- `json`、`asmdef`、`asset`、`unity`、`prefab`、`meta` 使用 2 空格缩进。

### 5.2 C# 命名

| 元素 | 风格 | 示例 |
|---|---|---|
| 类型、类、接口、枚举 | PascalCase | `GameFlowSystem`、`IGameRule` |
| 接口 | `I` + PascalCase | `IAISubsystem` |
| 方法、属性、事件 | PascalCase | `Initialize()`、`CurrentRound` |
| 公共字段 | 避免使用 | 必要时 PascalCase |
| 私有字段 | `m_` + camelCase | `m_updateSystems` |
| 局部变量、参数 | camelCase | `deltaTime`、`targetCell` |
| 常量 | PascalCase | `MaxBoardSize` |
| 序列化私有字段 | `[SerializeField] private` + camelCase | `[SerializeField] private int maxWaitFrames;` |
| 事件消息类型 | PascalCase + Event/Message | `RoundStartedEvent` |
| 命令类型 | PascalCase + Command | `CastSkillCommand` |

### 5.3 可见性

- 默认最小可见性，能 `private` 不 `protected`，能 `internal` 不 `public`。
- Runtime API 如果要被其他程序集调用，再设为 `public`。
- Inspector 需要配置的字段使用 `[SerializeField] private`，不直接暴露 public 字段。
- 只读运行时状态使用 `public Type Property { get; private set; }`。
- 跨系统访问优先通过明确 API，不直接暴露内部集合；集合返回 `IReadOnlyList<T>` 或只读视图。

### 5.4 注释

推荐写注释的场景：

- 解释非显然的设计原因、性能权衡、平台限制和生命周期约束。
- 解释复杂算法、规则、状态机跳转条件和特殊边界。
- 对公共 API 写必要 XML 注释，尤其是工具、配置导入、框架扩展点。

不推荐写注释的场景：

- 重复代码字面含义，例如“设置变量”“循环列表”。
- 用注释掩盖命名不清晰。
- 大段过期 TODO；TODO 必须带责任范围或后续任务入口。

建议格式：

```csharp
// Pooling avoids repeated instantiate/destroy spikes during merge chains.
private readonly List<PieceView> m_activePieceViews = new List<PieceView>();
```

### 5.5 错误处理和日志

- 框架/工具层遇到非法配置应尽早抛出明确异常。
- 玩法运行时遇到可恢复错误，应记录错误并进入安全降级，不让整局卡死。
- 高频路径不直接拼接复杂日志字符串，必要时加日志开关。
- 日志应带系统名、上下文 ID 或关键数据，避免只输出“failed”。
- 用户可见错误、开发错误、数据错误要分层，不混用。

## 6. Unity 引擎最佳实践

### 6.1 生命周期

- `Awake` 只做本对象内部引用准备，不跨系统发起复杂流程。
- `OnEnable`/`OnDisable` 成对订阅和取消订阅事件。
- `Start` 可用于等待其他系统初始化，但等待要有超时或兜底。
- `Update` 只保留必要的每帧逻辑，优先由系统 Tick 集中调度。
- `FixedUpdate` 只处理物理相关逻辑，不放 UI、输入和普通计时。
- `OnDestroy` 必须释放订阅、池引用、异步任务和外部资源句柄。

### 6.2 Update 和 GC 红线

`Update`、`LateUpdate`、`FixedUpdate`、动画事件、UI 高频刷新和高频结算循环中禁止或严格限制：

- 每帧 `new` 临时对象、闭包、LINQ、装箱、字符串拼接。
- 每帧 `GetComponent`、`FindObjectOfType`、`GameObject.Find`、`Camera.main`。
- 每帧 `Instantiate`/`Destroy`。
- 每帧读取大表、解析 JSON、加载资源。
- 每帧对 `List<T>` 做无意义扩容或 `ToArray()`。
- 每帧创建 `WaitForSeconds`、委托、协程枚举器。
- 每帧 `Debug.Log`。

推荐替代：

| 问题 | 推荐做法 |
|---|---|
| 高频对象创建 | 对象池、结构体缓存、复用列表 |
| 高频查询组件 | 初始化时缓存引用 |
| 高频事件分发 | 使用预分配消息或低频批处理 |
| 高频 UI 刷新 | 脏标记刷新，只在数据变化时更新 |
| 高频字符串 | 缓存 `StringBuilder` 或拆为低频日志 |
| 高频资源变化 | 预加载、异步加载、引用计数释放 |

### 6.3 Instantiate/Destroy

- 高频实例、飘字、特效、音效播放器、伤害数字、可复用 UI Item 必须优先池化。
- 短时间大量生成时，使用预热池，避免首帧尖峰。
- 池对象必须定义重置协议，例如 `ResetState()`、`OnRent()`、`OnReturn()`。
- `Destroy` 只用于真正生命周期结束的对象，不用于每次表现播放结束。
- 对象池必须防止重复归还、泄漏、跨场景残留和父节点丢失。

### 6.4 资源加载

- 初期可以使用直接引用和少量 `Resources.Load`，但 `Resources` 只能作为启动兜底。
- 中长期资源加载建议转向 Addressables 或自研轻量资源索引，避免全量打进 Resources。
- 所有异步加载都必须有取消/超时/失败兜底。
- UI、特效、音频、Prefab 需要明确加载时机和释放时机。
- 不在高频逻辑中触发同步磁盘加载。

### 6.5 Scene 和 Prefab

- `Assets/Bootstrap.unity` 作为默认启动场景，只保留启动对象和最小入口。
- 业务场景应通过场景系统加载，不在任意脚本里硬编码 `SceneManager.LoadScene`。
- Prefab 变体要保持层次清晰，避免深层 Override 难以追踪。
- Prefab 上的脚本引用要可校验，避免隐藏 Missing Script。
- 场景和 Prefab 修改前应确认 `.meta`、依赖资源和 LFS 状态。

### 6.6 UI

- UI 逻辑与玩法规则分离，UI 不直接修改核心状态。
- UI 使用 View/Presenter 或 View/ViewModel 思路：View 负责显示，Presenter 负责转换数据和响应输入。
- 列表 UI 使用复用 Item，不为每次刷新销毁重建整棵节点。
- 高频文本刷新使用脏标记；数值只在变化时刷新。
- UI 动画、音效、震动等表现通过反馈层触发，不写进核心规则类。

### 6.7 物理、动画和时间

- 普通玩法逻辑不依赖物理碰撞作为规则真源。
- 规则时间和表现动画时间分离，规则可快进、复现、测试。
- 使用 `Time.deltaTime` 前确认是否受暂停/倍速影响。
- 暂停时应明确哪些系统继续运行，例如 UI、加载、调试面板。
- 动画事件只作为表现回调，不作为核心结算唯一触发源。

## 7. `.meta` 和版本控制

### 7.1 `.meta` 基本原则

- `.meta` 必须入库；它保存 GUID，是 Unity 引用关系的核心。
- 移动/重命名资源时优先在 Unity Editor 内操作，确保 `.meta` 同步移动。
- 不手动删除 `.meta` 来“刷新资源”，除非明确知道所有引用后果。
- 不复制资源后复用旧 `.meta`，避免 GUID 冲突。
- 发现 Missing Reference 时，优先检查 `.meta` 是否丢失、冲突或被错误重建。

### 7.2 合并和冲突

- `.unity`、`.prefab`、`.asset`、`.meta` 都可能发生冲突，不能把它们当普通文本随意合并。
- 多人协作时避免多人同时改同一个大场景或核心 Prefab。
- 可拆 Prefab 的 UI、特效应拆小，降低冲突概率。
- ProjectSettings 改动必须说明原因，避免隐式影响全队。
- 合并后必须打开 Unity 检查 Console、Missing Script、Prefab Override 和场景引用。

### 7.3 Git LFS

kit 的 `.gitattributes` 已将常见图片、字体、音频、视频、归档、3D 模型、native 二进制和游戏专有二进制走 Git LFS。要求：

- 新增大体量二进制资产前先确认 LFS 规则覆盖。
- 不把 `Library/`、`Temp/`、`Logs/`、`UserSettings/` 入库。
- `.unity`、`.prefab`、`.asset`、`.meta`、`.mat`、`.controller`、`.anim` 保持 Unity 文本序列化（`-text`），便于 diff/merge，不走 LFS。
- DLL 只在必要时入库，并标注来源、版本、许可证和平台设置。

## 8. 数据和配置

### 8.1 数据驱动

- 玩法规则、数值、成长等应优先由配置驱动。
- 规则代码读取配置，不把策划数值硬编码在逻辑中。
- 配置需要默认值、字段说明、版本号和校验规则。
- 配置加载后转换为运行时只读结构，避免运行时直接修改原始表。
- 关键配置应支持导出检查报告，便于调参。

### 8.2 ScriptableObject 使用边界

适合使用 ScriptableObject：

- 少量可视化配置。
- 资源引用集合。
- 编辑器调试参数。
- 原型阶段快速调参。

不适合滥用 ScriptableObject：

- 大规模数值表。
- 需要频繁批量编辑的表格。
- 需要服务端/外部工具复用的数据。
- 运行中会被大量复制和修改的状态。

## 9. 插件和工具选型

### 9.1 内置/官方优先

| 能力 | 推荐方向 | 说明 |
|---|---|---|
| 包管理 | UPM / `Packages/manifest.json` | 优先可锁版本、可追踪来源 |
| 输入 | Unity Input System | 需要移动端触控时统一封装 |
| 相机 | Cinemachine | 若有复杂镜头再引入 |
| 本地化 | Unity Localization | 与文案表规范对齐 |
| 资源 | Addressables | 中长期建议，初期可先轻量方案 |
| 测试 | Unity Test Framework | EditMode + PlayMode |
| 性能 | Profiler、Memory Profiler、Profile Analyzer | 建立性能证据 |

### 9.2 常见开源/商业插件评估

| 插件/思想 | 用途 | 建议 |
|---|---|---|
| UniTask | async/await 异步优化 | 可考虑，但需统一取消和异常规范 |
| DOTween | UI/表现补间 | kit 私有仓默认内置；业务仍需通过项目级 Motion/Tween facade 使用，避免到处直接调用 |
| R3/UniRx | 响应式事件流 | 谨慎引入，避免简单项目过度响应式 |
| VContainer/Zenject | DI 容器 | 默认不建议，子系统依赖通常已够用 |
| Odin Inspector | 编辑器效率 | kit 私有仓默认内置；仅用于 Editor/工具提效，Runtime 逻辑不得强依赖 Odin 编辑器 API |
| Newtonsoft.Json | JSON 解析 | 仅在必要时引入，注意 IL2CPP/AOT |
| Addressables | 资源管理 | 中长期推荐，但需要规范分组和 Analyze |

插件引入必须回答：

- 解决了什么当前问题。
- 是否有官方替代方案。
- 是否影响包体、启动时间、IL2CPP、AOT、GC。
- 是否支持 Unity 6000.x。
- 许可证是否允许项目使用。
- 谁负责版本升级和踩坑维护。

私有 kit 默认内置插件：

- `DOTween` 存放于 `packages/com.demigiant.dotween/`，模板通过 `Packages/manifest.json` 的本地 file package 引用。
- `Odin Inspector` 存放于模板工程 `Assets/Plugins/Sirenix/`，随新项目复制；仓库保持私有，不向公开仓分发商业插件文件。
- `DOTWEEN`、`ODIN_INSPECTOR` 相关 scripting define 必须与实际插件文件同步，不能只保留 define 而缺插件。

## 10. 测试、校验和质量门禁

### 10.1 推荐测试层级

| 类型 | 放置位置 | 适合内容 |
|---|---|---|
| 纯逻辑测试 | EditMode | 规则计算、目标选择、数值公式、配置校验 |
| 运行时测试 | PlayMode | 场景启动、UI 打开、协程流程、MonoBehaviour 生命周期 |
| 编辑器校验 | Editor | 资源命名、Prefab Missing Script、表格导入、LFS 检查 |
| 手动验收 | Docs 测试计划 | 闭环、性能、兼容、体验 |

### 10.2 基础门禁

开发期间至少建立以下检查：

- 打开 Unity 无 Console Error。
- `Bootstrap.unity` 可启动并进入目标流程。
- 关键配置可加载且校验通过。
- 核心规则有 EditMode 测试。
- 高频场景 Profiler 无明显 GC Alloc 尖峰。
- 新增资源 `.meta` 完整入库。
- 新增大资源命中 Git LFS 规则。

## 11. 性能基线

### 11.1 CPU

- 每帧逻辑集中调度，避免大量分散 MonoBehaviour `Update`。
- 核心规则使用明确数据结构，不依赖 GameObject 层级查询。
- 链式结算使用批处理，避免递归失控。
- 必要时将表现播放和规则结算拆成两个阶段。

### 11.2 内存

- 运行时避免频繁分配临时集合。
- 对象池要有容量上限和泄漏检查。
- 大图、音频、特效按场景/页面生命周期加载释放。
- 避免静态集合长期持有场景对象。

### 11.3 GPU/UI

- 控制 UI Overdraw，移动端界面避免全屏透明层叠。
- 图集和材质批次需要在 UI 资产阶段规划。
- 特效数量、粒子数、透明材质和后处理要设上限。
- 可读性优先于复杂渲染。

## 12. 执行清单

- [ ] 新增 Runtime 代码前确认命名空间、asmdef 和目录归属。
- [ ] 新增系统前确认生命周期、依赖、Tick 需求和是否属于 Core/Gameplay/UI。
- [ ] 新增资源前确认目录、命名、`.meta`、LFS 和引用方式。
- [ ] 新增插件前补充用途、版本、许可证、替代方案和维护人。
- [ ] 高频逻辑提交前检查 GC Alloc、Instantiate/Destroy、LINQ、日志和组件查询。
- [ ] 合并场景/Prefab 前打开 Unity 做 Missing 引用检查。
- [ ] 关键规则提交前补充 EditMode 测试或明确手动验证记录。
