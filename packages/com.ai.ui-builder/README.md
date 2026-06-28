# com.ai.ui-builder

`com.ai.ui-builder` 是仅 Editor 使用的辅助 package，用于直接维护 UGUI Prefab。

它用于支持当前项目的 UI 生产主线：

- 直接创建或增量修改正式 Prefab。
- 保持 Prefab 作为结构真源。
- 提供 RectTransform、布局、Prefab 实例化和校验的低层助手。

它不得用于承载：

- 页面专属 UI 生成器。
- 每个 Screen 一套的 `Command` 重建脚本。
- 整屏覆盖流程。
- `screen.json -> prefab` 生产路径。

允许职责：

- 低层 UGUI helper 函数。
- 语义分析辅助。
- 校验辅助。
- 仅用于迁移的一次性工具。

禁止职责：

- `HomeLobby` 页面覆盖入口。
- `LanLobby` 页面覆盖入口。
- `RewardResult` 页面覆盖入口。
- 任意业务页面专属 builder 入口。

Authoring 策略由以下文档定义：

- `standards/ui-prefab-direct-authoring.md`
