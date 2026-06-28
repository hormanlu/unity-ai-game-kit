# 工作区指南

本项目由 Unity AI Game Kit 创建。

## 默认工作流

1. 先读 `Docs/README.md`，确认当前项目真源。
2. 根据任务只读取相关的设计、技术、数据或工具文件。
3. 修改真实项目文件，不优先创建临时过程文档。
4. 运行最小但有效的验证。
5. 只有当结论需要长期保留时，才更新长期标准或真源文档。

## 工程规则

- 保持改动小步、可验证、可回滚。
- 优先复用 package 能力，不在项目内重复造基础设施。
- 游戏专属逻辑不得放进可复用的 `com.ai.*` packages。
- 不允许通过硬编码 id、关卡名、技能名或测试名绕过缺失模型。
- 除非用户要求，或内容会成为长期真源，否则不要创建一次性过程文档。
- 生成报告、截图、视频和临时请求统一放到 `Generated/`。
- 不要删除 `Generated/README.md` 和 `Generated/.gitkeep`；它们用于稳定保留 AI 临时产物目录。
- 如果 Generated 产物是当前任务的验证证据，最终报告中必须给出路径。

## Unity 规则

- Runtime 代码放在 `Game/UnityProject/Assets/Scripts/Runtime/`。
- Editor-only 代码放在 `Game/UnityProject/Assets/Scripts/Editor/`。
- 项目专属原始/导入资产放在 `Game/UnityProject/Assets/Res/`，按资源类型或业务域细分。
- 所有处理后的 Prefab 成品统一放在 `Game/UnityProject/Assets/Res/Prefabs/`，再按 `Characters`、`UI`、`VFX`、`Environment`、`Scene`、`Gameplay`、`Shared` 分类。
- 项目级 Shader/ShaderGraph 单独放在 `Game/UnityProject/Assets/Shaders/`，不要散落在 Prefab、Material 或业务目录。
- `Game/UnityProject/Assets/Resources/` 只放启动兜底资源，不作为常规资源目录。
- 可复用的运行时或编辑器基础设施应反哺到 Unity AI Game Kit packages。
- Unity 工程根目录是 `Game/UnityProject/`。
- 默认 Bootstrap 场景是 `Game/UnityProject/Assets/Bootstrap.unity`。

## Git 规则

- `.gitignore` 默认忽略 Unity 生成目录和 `Generated/` 临时产物。
- `.gitattributes` 已为常见 Unity 二进制资源配置 Git LFS。
- 如果仓库启用 LFS，推送前应确认本机已执行过 `git lfs install`。
- 大型美术、音频、视频、模型、bundle 和 `.bytes` 不应直接作为普通 Git blob 提交。
- 未经用户明确确认，不执行 `git commit`、`git push`、tag 推送或远端分支修改。
- GitHub 推送默认走 SSH；macOS 使用 `~/.ssh/github_mac`，Windows 使用 `~/.ssh/github`，特殊机器通过参数或 `GIT_SSH_COMMAND` 显式传入 key。
- 如果项目存在 `.gitmodules`，先提交并推送子仓，再提交主仓子模块指针；如果没有 `.gitmodules`，跳过子仓流程。
- 不读取、不输出、不提交任何 SSH 私钥内容。

## 标准文档

中大型改动前，读取 kit 仓库 `standards/` 下的相关文件：

- `package-boundaries.md`
- `unity-code-generation.md`
- `feature-implementation-flow.md`
- `testrun-automation.md`
- `ui-prefab-direct-authoring.md`
- `data-pipeline.md`
- `git-submodule-sync.md`
- `unity-engineering-guidelines.md`
- `common-pitfalls.md`

## Data Pipeline

- CSV/proto 真源放在 `Docs/Data/Tables/` 和 `Docs/Data/Proto/`。
- 使用 `Tools/ProtoDataPipeline/protodata_cli.py build-gamedata` 生成 `GameData/Bytes/`，再同步到 `Assets/StreamingAssets/GameData/`。
- 不要手改 `GameData/Bytes/`、`Generated/ProtoDataPipeline/` 或 `Assets/Scripts/Generated/` 里的生成产物。

## Render Pipeline

- 模板默认使用 URP，禁止切回 Built-in Render Pipeline。
- URP 资产统一放在 `Assets/Settings/RenderPipeline/`。
