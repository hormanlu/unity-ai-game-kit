# TestRun 自动化执行 Runbook

> 适用范围：Codex / Trae / 本地 PowerShell 驱动 Unity 自动化测试。  
> 当前分支：`feature/testrun-automation-package`  
> 当前阶段：P0 / P1 交界，优先建设 JSON 数据驱动 TestRun。

## 1. 定位

Unity 本身已经提供 `Unity Test Framework / Test Runner`，本项目不替代它。

本项目的 `TestRun` package 是上层编排层：

- Unity Test Framework：负责底层 EditMode / PlayMode / NUnit 执行。
- `com.ai.testrun.core`：负责 JSON-first 的 request / result / step / artifact 协议。
- `com.ai.testrun.editor`：负责 Editor 自动化原语、JSON request 执行、XML/JSON 报告产物。
- 业务层：负责 Battle / UI / 资源等具体测试语义和断言原语。

原则：

- C# 写可复用能力：runner、handler、断言原语、少量框架自测。
- JSON 写具体用例：步骤编排、目标场景、输入、期望摘要。
- Proto 继续用于业务已有稳定契约，不强制替换为 JSON。

## 2. 默认验证

写或改长期 JSON 用例前，先读 `Docs/Data/TestRun/README.md`。该文件是用例结构、模式选择、timeout 预算和 Player 使用边界的真源。

维护 TestRun 基础设施时必须遵守：

1. 现有 TestRun 已能覆盖绝大多数常规测试场景；需求不满足时，优先补通用 command、handler、scope 或 CLI 能力，不允许用手写命令、手写 inbox、手动 report 绕过。
2. 队列、优先级、进程探测、timeout、窗口尺寸、report 目录、manifest 和 scope 属于基础设施，不能为单个 case 随意改；确需改动时必须说明影响面并跑最小验证。
3. 禁止新增测试名、视频名、关卡名、技能名特殊分支；测试差异必须通过 JSON 参数、registry、tag、payload 或通用 handler 表达。
4. 如果现状真的无法满足验收，必须主动补模型或明确阻塞点；不能假装跑过、不能退回不可复用的人工流程。
5. 新增或修改长期用例后，必须跑 `python Tools/testrun_cli.py lint-request --request-path <json> --strict`；历史 warning 可以分批治理，但新增用例不允许引入新的 manifest、timeout、Player 或视频证据 warning。

队列优先级固定由 CLI 策略推导，不允许伪造 priority 抢队列；同优先级按提交时间 FIFO，高优先级可以插到低优先级前，但不打断正在运行的任务：

| Priority | 操作 |
|---|---|
| `high` | 构建 / 打包：`python Tools/testrun_cli.py build windows --channel development`，直接运行 `Tools/build_cli.py` 也会转交统一队列 |
| `normal` | 短链路验证：`smoke`、`battle`、普通 `batch`、普通 `verify`、live-editor 专项、LAN Player 用例 |
| `low` | 长耗时或低优验证：`showcase`、`video`、`battle-vfx`、`verify --scope full/battle-showcase/player-runtime/runtime-e2e`、非 LAN Player |

等待队列 job 时采用“空转 3 分钟”策略：只要队列状态、运行 job、Unity phase、stdout 或报告持续变化，就继续排队；连续 3 分钟无可观测变化才放弃。确需更长空转窗口时，只能临时设置 `AI_TESTRUN_QUEUE_IDLE_WAIT_TIMEOUT_SECONDS` 并说明原因。

`dry-run` / `list` / `lint-request` / `queue doctor` 属于预检类操作，不启动 Unity、不进入队列；真正执行型命令不能借 dry-run 名义写副作用。

构建命名固定：Windows development 输出 `Game/UnityProject/Build/Windows/Development/UnityAIGameKitProject-development/UnityAIGameKitProject.exe`，macOS development 输出 `Game/UnityProject/Build/Mac/Development/UnityAIGameKitProject-development.app`。文档、日志和交接只写仓库相对路径，不写死本机盘符或绝对路径。Windows/macOS 禁止传 `--output-path` 随意改名，避免系统网络权限弹窗导致无人值守测试卡死。旧乱命名包先用 `python Tools/build_cli.py cleanup` 列出，确认无进程占用后再追加 `--delete` 删除；`cleanup` 会扫描 Windows/Mac 各 channel 下所有非标准目录，不限于 `UnityAIGameKitProject*` 前缀。

日常开发不要默认跑完整冒烟。先按影响域选择最小验证集合：

```bash
python Tools/testrun_cli.py battle --case formal --timeout-seconds 180
python Tools/testrun_cli.py verify --scope battle-ui --dry-run
python Tools/testrun_cli.py verify --scope battle-ui --timeout-seconds 240
```

当前内置 scope：

| Scope | 适用改动 | 默认内容 |
|---|---|---|
| `framework` | TestRun 协议、handler、runner | framework JSON smoke + `AI.TestRun.Tests` |
| `battle-formal` | Phase 1 正式战斗单点改动 | `battle formal`，从 HomeLobby 正式入口参数进入 5x5 并自动跑到完整结束 |
| `battle-ability` | 战斗能力表、trigger / target / effect runtime | 400 能力 registry + semantic matrix |
| `battle-core` | 战斗规则、Replay、确定性 | `battle formal` + `battle replay` + 400 能力 registry / semantic matrix |
| `battle-ui` | Battle UI、飘字、场景表现 | `phase1-formal-screens` + `battle formal` |
| `ui` | UI prefab / screen / registry | formal screens + HomeLobby redesign |
| `save` | 存档、PlayerData、proto | `AI.GameKit.Tests` |
| `showcase` | 主城巡检、整体验收 | `home-tour` |
| `player-runtime` | LAN 联机、多 App 实例、Runtime Driver 本身改动 | packaged app ping + Runtime Driver 冒烟，需显式传 `--app-path` |
| `runtime-e2e` | 打包后端到端收口 / 用户明确要求 | packaged app 主流程，需显式传 `--app-path`，低优先级 |
| `full` | 收口前或跨模块大改 | 项目测试 + UI + battle win/lose + home-tour |

只有跨模块收口、提交前高风险确认、或用户明确要求完整验收时，才跑 `verify --scope full`。
当前默认原则：除 LAN 联机、多 App 实例、Runtime Driver 本身验证外，不为普通单人战斗、UI、截图或录屏打包 Player。`runtime-e2e` 成本高且依赖本地打包产物，不作为日常默认验证；只有打包链路、Runtime Driver、跨系统流程收口或用户明确要求端到端时才运行。

战斗改动默认按三层推进：

1. 先跑单点专项。战斗规则切片优先跑对应小 case，例如敌方压力先跑 `python Tools/testrun_cli.py battle --case pressure --timeout-seconds 120`；正式入口闭环再跑 `python Tools/testrun_cli.py battle --case formal --timeout-seconds 180`。`formal` 使用正式入口首关 `stage_yellow_turban_01`，进入 Phase 1 5x5 战斗并自动跑到完整结束。
2. 涉及能力表、trigger、target rule、effect runtime 时先跑：`python Tools/testrun_cli.py verify --scope battle-ability --timeout-seconds 300`。
3. 涉及确定性、Replay 或规则底层时再跑：`python Tools/testrun_cli.py verify --scope battle-core --timeout-seconds 300`。
4. 专项稳定、需要纳入提交前门禁时，再把对应 JSON case 加进更高层 scope；不要因为改了一个战斗表现项就默认跑 200+ 条全项目测试。

从仓库根目录执行：

```bash
python Tools/testrun_cli.py smoke --timeout-seconds 240
```

默认读取：

```text
Docs/Data/TestRun/Framework/testrun-package-smoke.json
```

成功时应输出：

```text
Generated/Reports/TestRun/<yyyyMMdd_HHmmss_中文测试主题>/TestRunEditModeResults.xml
Generated/Reports/TestRun/<yyyyMMdd_HHmmss_中文测试主题>/TestRunEditModeResults.json
Generated/Reports/TestRun/<yyyyMMdd_HHmmss_中文测试主题>/UnityTestRunEditMode.log
Generated/Reports/TestRun/<yyyyMMdd_HHmmss_中文测试主题>/run-info.json
```

当前 smoke 预期：

```text
total=7 passed=7 failed=0
```

## 3. 框架自测

少量 C# NUnit 测试只验证框架原语，不承载大量业务用例。

```bash
python Tools/testrun_cli.py batch --timeout-seconds 240 --assembly-name AI.TestRun.Tests
```

当前预期：

```text
total=4 passed=4 failed=0
```

## 4. 自定义 JSON 用例

用 `--request-path` 指向任意 JSON request：

```bash
python Tools/testrun_cli.py batch --request-path path/to/request.json --topic "中文测试主题" --timeout-seconds 240
```

当 batch 遇到当前 Unity 工程已被其它任务占用时，默认继续走 TestRun queue 等待前序任务释放，不要临时切到 `send-live-request` / inbox。队列子任务会在 `AI_TESTRUN_QUEUE_PROJECT_BUSY_WAIT_SECONDS` 指定时间内持续等待和重试，默认 3 分钟；只有用户明确要求 live-editor 路径，或目标用例本身必须依赖已打开 Editor 时，才使用 live request。

录屏类用例必须优先走正式运行时游戏流程：从 Bootstrap / HomeLobby 等真实入口启动，再通过正式按钮、运行时路由和业务状态推进画面。不要再为了看 UI 直接录 OverlayUI、孤立 Canvas 或静态 Prefab 预览；静态 Prefab 预览只用于定位布局，不作为最终录屏验收。不要因为 EditMode 步骤不能直接调用 runtime command，就绕到 inbox；应把运行时动作封装到可复用的 Editor 自动化入口。只有 LAN 联机、多 App 实例、Runtime Driver 本身或用户明确要求打包验收时，才改用 Player Runtime Driver。

`capture.video` 的 Passed 只代表录制流程完成，不代表画面正确。提交录屏验收前必须检查 `frameCaptureSeconds` 生成的关键帧或 MP4：确认画面进入目标场景/目标页面，确认入口点击真的发生，确认没有停留在旧页面、黑屏或录到无关窗口。

正式入口 Tour 录屏如果需要证明从 HomeLobby 开始，`prepare` 步骤应配置 `recordStartSignalKey`，`capture.video` 步骤应配置对应 `startSignalKey`。自动化必须先回到 HomeLobby 并停留可见，再发 start signal 和点击第一个按钮；长期用例还应在 `logRequiredPatterns` 中断言 start signal、正式按钮链和胜利完成信号，在 `logForbiddenPatterns` 中禁止直入战斗、漏按钮、等待按钮超时、抽帧失败和 Recorder 启动失败。

`ffmpeg` 是录屏抽帧和运行时帧序列转码的标准工具。`Tools/testrun_cli.py` 在 macOS 上发现缺失时会优先通过 Homebrew 自动安装，并把安装路径注入 Unity batch 的 `PATH`；如果自动安装失败，视频验收不能只提交 MP4，应先修复 `ffmpeg` 环境或显式说明只能用备用抽帧方式检查。

Batch 与 Live Inbox 的关系：

1. 普通 JSON request 的业务执行模型应一致：两者最终都消费同一份 request、同一组 step command、同一套 editor handler / 业务 handler。
2. 两者的环境不完全一致：`batch` 是独立 Unity batchmode 进程，默认更干净；`live` 复用当前已打开 Editor，继承当前场景、PlayMode、窗口、加载资源和用户操作残留。
3. 长期验收和 manifest 用例默认以 `batch` 为准；`live` 只用于依赖打开 Editor / PlayMode 的专项调试、交互录制或用户明确要求的现场复现。
4. 不允许因为 batch 排队、工程锁或启动慢，就改走 live 并宣称等价通过；必须用 live 时，在回复里说明 live 前置状态和不能用 batch 的原因。
5. 如果同一 JSON 在 batch 与 live 下业务结果不同，优先排查 handler 是否依赖隐式 Editor 状态；差异应通过 JSON `argsJson`、显式前置 step、registry、tag 或 payload 表达。
6. Live 执行 `testrun.runRequest` 时，如果当前 Editor 已在 PlayMode，必须先给用户 30 秒确认弹窗；用户点击拒绝则本轮失败，用户无响应或没有明确拒绝则进入自动跑测模式。
7. 后续需要补 `batch-live-parity` 专项命令，验证同一 request 在 batch 与“干净 HomeLobby live”下的归一化结果一致。

录屏与抽帧验收规则：

1. 静态 Prefab、布局、Addressables、registry 优先用静态校验或截图，不录长视频。
2. UI 跳转、点击链路、弹窗、战斗动作、VFX、镜头、飘字和 LAN 同步需要短视频时，必须从正式运行时游戏入口推进，并同步产出关键帧或帧序列；不能用只包含 OverlayUI 的临时录制代替正式流程。
3. `capture.video` 必须配置语义明确的 `frameCaptureSeconds`，覆盖开始态、输入后、动效峰值、结果态；不要写无法解释的随意秒数。
4. Player / LAN 视频优先用 `runtime.captureFrameSequence`，不使用桌面窗口裁剪。
5. 能用业务完成信号时优先使用 `stopSignalKey` + `stopSignalTailSeconds`；需要证明录制起点时同时使用 `startSignalKey`，`durationSeconds` 只作为安全上限。
6. 提交视觉验收时必须给用户可点击的视频和关键帧 artifact，并说明人工检查了哪些关键画面；不能只报告 TestRun Passed。

新增长期用例的固定流程：

1. 先选模式：默认 Editor batch；只有 LAN 联机、多 App 实例、Runtime Driver 本身或用户明确要求打包验收时才选 Player；只有用例依赖已打开 Editor 状态时才选 live inbox。
2. 先查现有 case：优先复用 `Docs/Data/TestRun/testrun_manifest.json`、`verify --scope` 和相近 JSON，不复制一份只改少数字段的长期用例。
3. 再写 JSON：从 `Docs/Data/TestRun/README.md` 的最小结构开始，给每个 step 设置短 timeout，禁止几十分钟级 timeout。
4. 再补 handler：缺业务动作时实现通用 command/handler，JSON 传数据；禁止在 CLI、handler 或测试里写具体用例名/关卡名/视频名特殊分支。
5. 最后挂入口：长期有效才加入 manifest 或 verify scope；探索性复现不进入长期清单。

日常固定入口优先使用 `verify --scope`。需要单独定位时再使用短命令：

```bash
python Tools/testrun_cli.py verify --scope battle-ui
python Tools/testrun_cli.py smoke
python Tools/testrun_cli.py battle --case win
python Tools/testrun_cli.py battle --case lose
python Tools/testrun_cli.py battle --case replay
python Tools/testrun_cli.py video --mode batch
python Tools/testrun_cli.py video --mode live --action full
python Tools/testrun_cli.py visual-quality --self-test --strict
python Tools/testrun_cli.py visual-quality --latest-test-run --profile battle-vfx --strict
python Tools/testrun_cli.py battle-vfx --dry-run
python Tools/testrun_cli.py battle-vfx --limit 3 --continue-on-failure --timeout-seconds 180
python Tools/testrun_cli.py player --app-path /path/to/UnityAIGameKitProject.app --request-path Docs/Data/TestRun/Player/player-runtime-ping.json --quit-on-complete
python Tools/testrun_cli.py report --open-latest
```

最小结构：

```json
{
  "schema": "ai.testrun.request",
  "protocolVersion": "0.1.0",
  "requestId": "custom-smoke",
  "projectName": "UnityAIGameKitProject",
  "executionMode": 1,
  "suite": "Custom.Smoke",
  "target": "Custom JSON request",
  "timeoutMs": 30000,
  "steps": [
    {
      "stepId": "protocol-valid",
      "command": "testrun.assertProtocol",
      "target": "",
      "argsJson": "",
      "timeoutMs": 1000
    }
  ]
}
```

## 5. 当前内置命令

- `testrun.assertProtocol`：校验 request schema、协议版本和 requestId。
- `testrun.ping`：最小连通性测试。
- `runtime.appState`：打包 App Runtime Driver 状态探测，返回平台、场景、GameFlow 和 UI 状态。
- `runtime.quit`：请求打包 App 退出。
- `project.openHomeLobby`：运行时请求打开 HomeLobby，用于打包 App 项目链路冒烟。
- `project.battlePrepPreview`：运行时生成出征整备预览并可要求 ready。
- `project.powerCodexSummary`：运行时读取威能法典 ViewModel，支持 `sourceType`、`statusFilter`、`searchText`、`showDeveloperRows` 和 `minEntries`。
- `project.enterBattle`：运行时从当前整备上下文进入战斗场景并等待 `BattleBoardRuntimeController` ready。
- `project.assertBattleReady`：运行时断言战斗棋盘已创建，支持校验宽高。
- `project.submitBattleDirections`：运行时向 `BattleBoardRuntimeController` 提交方向序列，等待表现队列结束并断言回合 / 移动推进。
- `project.assertBattleRuntimeState`：运行时断言战斗回合、移动数和 BattleRecord 输入命令数，用于打包 App 战斗输入覆盖。
- `runtime.captureScreenshot`：运行时截图并以 `TestRunArtifactRef` 回传 PNG artifact。
- `runtime.captureFrameSequence`：运行时内部帧序列录制，支持 `begin/end/status`；默认同时捕获 Unity `AudioListener` 最终混音为 `audio.wav`。Player 侧工具会把 `ScreenshotSequence` 与 WAV 自动编码 / 合成为 mp4，避免桌面裁剪被窗口遮挡污染，也避免只录画面不录声音。
- `editor.assertPathExists`：校验文件或目录是否存在。
- `editor.assertSceneExists`：校验 Unity scene asset 是否存在。
- `editor.openScene`：打开 Unity scene asset。
- `editor.enterPlayMode`：请求进入 PlayMode。
- `editor.exitPlayMode`：请求退出 PlayMode。
- `editor.processInbox`：处理现有 `Generated/EditorProtocol/inbox` 请求。
- `editor.invokeStatic`：通过 `TypeName::MethodName` 调用业务层 public static 方法，用于把业务 smoke 原语留在业务层。
- `capture.screenshot`：请求截图并返回 artifact 引用。
- `capture.video`：支持协议探测和基于 Unity Recorder 的 batch `oneShot` 录制；视频验收用例可通过 `frameCaptureSeconds` 同步产出过程截图帧。
- `visual-quality`：CLI 后处理能力，对视频或帧序列做黑屏、白屏、重复帧、静止区间、运动强度和事件窗口动态检查，输出机器可读质量摘要。
- `battle-vfx`：批量运行核心 Battle VFX showcase 视频，逐条执行 `visual-quality --profile battle-vfx --strict`，并在 `Generated/Reports/BattleVfx/<timestamp>/` 输出 `battle-vfx-summary.json` 与 `battle-vfx-summary.md`。

## 6. Player Runtime Driver

Phase 1.5 起，打包 App 使用 Runtime Driver 连接外部轻量 HTTP server。Editor、Windows、macOS、Android 应复用同一套 JSON request / result 协议；差异只允许存在于 driver 和传输层。

当前 Player 是低优先级验证路径：只有 LAN 联机、多 App 实例、Runtime Driver 本身、平台差异或用户明确要求打包验收时才使用。普通 UI、单人战斗、截图、非联机录屏默认走 Editor batch，不新增 `Docs/Data/TestRun/Player/` 用例。

Windows 下 `player` 默认以 `320x240` 启动，并固定移动到屏幕左上角 `16,16`，避免遮挡其它工作；需要特殊尺寸时才显式传 `--screen-width` / `--screen-height` / `--window-x` / `--window-y`。

CLI 启动 server 并自动启动 macOS / Windows 包：

```bash
python Tools/testrun_cli.py player \
  --app-path /path/to/UnityAIGameKitProject.app \
  --request-path Docs/Data/TestRun/Player/player-lan-ui-host-4p-flow.json \
  --topic "Player-lan-ui-host-4p-flow" \
  --quit-on-complete \
  --timeout-seconds 180
```

Runtime Driver scope 示例：

```bash
python Tools/testrun_cli.py verify --scope player-runtime --app-path /path/to/UnityAIGameKitProject.app --timeout-seconds 180
python Tools/testrun_cli.py verify --scope runtime-e2e --app-path /path/to/UnityAIGameKitProject.app --timeout-seconds 240
```

Player Runtime Driver 每次运行会在报告目录落：

```text
Generated/Reports/TestRun/<yyyyMMdd_HHmmss_topic>/TestRunPlayerResults.json
Generated/Reports/TestRun/<yyyyMMdd_HHmmss_topic>/player-summary.json
Generated/Reports/TestRun/<yyyyMMdd_HHmmss_topic>/PlayerTestRun.log
Generated/Reports/TestRun/<yyyyMMdd_HHmmss_topic>/run-info.json
Generated/Reports/TestRun/<yyyyMMdd_HHmmss_topic>/artifacts/
```

其中 `player-summary.json` 汇总 status、step 计数、失败 / skipped / inconclusive 步骤、artifact 路径和诊断文件位置；CLI 也会在终端打印 `LATEST_REPORT_DIR`、result、summary、Player log 和截图 artifact。失败或超时时，优先查看 `player-summary.json`、`TestRunPlayerResults.json`、`PlayerTestRun.log` 和 `artifacts/`。

只启动轻量 server，手动或设备侧启动 App：

```bash
python Tools/testrun_cli.py player \
  --no-launch \
  --request-path Docs/Data/TestRun/Player/player-runtime-ping.json \
  --topic "Player-runtime-ping-device" \
  --host 0.0.0.0 \
  --timeout-seconds 180
```

App 启动参数：

```bash
-aiTestRunServer http://127.0.0.1:<port>/ai-testrun -aiTestRunClient <client-id> -aiTestRunArtifactRoot <report-dir>/artifacts
```

可选参数：

```bash
-aiTestRunPollSeconds 1
-aiTestRunQuitOnComplete
```

新增业务验收时，优先在运行时注册通用 `runtime.*` 或项目业务命令，不在 CLI 或平台层硬编码具体关卡 / 用例逻辑。

## 7. Live Editor Inbox

当当前 Unity 工程已经打开，或用例必须依赖打开的 Editor/PlayMode 时，不应默认抢占 batchmode。

Live Editor 路径继续复用现有 inbox：

```text
Generated/EditorProtocol/inbox
Generated/EditorProtocol/results
```

当前新增命令：

```text
testrun.runRequest
```

可用脚本投递请求：

```bash
python Tools/testrun_cli.py send-live-request --request-path Docs/Data/TestRun/Framework/testrun-package-smoke.json
```

请求字段：

```json
{
  "protocolVersion": "0.1.0",
  "projectName": "UnityAIGameKitProject",
  "workspaceRoot": "E:/AI/AIProject",
  "requestId": "live-testrun-smoke",
  "command": "testrun.runRequest",
  "requestPath": "Docs/Data/TestRun/Framework/testrun-package-smoke.json",
  "token": ""
}
```

执行后，TestRun 报告仍写入：

```text
Generated/Reports/TestRun/<yyyyMMdd_HHmmss_requestId>/
```

## 8. 扩展方式

新增通用命令：

1. 在 `com.ai.testrun.editor` 内实现 `IAIEditorTestRunStepHandler`。
2. 通过 `AIEditorTestRunStepRegistry.Register(...)` 注册，或加入默认 registry。
3. 在 JSON 用例里通过 `command` 调用。

新增业务命令：

- Battle 业务命令放业务层，例如 `battle.fastScenario`、`battle.assertSnapshot`。
- UI 业务命令放业务层，例如 `ui.openScreen`、`ui.assertPanelVisible`。
- package 层只保留通用能力，不承载业务规则。

## 9. Codex 使用建议

不要把本 runbook 理解成“每次改动都必须全量跑冒烟”。

调度约定：

- `Tools/testrun_cli.py` 的执行型命令默认进入本地 TestRun 单队列，包括 `smoke`、`battle`、`showcase`、`verify`、`video`、`batch`、`player`、`send-live-request` 和 `live-capture`。
- 队列根目录为 `Generated/TestRun/Queue/`，每个 job 会生成 `state.json` 和 `stdout.log`；提交窗口默认等待自己的 job 完成，并返回真实退出码。
- 调度采用跨进程文件锁，同一时间只运行一个 TestRun job，避免多个 AI 窗口同时抢 Unity 工程锁或 live-editor 状态。
- 不需要常驻服务。任何提交窗口都会尝试顺手 drain 队列；如果已有窗口在执行，其它窗口会等待自己的 job 状态完成。
- `verify --dry-run` 默认不入队，因为它不占用 Unity；如需验证队列本身，可显式使用 `queue submit -- verify --scope framework --dry-run`。
- 可用 `--queue-priority high|normal|low` 调整排队优先级；相同命令已在队列中时会复用已有 active job，避免重复提交长任务。
- job 运行时会记录子进程 PID；`queue cancel <job-id>` 可取消 queued 或 running job，running job 会请求终止子进程树。
- 调度器心跳丢失时，旧 running job 会标记为 `stale`，并尝试终止记录到的子进程，避免半死进程长期占锁。
- 失败 job 会在 `state.json` 写入 `failureSummary`，包含退出码、报告目录和 stdout 尾部。
- 队列历史默认只保留最近 100 个终态 job，避免 `Generated/TestRun/Queue/jobs/` 无限累积。
- 只有明确要绕过调度定位问题时才追加 `--no-queue`，或设置环境变量 `AI_TESTRUN_QUEUE_BYPASS=1`。日常不要绕过队列。
- 查看队列：`python Tools/testrun_cli.py queue status --active`。
- 查看机器可读状态：`python Tools/testrun_cli.py queue status --json`。
- 等待任务：`python Tools/testrun_cli.py queue watch <job-id>`。
- 取消任务：`python Tools/testrun_cli.py queue cancel <job-id>`。
- 手动提交命令：`python Tools/testrun_cli.py queue submit -- battle --case formal --timeout-seconds 180`。

推荐判断：

- 小改动、文案、低风险局部调整：可以不跑，或只跑静态检查/相关脚本。
- 修改某个 handler、runner 或协议模型：只跑默认 JSON smoke 和相关框架自测。
- 大型重构、核心功能开发、跨模块改动：完成后应补充该模块有长期价值的测试用例，并运行相关测试集。
- 探索性、一次性排查、临时复现用例：可以临时跑，但不应默认沉淀进长期测试集。
- 只有能长期降低回归风险、维护成本合理、语义稳定的用例，才进入 JSON request 或 C# 框架自测。

Codex 执行建议：

- 改动代码后，优先选择“最小相关测试”，不要无脑全量跑。
- 任务完成后，按任务类型判断是否需要补充可视化证据：静态 UI / Prefab / Atlas / 布局类结果优先给截图；动画、交互流、场景切换、玩法移动类结果优先给短视频。
- 如果截图或视频会显著帮助判断效果，应通过 TestRun 或当前可用的 Unity/browser 自动化路径生成；如果自动化捕获失败，明确说明阻碍并给出可替代的 artifact、日志或本地参考图。
- 每次运行 TestRun 后，只要报告中产生了视频或图片 artifact，最终回复必须把对应本地文件以可点击链接发给用户查看；视频优先给 `Artifacts/Video/*.mp4`，图片优先给关键 `Artifacts/Frames/*.png` 或截图 artifact，不允许只口头描述或只给不可点击路径。
- `visual-quality` 默认不运行；只有用户明确提出“视频质量”“视觉验收”“跑 visual-quality”“严格视觉分析”等意图时才启用。普通效果调试默认采用录屏 / 抽帧 / 日志的简易方式，避免把矩阵视频中的静止等待段误判为失败。
- 视频类验收不要只看最终结果。优先在 `capture.video` 的 `argsJson` 中配置 `frameCaptureSeconds`，例如 `"frameCaptureSeconds":"2,4,6"`，让 TestRun 在同一报告目录的 `Artifacts/Frames/` 下产出多张过程帧，用于检查动效、特效、镜头、UI 遮挡和中途状态。
- 录屏时长不要手工盲猜。自动化步骤能判断流程完成时，应在准备步骤和 `capture.video` 中配置同一个 `stopSignalKey`，并设置 `stopSignalTailSeconds` 为 1-2 秒左右。此时 `durationSeconds` 只作为安全上限，Recorder 会在测试动作完成后保留尾巴并提前停止。
- 跑 batchmode 前，脚本会检测当前工程是否已被 Unity 打开；如果已打开，默认拒绝 batchmode，避免工程锁和实例冲突。
- Windows 下该检测必须读取 Unity 进程 CommandLine，并优先匹配 `-projectPath` / 当前工程路径；不能只用 `tasklist` 的进程名结果，否则会把已打开的当前工程误判为其它 Unity 进程。
- 如果 batchmode 已经启动但失败退出，脚本会重新探测当前工程 Unity 进程；发现当前工程仍被打开或卡在半启动状态时，自动关闭该工程对应的 Unity 进程，再输出日志。
- 如果明确知道当前改动允许并行 batch，可显式追加 `--allow-batch-when-project-open`，不要默认使用。
- 如果用例需要 Live Editor，应先打开当前 Unity 工程再运行 live-editor 路径；可用 `--require-open-unity --open-project-if-needed` 辅助打开工程。
- 如果新增了通用 handler，补少量 C# 框架自测。
- 如果新增业务场景，优先新增 JSON request。
- 旧 Battle EditMode 测试已退出当前门禁，不要恢复旧测试类；Battle 后续按新 JSON + handler 方式重建。

产物约定：

- 所有测试报告、日志、截图、录屏、中间产物都应落在仓库根目录 `Generated/` 下。
- 长期报告默认落在 `Generated/Reports/TestRun/<yyyyMMdd_HHmmss_中文测试主题>/`。
- `Tools/testrun_cli.py` 默认只保留最近 10 个 TestRun 报告目录，避免报告无限累积；需要长期保留的证据应另行归档或写入正式文档。
- 不要把 `Game/Generated`、package 内临时目录或业务资源目录作为 TestRun 产物目录。
- 正式 TestRun 报告必须产出 `summary.json`，作为 batch、live 和 Player 的统一摘要入口；`player-summary.json` 只作为历史兼容入口。
- 新增 artifact 目录使用小写 `artifacts/`，并按 `screenshots/`、`video/`、`frames/`、`timeline/`、`visual-quality/` 分类；历史 `Artifacts/` 可读但不再扩散。
- `Generated/TestRun/Queue/` 只保存队列 `state.json` 和 `stdout.log`，不是验收报告目录。
- `Generated/EditorProtocol/inbox` 和 `Generated/EditorProtocol/results` 只用于 live 通讯，真实执行结果必须回写 `Generated/Reports/TestRun/<run>/`。
- `Generated/Reports/VisualQuality/` 和 `Generated/Reports/BattleVfx/` 是后处理 / 批处理汇总目录，不替代源 TestRun report。
- `Generated/Reports/UI`、`Generated/Reports/UIAcceptance` 等旁路目录需要逐步迁移为 TestRun artifact；新增正式验收不要继续写新的旁路报告根。
- 战斗 replay 当前仍落在 `Generated/BattleReports/<run>/`，但协议真源是 `Docs/Data/Proto/Protocols/battle_replay.proto`，正式主文件是单个 `*_battle_replay.pb`。同名 `*_battle_replay.json` 只是 protobuf JSON preview，不作为正式回放真源。
- `run_index.json` 的 `reportFileName` 和 `replayFileName` 必须指向 `.pb`；不要恢复 `*_report.txt`、`*_event_log.jsonl`、`*_replay_v1.json` 碎片产物。
- `BattleReplayRunConfig` 必须保持 `board`、`hero`、`mode`、`spawn`、`score`、`profile`、`stage`、`conditions`、`inputConstraint`、`classicResume` 等子 message 结构，供其它系统复用，不允许回退成长扁平 message。

## 10. 录像能力

默认 smoke 中的 `capture.video` 只跑 `probe`，用于校验协议识别与 artifact metadata，不做真实录制。

表现质量验收不以人工看完整视频作为流程终点。视频或帧序列产出后，应优先运行可 CI 化的动态质量分析：

```bash
python3 -m pip install -r Tools/TestRunVisualQuality/requirements.txt
python Tools/testrun_cli.py visual-quality --self-test --strict
python Tools/testrun_cli.py visual-quality --frame-dir Generated/Reports/TestRun/<run>/Artifacts/Frames --report-dir Generated/Reports/TestRun/<run>/Artifacts/VisualQuality --strict
python Tools/testrun_cli.py visual-quality --test-run-report Generated/Reports/TestRun/<run> --profile battle-vfx --strict
python Tools/testrun_cli.py visual-quality --latest-test-run --profile battle-vfx --strict
python Tools/testrun_cli.py battle-vfx --dry-run
python Tools/testrun_cli.py battle-vfx --limit 3 --continue-on-failure --timeout-seconds 180
python Tools/testrun_cli.py assets-res-guard --diff
```

该命令输出：

```text
visual-quality-summary.json
visual-quality-report.md
visual-quality-frame-metrics.csv
visual-quality-hotspots.csv
```

`visual-quality-summary.json` 中的 `ciDecision` 是 CI 入口：`Passed` 可继续，`Failed` 阻断，`NeedsReview` 进入抽检 / 裁决队列且不能自动放行。

`qualityAssessment.score` 是 0-100 的排序和趋势指标，不替代硬门禁：`90-100` 表示无 warning 通过，`60-89` 表示硬门禁通过但有 warning，`0-59` 表示失败。失败或抽检时按 `evidencePackage.retainArtifacts` 保留 summary、Markdown、metrics、hotspots、TestRun result、timeline、battle event log 和原视频 / 帧序列。

P0 只做可解释的动态质量哨兵：黑屏、白屏、重复帧、长静止、基础运动强度、网格运动热区和异常证据。OpenCV 光流可通过 `--enable-opencv` 作为可选增强；未安装 `opencv-python` 时必须降级为帧序列分析，不应阻断 CI。

事件窗口动态检查必须依赖和视频 / 帧序列对齐的视觉 timeline。`capture.video` 会在 `Artifacts/Timeline/` 下写出 `*_visual_timeline.json`，`visual-quality` 只消费其中 `visualCheck=true` 的事件。普通 `TestRunEditModeResults.json` 的 step duration 不是视频时间轴，不能默认作为硬门禁事件源。标准见 `Docs/Technical/Framework/TestRunVisualQualityAcceptance.md` 和 `Docs/Technical/Framework/BattleVisualEventLogProtocol.md`。

当前内置 profile：

- `default`：通用动态哨兵。
- `battle-vfx`：战斗、技能、镜头和特效类，运动阈值更高；长固定时长视频使用必检 expectedVisuals 事件窗口作为硬门禁，录制等待段造成的全视频重复帧 / 长静止只作为 warning 和趋势风险。
- `ui-flow`：UI 流程类，允许更低运动强度，但更严格限制黑白屏和闪烁。

`battle-vfx` 子命令批量运行核心 Battle VFX showcase，逐条执行 `visual-quality --profile battle-vfx --strict`，并在 `Generated/Reports/BattleVfx/<timestamp>/` 输出 `battle-vfx-summary.json` 和 `battle-vfx-summary.md`。`assets-res-guard` 用于 TestRun 后检查 `Assets/Res` 子模块是否被 Unity 自动写脏，尤其是 VFX `.mat` 的 render queue 漂移。

真实录制使用单独 request：

```bash
python Tools/testrun_cli.py video --mode batch --timeout-seconds 180
```

当前能力边界：

- 真实录制依赖 `com.unity.recorder`。
- 目前已支持 batch `oneShot`，录制结束后会写出视频文件以及 `TestRunEditModeResults.xml/json`。
- 视频产物默认落在 `Generated/Reports/TestRun/<yyyyMMdd_HHmmss_中文测试主题>/Artifacts/Video/`。
- 异步视频 request 运行时不带 `-nographics`，避免 GameView 捕获为空。
- Live Editor 已支持 `begin/end`。底层 `begin` 仍要求当前编辑器已经处于 PlayMode；日常使用优先走一键编排脚本自动完成进入 PlayMode、开始录制、结束录制和退出 PlayMode。
- Player 指定窗口展示视频优先使用 `runtime.captureFrameSequence` 内部帧序列，不使用 PID/HWND 后再裁剪桌面的方案；旧 `--record-window` 已禁用，后续如需系统级窗口捕获必须接 Windows Graphics Capture 级别的真正窗口源。

Live Editor 示例 request：

```text
Game/UnityProject/Packages/com.ai.testrun.editor/Tests/EditMode/Data/testrun-live-video-begin.json
Game/UnityProject/Packages/com.ai.testrun.editor/Tests/EditMode/Data/testrun-live-video-end.json
```

底层手动流程：

1. 打开 Unity Editor，并进入目标场景的 PlayMode。
2. 用 `Tools/testrun_cli.py send-live-request` 投递 `testrun-live-video-begin.json`。
3. 在 Editor 中手动或通过其他 live request 执行需要录制的操作。
4. 再投递 `testrun-live-video-end.json` 结束录制并生成视频 artifact。

一键编排流程：

```bash
python Tools/testrun_cli.py video --mode live --action full --record-seconds 5
```

录制期间插入一个业务 JSON request：

```bash
python Tools/testrun_cli.py live-capture --during-request-path Docs/Data/TestRun/Battle/battle-fast-smoke-p0.json --record-seconds 2
```

脚本行为：

- 要求当前 Unity 工程已打开；如需辅助打开，可加 `--open-project-if-needed`，脚本会等待编辑器 HTTP server ready 后继续执行。
- 如果使用 `--open-project-if-needed`，脚本会自己打开 Unity、执行录制并在收尾后关闭这次打开的编辑器。
- 自动生成临时 TestRun request 到 `Generated/TestRun/LiveVideoRequests/`。
- 通过 `Generated/EditorProtocol/inbox/` 投递 live request，并等待 `Generated/EditorProtocol/results/`。
- 默认执行 `editor.openScene -> editor.enterPlayMode -> capture.video begin -> optional during request -> hold -> capture.video end -> editor.exitPlayMode`。
- 默认还会恢复到执行前状态：若开始前不在 PlayMode，则结束后退出 PlayMode，并尝试恢复原 active scene。
- 如果要保持 PlayMode，追加 `--keep-play-mode`。
- 默认不强制指定分辨率，录制会跟随当前项目 Game 视图尺寸；只有显式传 `--width` / `--height` 时才覆盖。

## 11. Battle Fast Smoke

首个业务 smoke 不恢复旧 `BattleBoardRuntimeTests`，而是通过 JSON 调用业务层静态入口。

执行：

```bash
python Tools/testrun_cli.py battle --case fast --timeout-seconds 240
python Tools/testrun_cli.py battle --case win --timeout-seconds 240
python Tools/testrun_cli.py battle --case lose --timeout-seconds 240
python Tools/testrun_cli.py battle --case replay --timeout-seconds 240
```

用例位置：

```text
Docs/Data/TestRun/Battle/battle-fast-smoke-p0.json
Docs/Data/TestRun/Battle/battle-win-smoke-p0.json
Docs/Data/TestRun/Battle/battle-lose-smoke-p0.json
Docs/Data/TestRun/Battle/battle-replay-seed-smoke-p0.json
```

业务入口：

```text
Game/UnityProject/Assets/Scripts/Editor/TestRun/BattleFastSmokeCommands.cs
```

这些入口只验证快速、无 UI、确定性的 Battle P0 smoke：`fast` 跑目录烟测，`win` 验证 Boss 胜利，`lose` 验证满盘失败，`replay` 验证同 seed 复现一致性。

## Screenshot Capture Compatibility

- TestRun 截图能力必须收口在 `com.ai.testrun.editor` 或运行时 TestRun handler 中，不允许业务代码直接依赖 `ScreenCapture`。
- Editor 侧使用 `AIEditorScreenshotCapture` 适配器：优先通过反射调用 `UnityEngine.ScreenCapture`，不可用时写入 fallback PNG，避免 Unity 版本或程序集差异导致编译失败。
- 运行时截图优先使用 `WaitForEndOfFrame + Texture2D.ReadPixels` 的协程路径，避免直接依赖 `ScreenCapture.CaptureScreenshot`。
