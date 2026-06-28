# Unity 代码生成规则

本文件只在生成或修改 Unity C#、Prefab/Editor 工具、运行时代码时读取。非 Unity 代码任务不需要读取。

## 强制规则

- 生成或修改 Unity C# 时不得引入已废弃 API；看到 Unity console warning 后必须同步清理同类用法，不只修当前行。
- 禁用 `Object.FindFirstObjectByType<T>()`、`Object.FindObjectOfType<T>()`、`Object.FindObjectsOfType<T>()`；需要无序查找时用 `Object.FindAnyObjectByType<T>()`，需要全集时在 Unity 6000.4+ 使用 `Object.FindObjectsByType<T>(FindObjectsInactive)`，不要使用已废弃的 `FindObjectsSortMode` 重载。
- 禁用 `TMP_Text.enableWordWrapping` / `TextMeshProUGUI.enableWordWrapping`；换行使用 `textWrappingMode = TextWrappingModes.Normal`，不换行使用 `textWrappingMode = TextWrappingModes.NoWrap`。
- Editor 工具、Prefab 工具和运行时代码同样受上述规则约束；生成代码前后都要检查是否产生 obsolete warning。
- 如 Unity 版本升级导致新的 obsolete API，必须优先把替代 API 规则补进本文件，再继续写业务代码。
- 任何临时实现、临时兜底、过渡兼容、待迁移硬编码都必须在代码旁用 `TEMP:` 标记，并写明原因、迁移目标和移除条件；禁止留下无标记的临时分支、临时资源、临时参数或临时特殊判定。
- 生成临时 JSON、一次性 live request、截图帧、报告和中间产物时，统一写入仓库根目录 `Generated/` 下的语义子目录；不要写到工程根目录、`Game/`、`Docs/` 或 `Codex/`，也不要通过“每次删除临时文件”维持整洁。长期有效结论再并入真源文档或工程资产。

## C# 编译验证

- Unity 生成的 `.csproj` 会把 restore / build 中间产物写入 `Game/UnityProject/Temp/obj/`，不要并行执行多个 `dotnet build`，否则会互相抢 `Temp/obj/*.dll` 并报 `CS2012 ... being used by another process`。
- `Temp/obj/*/project.assets.json` 是 NuGet restore 产物，不是稳定项目源文件；Unity 刷新、清理 `Temp/`、换 Unity 进程或首次拉仓后都可能不存在。不要把 `dotnet build --no-restore` 作为默认验证入口，否则会反复遇到 `NETSDK1004 project.assets.json not found`。
- C# / Prefab / Addressables 改动优先用 `Tools/testrun_cli.py verify --scope ui` 或对应 TestRun 让 Unity 自己编译验证；只有定位纯 C# 编译问题时才手工跑 dotnet。
- 手工验证 Unity C# 时，先显式 restore，再使用单线程、关闭 node reuse、禁用共享编译；如果刚清过 `Temp/`，不能跳过 restore：

```powershell
dotnet build-server shutdown
dotnet restore AI.TestRun.Editor.csproj
dotnet restore Assembly-CSharp.csproj
dotnet restore Assembly-CSharp-Editor.csproj
dotnet build AI.TestRun.Editor.csproj --no-restore -m:1 -nr:false /p:UseSharedCompilation=false
dotnet build Assembly-CSharp.csproj --no-restore -m:1 -nr:false /p:UseSharedCompilation=false
dotnet build Assembly-CSharp-Editor.csproj --no-restore -m:1 -nr:false /p:UseSharedCompilation=false
```

- 本地 `LIB` 环境变量指向不存在的 Windows Kits 路径时会出现 `CS1668` warning；这不是项目代码编译错误，但应在最终回复里说明。

## Editor 菜单收拢规则

- 顶部菜单栏唯一允许的自定义 `MenuItem` 是 `Settings/打开游戏设置`，由 `AISettingsEditorWindow` 提供；其它一切 Editor 工具入口必须挂进该设置面板的页签。
- 禁止新建 `AI`、`AI Tools`、`Tools`、`Project`、`Settings/<子分类>/...` 等顶级或多级菜单；新增功能时找设置面板里语义最匹配的页签（设置 / UI / 数据与协议 / Battle / TestRun / 构建）落进去，没有合适页签再考虑新增页签。
- 后台需要随 Editor 自启的服务（HTTP server、协议轮询等）一律通过 `[InitializeOnLoad]` + `EditorApplication.update` / `AssemblyReloadEvents.beforeAssemblyReload` 自启自停，不再暴露手动启停菜单。
- 一次性的 RP / 资源 bootstrap 脚本完成迁移后必须删除整文件 + `.meta`，不要以"留个菜单备查"为由保留过期入口。
- 修改 Editor 工具菜单后，必须用 `Grep MenuItem\(` 全局确认仅剩 `Settings/打开游戏设置` 一条自定义条目（不计 `[MenuItem(\"GameObject/...\")]` / `CONTEXT/` / `Assets/` 这类 Unity 内置扩展点）。
