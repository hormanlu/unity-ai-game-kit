# UI Prefab Direct Authoring

本文件定义当前项目正式 UI 的唯一主线能力：`直接创建或增量修改 Prefab`。

目标不是为每个页面再写一个 `Command`、`Generate*`、`Ensure*` 或 `Screen -> Prefab` 转换器，而是让 AI 和人工共同围绕正式 `Prefab` 真源工作。

## 核心原则

- `Prefab` 是正式 UI 创建链路的唯一结构真源。效果图、训练表、旧项目样本、截图和脚本只能辅助判断，不能反向覆盖正式 Prefab。
- 新 UI 不从“空 GameObject + 随机 Sprite”开始拼；必须先挑选当前项目中合适的通用组件、Common 骨架或相近正式页面。
- 通用视觉、交互状态、音效、品质染色、按钮、输入控件、列表条目、槽位、弹窗和顶栏等，必须优先复用当前项目 Common 组件。
- 只有当现有 Common/页面骨架无法表达目标语义时，才允许新增组件；新增后应进入 `Assets/Res/Prefabs/UI/Common/`、`Assets/Res/Prefabs/UI/CommonPanel/` 或稳定业务组合件，而不是内联在单页里。
- 页面私有美术可以存在，但不得替代已有通用控件职责；不要为了贴近单张效果图绕过 Common 体系。
- 页面静态 Prefab 不应引用其它业务页面的私有资源；入口图标可使用大厅私有图集或明确共享的 Common/Icon 图集，但不能把邮件、背包、商店等目标页面的列表模板、附件图标、内容底框静态挂到大厅里。点击入口后运行时加载目标页面资源是正常边界，不算大厅静态依赖。

## 适用范围

- 新建正式 UGUI 页面、弹窗、局部面板、CommonPanel、组合控件
- 修改现有业务 `Prefab`
- 调整节点层级、布局、挂点、模板、嵌套 prefab、绑定和引用
- 补齐 `Addressables`、`UIScreen registry`、运行时字段绑定

不适用：

- 旧页面级 `Command` 覆盖工具
- `ui.screen.json -> prefab`
- 每次重写整页 prefab 的 Editor 生成流程
- 把 `Figma`、旧竖屏源包或一次性展示资源当正式结构真源

## 唯一真源

- 视觉真源：效果图、标注图、正式验收截图
- 素材真源：当前仓库正式 sprite 目录、页面私有素材、`Arts/V1/UI/Slices/`
- 组件真源：当前项目 `Assets/Res/Prefabs/UI/Common/` 与 `Assets/Res/Prefabs/UI/CommonPanel/`
- 结构真源：当前项目正式业务 `Prefab`
- 行为真源：当前项目运行时脚本、字段绑定、Registry、CommonPanel 管理入口

规则：

- 正式页面的 `Prefab` 永远优先于脚本化重写流程
- 同一个 `Prefab` 允许人工和 AI 共同编辑
- 不允许把正式业务 `Prefab` 当作可随时整棵覆盖的纯产物
- 不允许把旧商业样本、训练 JSON、Atlas 大图或截图当成可直接落地的结构真源
- 不允许跳过当前项目 Common 组件，直接用散图临时拼出“看起来像”的控件

## Direct Authoring 入口

以后 UI 创建和修改统一使用下列入口思维，而不是页面级 `Command` 类：

1. 确认目标页面类型：`Page / Popup / Composite / Atomic`
2. 盘点当前项目可用通用组件，并选择最接近的正式骨架或 Common 组件
3. 直接在目标 `Prefab` 上搭建或重组结构
4. 通过 `SerializedObject`、显式字段和正式挂点完成绑定
5. 同步 `Addressables`、`UIScreen registry` 或 `CommonPanel` 入口
6. 运行 `TestRun`、截图或录屏验收

允许使用的 Editor-only 辅助能力：

- `com.ai.ui-builder` 内的低层 UGUI 工具函数
- 一次性结构迁移、批量修复、绑定校验、录屏和验证工具

禁止使用的旧入口：

- 页面级 / 批量 UI Prefab 覆盖 Command 已从工程中删除。
- `ui.screen.json -> prefab` 和 `screen.json -> prefab` 导入器已从正式链路移除。
- TestRun 只允许调用正式 Prefab 校验、真实入口点击、截图或录屏命令，不允许再调用覆盖式入口。
- 任意“读一份描述文件后整页重写 prefab”的脚本。

## Prefab 语义模型

AI 必须按以下语义理解 Prefab，而不是按“绝对坐标树”理解：

- `RootNode`
  - 页面根、弹窗根、局部根、浮层根
- `LayoutRole`
  - `full_screen_stretch`
  - `top_bar`
  - `bottom_dock`
  - `center_popup`
  - `left_panel`
  - `right_panel`
  - `scroll_content`
  - `template_item`
  - `mount_slot`
- `Container`
  - 内容容器、列表容器、标签容器、弹窗内容容器、模型挂点、特效挂点
- `Template`
  - 条目模板、页签模板、奖励模板、隐藏模板、可被运行时复制的 Common 组件模板
- `Composition`
  - 原子件、组合件、页面骨架、嵌套 prefab
- `MountContract`
  - `content_root`
  - `popup_root`
  - `tab_root`
  - `item_root`
  - `model_root`
  - `fx_root`
  - `tip_root`
  - `subscreen_root`

规则：

- 坐标只作为局部结果，不作为主训练真源
- 优先学习锚点、拉伸关系、布局组、父子语义
- 复杂页先拆 `subscreen_root`，再做局部生成和修改
- ScrollView、横向并排、奖励格、页签、排行榜行等重复内容必须表达为 `Content/LayoutGroup + Template`，运行时只负责复制、绑定数据和回收，不在代码里临时拼完整视觉

## 分辨率与适配规则

当前横屏 UI 的折中设计基准暂定为 `2048x1080`，不再以老项目 `1136x640` 或设备物理像素高作为新页面设计坐标。

必须遵守：

- `UIRoot` 使用 UGUI `CanvasScaler.ScaleWithScreenSize`，参考分辨率为 `2048x1080`，宽高匹配使用折中值；页面和控件不得再自行叠加一层根缩放来模拟适配。
- 全屏页面根节点必须 stretch 到所在 UI 层，交由 `UIRoot` 的 `CanvasScaler` 统一缩放；弹窗根可以定尺寸，但外层遮罩和交互层仍应全屏 stretch。
- 顶栏、货币、头像、任务、聊天、底部 Dock、右侧入口等贴边 HUD 必须通过锚点表达贴边关系，不用中心点坐标硬摆到屏幕边缘。
- 旧项目 UI 只作为规格迁移来源时，旧 `1136x640` 坐标需要先机械换算到 `1080` 高坐标系，再按新项目锚点语义落到 `2048x1080` 容器内。
- iPhone 等宽屏设备只作为验收比例参考；例如 `2622x1206` 横屏等比到 `1080` 高约为 `2348x1080`，不能直接用 `1206` 这种物理高作为设计基准。
- iPad、窄屏和超宽屏适配优先靠 `CanvasScaler + SafeArea + 锚点 + LayoutGroup` 组合解决，不允许为单个机型写特殊分支或手动放大整页层级。

## Canvas 与嵌套 Prefab 规则

迁移旧项目页面或拼接复杂业务页面时，必须先统一 Canvas 语义，再处理局部节点。

必须遵守：

- 正式页面 Prefab 不自带页面级 `Canvas`、`CanvasScaler`、`GraphicRaycaster`，除非它本身就是独立 UIRoot；业务 Screen 应挂到新项目 `UIRoot` 的对应层，由根 Canvas 统一排序、缩放和 SafeArea。
- 不把旧项目带 `CanvasScaler` 的 Screen Prefab 直接嵌到新 `Canvas_Screen/Canvas_Popup` 下，否则会出现双 Canvas、双缩放、排序语义混乱和贴边位置错误。
- 旧 Screen 自带 Canvas 只作为导入参考；转为新项目页面时，应剥离页面级 Canvas 组件，页面根节点 stretch 到目标层。
- 子 Prefab 和嵌套 Prefab 不要因为当前页面要删节点就改坏源 Prefab；如果只想定制当前页面，先断开或展开当前实例，再只改实例。
- 清理实例时不能破坏通用子 Prefab 的默认结构，例如货币 item 的 `Btn_Add/Img_Add`、按钮状态节点、模板节点、图标挂点等都属于控件契约，除非新通用组件明确改版。
- 从旧项目子 Prefab 取结构时不能原样带入旧脚本；如果源节点上有缺失脚本或旧框架脚本，只迁移 UGUI 必需组件、Sprite、RectTransform 和交互契约。
- 一次性迁移工具只用于临时导入和验证，不作为长期生产流程；产物确认后应删除工具，把可复用经验沉淀到本 runbook 或正式生成器。
- 对展开后的嵌套 Prefab 做清理后，必须检查源 Prefab 未被修改，且当前实例仍保留默认子结构和可点击节点。

## 新建页面规则

新建正式页面时：

1. 先确认目标是整页、弹窗、局部面板、列表、卡片还是输入控件
2. 再从当前项目 Common / CommonPanel / 相近业务页面中挑选最合适的组件组合
3. 优先选现有正式页面或 CommonPanel 作为骨架参考
4. 页面结构先成立，再补视觉细节
5. 动态内容必须交给 UGUI 布局组件，不得硬排静态坐标
6. 需要统一交互与样式的控件必须复用 `Common` / `CommonPanel`
7. 页面私有视觉进入页面私有 Atlas，不污染 Common；跨页面道具、装备、技能、头像等图标归 `UI/Icons` SpriteAtlas，大厅 HUD / 入口 / 顶栏归大厅私有或 Common，目标页面内部装饰归目标页面私有 Atlas
8. 默认态必须是正式默认态，不把展示态提交进 prefab
9. 新增入口必须真实落在入口页面 `Prefab` 中；只写运行时路由、按钮扫描规则或临时克隆节点，不算完成入口接入
10. 新页面如果可从多个入口打开，至少验证一个正式用户路径，不只验证 `OpenAsync<TScreen>()` 的直接打开能力

Battle HUD 目录规则：

- Battle 进行中 HUD 不平铺在 `Assets/Res/Prefabs/UI/` 根下，统一放在 `Assets/Res/Prefabs/UI/Battle/<Mode>/`。
- 当前模式目录为 `MainBattle/`、`TrainingArena/`、`Classic/`、`LanClassic/`；新增 Battle 模式时先新建独立模式目录，再接 Screen、Panel、Prefab、Addressable。
- Editor 侧 Battle HUD Prefab 路径统一从 `BattleUiPrefabPaths` 取，不在校验、预检或生成工具里散写字符串。
- 结算、排行榜、生涯记录等非“战斗中 HUD”页面仍按普通 Screen 目录规则放置，不强行归入 `UI/Battle/`。

组件选择清单：

- 面板底框 / 内容容器：优先 `CommonPanel`、`CommonPopupPanel`、`CommonCard`
- 弹窗 / Toast / Tooltip / Loading / 空态：优先 `CommonPanel/` 下的对应 Prefab
- 主按钮 / 次按钮 / 图标按钮 / 页签：优先 `CommonBtnPrimary`、`CommonBtnSecondary`、`CommonBtnIcon`、`CommonBtnTab`
- 文本标题 / 标签 / 输入：优先 `CommonTitleText`、`CommonTextLabel`、`CommonTextInput`、`CommonDropdown`
- 列表 / 奖励 / 道具 / 装备 / 品质框：优先 `CommonListRow`、`CommonItemSlot`、`CommonEquipmentSlot`、`CommonQualityFrame`
- 模板复制 / 动态列表 / Tip 子项：优先 `CommonTemplateList` + 语义正确的 Common item prefab；ScrollView 内使用 `Viewport/Content/LayoutGroup`，非滚动并排区域也必须保留 `Template` 契约
- 进度 / 数值 / 货币 / 评分 / 徽标 / 头像：优先 `CommonProgressBar`、`CommonCurrencyBar`、`CommonStarRating`、`CommonBadge`、`CommonAvatar`
- 选择态控件：优先 `CommonToggle`、`CommonCheckBox`、`CommonRadio`、`CommonSlider`

选择规则：

- 先选“语义正确”的组件，再调尺寸、布局、颜色和局部装饰。
- 不因为视觉临时相似就选错组件，例如结算卡片不能直接套不合语义的弹窗组件。
- 不把 Common 图集里的单张 sprite 当控件；要使用带脚本、状态、音效和绑定契约的 Common Prefab。
- 若目标控件在当前项目没有合适 Common，先新增通用组件或稳定组合件，再用它创建业务页。

旧规则保留但从属于上述清单：

1. 优先选现有正式页面或 CommonPanel 作为骨架参考
2. 页面结构先成立，再补视觉细节
3. 动态内容必须交给 UGUI 布局组件，不得硬排静态坐标
4. 需要统一交互与样式的控件优先复用 `Common` / `CommonPanel`
5. 页面私有视觉进入页面私有 Atlas，不污染 Common
6. 默认态必须是正式默认态，不把展示态提交进 prefab

## Prefab 装配流程

新界面或大改界面时，按下列顺序拼 Prefab：

1. 先建根结构：确认 `Screen Root`、内容根、背景层、交互层、弹窗层、挂点层，不先写运行时代码补结构
2. 再定骨架来源：全屏页、弹窗、HUD、列表页分别选择最接近的 Common 或正式业务 Prefab，不能从空白节点和散图开始
3. 再落布局容器：动态区域优先放 `VerticalLayoutGroup`、`HorizontalLayoutGroup`、`GridLayoutGroup`、`ScrollRect`、`ContentSizeFitter` 或明确尺寸的模板
4. 再放模板节点：列表项、奖励项、槽位、页签、排行榜行等必须有稳定模板或 Common 组件，不在代码里临时 `new GameObject` 拼完整视觉
5. 再命名绑定节点：所有运行时要查找、绑定或路由的按钮、文本、挂点，必须用稳定英文节点名；中文只放 Text 内容，不放节点契约
6. 再接脚本字段：优先用序列化字段、稳定挂点或显式 `FindDeepChild` 绑定；绑定失败要能在 Validate/启动时暴露
7. 再接入口路由：入口按钮必须真实存在于入口页 Prefab，名字能被路由识别，Button 组件能点击，点击后打开目标 Screen
8. 最后补视觉细节：颜色、描边、装饰、私有图标、动画和音效在结构成立后再补，不反向改变骨架语义

装配时禁止：

- 用运行时克隆按钮、克隆模板或 `EnsureLayout()` 创建整页结构来替代 Prefab 真源
- 在业务脚本里 `Instantiate` 一个裸节点后再临时补 Image/Text/Button/布局；动态复制只能复制 Prefab 内已有 `Template` 或正式 Common item prefab
- 为了单个页面把 Common 组件全局 Metrics 改小或改色，除非同步评估所有使用方
- 把默认展示数据提交进模板节点，例如排行榜假数据、奖励假列表、战斗假槽位
- 用“手动能打开目标页”替代入口 Prefab 检查
- 用绝对坐标堆叠动态内容；奖励、排行、记录、道具格等必须有可扩展布局容器

装配完成后至少检查：

- Root 是否符合页面类型：全屏页拉伸，弹窗内部定尺寸但外层可覆盖全屏，HUD 子块不抢全屏 Raycast
- 动态区域是否能容纳 0/1/多条数据，是否需要横向滚动或网格换行
- `Template` 是否默认隐藏或作为 prefab 资源引用，真实展示项是否由 `CommonTemplateList`、业务池或等价复用器在运行时生成
- Button、Toggle、ScrollRect、Mask、Raycast Target 是否与交互预期一致
- 入口按钮是否在正式 Prefab 中可见，并且运行时按钮扫描能找到
- 目标 Screen、Panel、Prefab、Addressables、Registry 是否是同一套唯一真源，没有胜/负、排行榜/生涯等重复页面分叉

## 修改页面规则

修改正式页面时：

- 只做局部增量修改，不重建整棵树
- 优先保护人工调过的结构、层级和样式
- 优先修复：
  - 节点层级
  - 锚点和布局语义
  - 绑定字段
  - raycast / Button 可点击性
  - 挂点和嵌套 prefab
- 遇到列表、奖励、邮件附件、格子、标签页等动态区域，优先改模板和容器，不逐个 item 硬修
- 如果要新增按钮、页签、HUD 入口或业务跳转，必须同步检查 `Prefab 节点存在性 -> Button 可点击性 -> 路由识别 -> 目标 Screen 打开` 四段链路
- 不把“运行时能手动打开目标页”误判为“入口已接入完成”；入口节点缺失、命名不匹配、扫描不到 Button 都是 Prefab 真源问题
- Common 组件的尺寸、Metrics、状态色等属于共享契约；不要为了单页视觉临时修改全局 Common 参数，除非已确认所有调用方都接受该变化

## 布局组件规则

`GridLayoutGroup` 适合稳定数量或同规格的按钮、槽位、页签、奖励格和棋盘格，优先用于替代逐个子节点硬排坐标。

使用规则：

- `GridLayoutGroup` 必须挂在语义容器上，例如 `Node_SortButton`、`RewardGridContent`、`ItemSlotRoot`，不要挂在单个按钮本体上。
- 同一容器内子节点尺寸应统一，通过 `cellSize` 控制；不要再逐个依赖子节点 `anchoredPosition` 表达平铺结果。
- 一行按钮使用 `constraint = FixedRowCount`、`constraintCount = 1`；多行入口使用 `FixedColumnCount` 并明确列数。
- 入口区优先设置 `padding`、`spacing`、`childAlignment`，让容器表达布局意图，子按钮只保留自身图标、标签和点击组件。
- 正式入口改为布局组件后，校验命令应检查关键容器是否存在对应 `LayoutGroup`，避免回退为手摆坐标。

## Template 与动态复制规则

老项目大量 ScrollView、并排奖励、页签和 Tip 子项都采用 `Template 节点 + 运行时复制 + LayoutGroup 排列`。当前项目吸收这条语法，但不吸收旧 `ResourcesMgr/GameUIManager/ScreenBase` 脚本链路。

必须遵守：

- Prefab 中必须有稳定的 `Content`、`ItemRoot`、`TabRoot` 或等价容器，容器负责排列语义。
- 重复项必须来自隐藏 `Template` 节点、嵌套 Common item prefab，或 `CommonTemplateList.m_template` 引用；不得在业务代码里从空节点拼完整视觉。
- `Template` 默认不作为正式展示内容；运行时复制后再填数据，避免模板和真实内容双份显示。
- ScrollView 使用 `ScrollRect + Viewport + Content + LayoutGroup + Template`；非滚动并排内容也使用 `HorizontalLayoutGroup/GridLayoutGroup + Template`。
- 复制出的节点必须归一化 `localPosition/localRotation/localScale`，并由布局组件控制位置。
- 0/1/多条数据都必须成立；空态、隐藏多余项、复用池释放策略由组件或业务层明确处理。

当前项目推荐落点：

- 简单动态列表、奖励并排、Tip 子项：使用 `CommonTemplateList`。
- 条目视觉：优先引用 `CommonListRow`、`CommonItemSlot`、`CommonEquipmentSlot`、`CommonBtnTab` 或业务稳定 item prefab。
- 大规模虚拟滚动：使用 `CommonVirtualList`，复用同一套 `Content + Template + 归一化 + 回收` 契约，不直接迁旧 `ReusableLayoutGroup`。
- `CommonVirtualList` 只负责可见项池化、Content 尺寸、滚动复用、索引回调和定位；业务数据绑定在 `ItemRendered` 或序列化 `m_onRenderItem` 回调中完成。

## 嵌套与挂点规则

- 任何可复用局部块优先定义为稳定的组合件，而不是重复内联
- 任何运行时会挂子界面的区域必须显式保留挂点节点
- 挂点必须有清晰名字、清晰字段和稳定父节点
- 预埋切换子页与运行时动态实例化子页要区分
- 复用模板件时，不把模板节点误提交为默认展示内容

## 低层工具定位

`Game/UnityProject/Packages/com.ai.ui-builder/` 只允许承载：

- UGUI 基础搭建助手
- 布局和 RectTransform 助手
- prefab 实例化助手
- 绑定、校验和语义分析助手

禁止承载：

- 业务页面级覆盖工具
- 页面级整页重写入口
- 某个特定 Screen 的专用构建脚本

## Common 与 CommonPanel

- `Common`：统一交互、状态、通用视觉
- `CommonPanel`：通用弹窗、浮层、空态、Loading、Tooltip、Toast
- 业务页面只在需要统一交互时复用 Common，不强迫所有容器都套 Common 外壳
- 透明布局容器直接使用 UGUI 原生结构

当前项目 Common 组件是新 UI 生产的必经筛选池。每次创建或大改 UI 前，必须先回答：

- 这个页面/局部块的基础骨架应使用哪个 Common 或相近正式 Prefab？
- 哪些按钮、文本、列表、槽位、品质框、弹窗、顶栏、输入和选择控件已有项目通用件？
- 哪些区域只是透明布局容器，可以使用 UGUI 原生 `RectTransform / LayoutGroup / ScrollRect`？
- 哪些视觉是页面私有装饰，不能沉入 Common？
- 是否真的需要新增通用组件；如果需要，新增组件本身要成为后续页面的可复用真源。

## Tooltip 与 Tips 规则

当前项目 Tooltip 统一入口是 `AITooltipSystem` / `AIUISystem.CommonUI` / `CommonTooltipTarget`，不是旧项目 `TipsGather` 脚本链。

必须遵守：

- 装备、道具、天赋、技能、Buff、Debuff、普通 Label 说明都先进入 `TooltipRequest` / `CommonFloatingTooltipSpec` / `CommonTooltipBuilder`，不要为单页新增私有 Tips 框架。
- Tooltip 是浮动弹窗体系，不等于同一个面板布局；Label 可用普通文本 Tooltip，技能、天赋、道具、装备必须使用结构化浮动 Tooltip 或专属浮动详情。
- 物品和装备槽位的复杂详情优先使用 `CommonItemFloatingDetail`；结构化说明使用 `CommonStructuredTooltipPanel`，不要强压进 `CommonTooltipPanel` 的标题/正文/页脚三段式。
- Hover、长按、PointerUp 隐藏等交互统一挂 `CommonTooltipTarget`；业务只提供 `BuildItemSpec/BuildEquipmentSpec/BuildSkillSpec/BuildTalentSpec/BuildLabelSpec` 数据。
- Tooltip 只负责说明信息，不承载操作按钮；需要“使用、装备、来源、强化”等动作时走 `CommonItemActionMenu` 或后续 `GetWayPanel`。
- 来源说明只是获取方式的一种可选提示，只有业务明确需要 `includeSource` 或打开 GetWay 时才展示，不作为道具 Tooltip 默认内容。
- GetWay/获取途径使用 `CommonItemSourceSpec` / `CommonItemSourceBuilder` 独立描述，业务通过 `AIUISystem.ShowItemGetWayAsync` 或 `ShowEquipmentGetWayAsync` 显式打开；不要把关卡掉落、战斗掉落和来源提示硬塞进普通 Tooltip。
- 允许在原有通用界面基础上增删修改，但新增类型必须先沉淀为 builder/spec，再接入 Prefab，不在业务页内运行时拼完整 Tips 视觉。

推荐入口：

- 普通文字/Label：`ShowLabelTooltip` 或 `CommonTooltipTarget.BindLabel`
- 技能：`ShowSkillTooltip` 或 `CommonTooltipTarget.BindSkill`，落 `CommonStructuredTooltipPanel`
- 天赋：`ShowTalentTooltip` 或 `CommonTooltipTarget.BindTalent`，落 `CommonStructuredTooltipPanel`
- 道具：结构化说明用 `ShowItemTooltip(..., includeSource)`，槽位详情用 `ShowItemFloatingDetail`
- 装备：结构化说明用 `ShowEquipmentTooltip`，槽位详情/对比用 `ShowItemFloatingDetail`
- 获取途径：资源不足、缺道具、缺装备等显式入口用 `ShowItemGetWayAsync` / `ShowEquipmentGetWayAsync`，当前先落通用弹窗，后续可替换为专属 `GetWayPanel`

## 通用表现反馈规则

Toast、奖励飞行、屏幕边缘预警属于可复用表现反馈，不在业务页内各自拼一套。

必须遵守：

- 系统提示：使用 `CommonToastSpec` 和 `AIUISystem.ShowToast`，按 `Info/Success/Warning/Error/Reward` tone 表达语义
- 奖励飞行：使用 `CommonRewardFlySpec` 和 `AIUISystem.ShowRewardFly`，业务只提供奖励条目和起止区域
- 屏幕边缘预警：使用 `CommonScreenWarnRimSpec` 和 `AIUISystem.ShowScreenWarnRim`，业务只提供边缘、颜色、时长和脉冲
- 进度条填充：`CommonProgressBar` 支持 `Slider/FillAmount/Width/Height`，不要为血条、能量条、加载条各写私有填充逻辑
- 老大厅复刻验证通过后已转正为正式 `HomeLobby`；后续补入口必须直接落在 `HomeLobby.prefab`，`CommonComponentShowcase` 只保留为新项目自建通用能力展示入口，不引入老项目脚本链

## 通用弹窗规则

通用确认、警告、消耗确认、遮罩关闭都走 `CommonDialogRequest`，不要在业务页单独拼遮罩、标题、按钮和关闭按钮。

必须遵守：

- 普通确认：`CommonDialogRequest.Confirm` 或 `AIUISystem.ShowConfirmAsync`
- 双按钮确认：`CommonDialogRequest.ConfirmCancel` 或 `AIUISystem.ShowConfirmCancelAsync`
- 高风险确认：`CommonDialogRequest.DangerousConfirm`，默认不允许遮罩点击关闭
- 弹窗参数：用 `WithSubtitle`、`AddSection`、`WithCost`、`WithWarning`、`WithCloseButton`、`WithOverlayClose` 描述，不在业务代码里拼完整弹窗视觉
- 只需要 bool 结果时用 `ShowDialogAsync`；需要区分确认、取消、遮罩/关闭按钮消失时用 `ShowDialogResultAsync`
- 关闭按钮和遮罩点击是弹窗策略的一部分，不能散落在页面脚本里单独监听

## 资产与图集策略

- 散图是作者真源
- `SpriteAtlas` 是运行时打包方案
- 不把手工 Atlas 大图当结构和训练真源
- 旧参考、旧 Prefab、旧 SpriteAtlas、过期 `.meta` 统一归档到 `Arts/V1/UI/Reference/`
- 禁止直接从 Atlas 大图里挑一块 sprite 伪装成 Common 控件；控件必须来自正式 Prefab 或新增正式 Common 组件。

## 验收

每次正式生成或修改 UI 后都要完成：

1. 结构检查
2. 绑定检查
3. 真实点击链路检查
4. 最小相关 `TestRun`
5. 需要时截图/录屏验收

禁止只看“生成成功”就认为页面完成。

### 新页面验收补充

- `TestRun` 通过只代表步骤执行成功，不代表画面符合预期；必须打开关键帧或录屏检查是否进入了目标页面
- 对入口类改动，录屏必须覆盖入口可见、点击入口、目标页打开三个阶段；如果关键帧只停留在上一个页面，应视为入口验收失败
- 对全屏页、弹窗页、HUD 子页分别检查 Root 拉伸、Safe Area、遮挡、Raycast 和返回路径
- 对可选表现项，例如音效、VFX、浮字、引导提示，缺配置时要区分“必需配置缺失”和“可选表现未配置”；可选项不应刷红错，必需项应 Fail-Fast
- 验收截图或录屏中出现非目标画面、黑屏、旧页面或第三方窗口污染时，不得只因为用例结果为 Passed 就交付

## 清理目标

本 runbook 生效后，旧 `UI Command 生成` 已退出工程主线：

- 禁止新增页面级或 Common 级 Prefab 重写工具。
- 已有正式 UI 资源只能以 `Prefab` 为结构真源直接增量编辑。
- 自动化入口统一收敛为 `FormalUIPrefabValidation`、真实点击链路、截图和录屏验收。
