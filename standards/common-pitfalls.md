# 常见问题与环境坑（FAQ）

本文件沉淀 Unity + AI 自动化开发过程中反复出现的常见问题与简要答案，避免重复踩坑。

## 使用原则

- 只记录对后续项目协作有复用价值的问题。
- 答案保持简洁，必要时链接到正式 standards 或技术文档。
- 未确认的问题可以先记录为待补充，确认后再补完整答案。

## 工程与编辑器

- Unity 编辑器里看不到 AI 刚改的内容时，先确认编辑器打开的工程目录是否就是当前 `Game/UnityProject`，不要误开旧工作区；同时确认 AI 修改路径与 Unity `workspaceRoot` 一致。
- 同时引用 `System` 与 `UnityEngine` 后出现 `Object` 二义性编译错误时，显式写 `UnityEngine.Object`。
- 本地 `LIB` 环境变量指向不存在的 SDK/Kits 路径时可能出现 `CS1668` warning；这不是项目代码编译错误，但应在最终回复里说明。

## 资源与 Addressables

- Prefab、UI 或 Addressables 资源修改后 Play 模式仍显示旧内容时，优先确认 Addressables 使用 `Fast Mode`，避免旧 Bundle 或缓存干扰实时验证。
- Player 打包前如果已经显式执行过 Addressables 内容构建（`BuildPlayerPreflight.BuildAddressablesContent()`），则 Player build 阶段必须临时关闭 `BuildAddressablesWithPlayerBuild`，否则容易出现 catalog 与 bundle hash 不一致，进而在运行时触发 `RemoteProviderException`；统一通过 `BuildPlayerPreflight.BuildPlayerWithPreparedAddressables(...)` 处理并在打包后恢复原设置。

## TestRun / 自动化录制

- BatchMode 视频录制被截断时，通常是 `-executeMethod` 过早结束导致 Unity 退出；应使用 `AIEditorRecordService` 管理 Recorder 生命周期，等待导出完成后再退出。
- `Generated/EditorProtocol/inbox` 中存在未处理 JSON 但没有当前工程 Unity Editor 进程时，通常是旧 live-editor 队列残留；先确认无 TestRun / Player / Unity Editor 进程，再删除过期 inbox 请求或用 `Tools/testrun_cli.py batch --request-path ...` 重新跑对应 TestRun。
- Unity TestRun 在 `AssetDatabase Initial Refresh Start` 后长时间不进入测试，随后出现沙箱拦截错误（路径包含 Unity 全局日志，如 `Unity.Licensing.Client.log`、`Unity.Entitlements.Audit.log`，或 GPU 驱动状态文件）时，通常是沙箱拦截 Unity 全局日志/驱动状态写入；不要继续批量重试视频，先放行这些路径或切到已 ready 的 live-editor，再单条重试并即时复制 artifact。

## Git / 子模块

- Git 子模块与 GitHub SSH 推送流程统一维护在 `standards/git-submodule-sync.md`，这里不再重复记录。
