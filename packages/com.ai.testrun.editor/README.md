# AI TestRun Editor 自动化

TestRun 自动化的 Editor 侧辅助 package。

本 package 用于提供可复用的 Editor 自动化原语，例如 batch/live runner、command inbox 集成、报告导出和截图/录屏服务。

## P0 用法

默认验证采用数据驱动，读取：

`Docs/Data/TestRun/Framework/testrun-package-smoke.json`

在仓库根目录运行：

```bash
python Tools/testrun_cli.py batch
```

命令会写入：

- `Generated/Reports/TestRun/<yyyyMMdd_HHmmss_topic>/TestRunEditModeResults.xml`
- `Generated/Reports/TestRun/<yyyyMMdd_HHmmss_topic>/TestRunEditModeResults.json`
- `Generated/Reports/TestRun/<yyyyMMdd_HHmmss_topic>/UnityTestRunEditMode.log`
- `Generated/Reports/TestRun/<yyyyMMdd_HHmmss_topic>/run-info.json`

运行 batchmode 前，脚本会检测当前 Unity 工程是否已经打开。如果已打开，默认拒绝 batchmode，以避免工程锁和 Editor 实例冲突。只有明确知道冲突安全时，才使用 `--allow-batch-when-project-open`。

C# 测试只用于 framework 自测和新增 command handler 原语。普通场景 case 应尽量表达为 JSON request。

## Live Editor 桥接

当 Editor 已打开时，现有 editor protocol inbox 可以运行 JSON TestRun request：

- Command：`testrun.runRequest`
- Request 字段：`requestPath`
- 输出：`Generated/Reports/TestRun/<yyyyMMdd_HHmmss_requestId>/`
- 辅助脚本：`Tools/testrun_cli.py send-live-request`

项目侧 inbox 通过反射调用 `AIEditorLiveTestRunBridge`，因此 `Assembly-CSharp-Editor` 不直接依赖 package 实现类型。

## 内置 JSON Commands

- `testrun.assertProtocol`：校验 request schema、协议版本和 request id。
- `testrun.ping`：最小连通性检查。
- `editor.assertPathExists`：校验文件或目录路径；`Assets/...` 从 Unity 工程解析，其它相对路径从 workspace root 解析。
- `editor.assertSceneExists`：校验 Unity scene asset 路径，例如 `Assets/Bootstrap.unity`。
- `editor.openScene`：在 Editor 中打开 Unity scene asset 路径。
- `editor.enterPlayMode`：请求进入 PlayMode。
- `editor.exitPlayMode`：请求退出 PlayMode。
- `editor.processInbox`：处理现有项目 editor protocol inbox。
- `editor.invokeStatic`：通过 `TypeName::MethodName` 调用 public static 方法；方法可以无参数，也可以有一个 `string argsJson` 参数。
- `capture.screenshot`：请求截图并作为 result artifact 附加。
- `capture.video`：支持协议探测、Recorder-backed batch `oneShot` 和 live-editor `begin/end` 录制；如果未安装 `com.unity.recorder`，该 step 会显式 skip。

## 视频录制状态

当前状态：

- `TestRunArtifactRef` 已支持用于视频 metadata 的 `metadataJson`。
- `capture.video` 已注册为内置 command。
- Editor package 通过反射检测是否安装 `Unity Recorder`，因此在添加 `com.unity.recorder` 前也能编译。
- 默认 smoke 只让 `capture.video` 运行在 `probe` 模式，保持普通 batch smoke 轻量，避免产生重型视频 artifact。
- 针对 `Docs/Data/TestRun/Framework/testrun-video-smoke.json` 这类专用视频 request，已实现 Recorder-backed batch `oneShot` 录制。
- 异步视频 batch request 运行时不带 `-nographics`，视频输出到 `Generated/Reports/TestRun/<run>/Artifacts/Video/`，录制完成后输出正常 XML/JSON TestRun 结果文件。
- Live editor `begin/end` 已支持 `Packages/com.ai.testrun.editor/Tests/EditMode/Data/testrun-live-video-begin.json` 和 `Packages/com.ai.testrun.editor/Tests/EditMode/Data/testrun-live-video-end.json` 这类 request。
- Live `begin` 要求 Editor 已经处于 PlayMode；后续带 `action=end` 的 live request 会停止 Recorder、完成文件写入，并在 TestRun result 中输出视频 artifact。

## Live 视频录制编排

当 Unity Editor 已打开，并且希望单条命令完成进入 PlayMode、启动 Recorder、可选执行录制期间 JSON request、停止 Recorder、退出 PlayMode 时，使用仓库级辅助命令：

```bash
python Tools/testrun_cli.py live-capture --record-seconds 5
```

录制期间可选执行的场景 request：

```bash
python Tools/testrun_cli.py live-capture --during-request-path Docs/Data/TestRun/Battle/battle-fast-smoke-p0.json --record-seconds 2
```

该辅助命令会把临时 request 写入 `Generated/TestRun/LiveVideoRequests/`，通过 `Generated/EditorProtocol/inbox/` 入队，等待 `Generated/EditorProtocol/results/`，并把所有报告和 artifact 保留在 `Generated/Reports/TestRun/`。

分辨率行为：

- 如果省略 `--width` / `--height`，录制跟随当前项目 Game view 尺寸。
- 如果提供 `--width` / `--height`，录制使用显式覆盖值。
- 如果使用 `--open-project-if-needed`，脚本会打开 Unity，等待 editor HTTP server ready，执行录制流程，并在清理后关闭 Editor。
- 脚本默认恢复 EditMode。如果开始前 Editor 不在 PlayMode，脚本会在录制后退出 PlayMode，并恢复此前 active scene 路径。

## 扩展 Commands

新增 C# command 原语时，实现 `IAIEditorTestRunStepHandler`，并通过 `AIEditorTestRunStepRegistry.Register(...)` 注册。

具体测试 case 应尽量保留在 JSON 中；C# 只用于可复用原语，不用于一次性场景定义。
