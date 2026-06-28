# Unity AI Game Kit

Unity AI Game Kit 是一套用于“AI 辅助开发 Unity 游戏”的可复用工程基座。

它不只是一个运行时 Framework，而是一套复合型 Game Kit，包含：

- 可复用的 Unity UPM 运行时与编辑器能力包。
- 用于新项目起步的最小工程模板。
- 面向 AI 协作的实现、UI、数据和验证标准。
- 可重复执行的初始化与升级脚本。
- 用于冒烟、截图、录屏和质量报告的 TestRun 自动化原语。

## 第一版范围

第一版只聚焦 Layer 0-2：

- `packages/`：从 Slide3Kindoms 抽出的可复用 Unity Packages。
- `templates/`：新项目最小骨架。
- `standards/`：AI 可阅读的开发标准与 runbook。
- `scripts/`：确定性的初始化与验证脚本。
- `.gitignore` / `.gitattributes`：Unity 生成目录、AI 临时产物和 Git LFS 的默认规则。
- `Generated/`：AI、脚本、TestRun、截图、录屏和报告的临时产物固定落点。
- `standards/git-submodule-sync.md`：GitHub SSH 推送、LFS 与可选子仓同步标准。
- `standards/unity-engineering-guidelines.md`：Unity 工程、资产、目录、命名、性能与插件选型规范。
- `standards/common-pitfalls.md`：Unity + AI 自动化开发常见问题与环境坑（FAQ）。

Layer 3 Workbench 和 Layer 4 Samples 暂时保持最小化，后续可以在不影响第一版发布的前提下补充。

## 仓库结构

```text
unity-ai-game-kit/
  AI_BOOTSTRAP.md
  README.md
  gamekit.manifest.json
  AGENTS.md
  .gitignore
  .gitattributes
  Generated/
  packages/
  templates/
  standards/
  scripts/
  samples/
```

## 新项目流程

把 `AI_BOOTSTRAP.md` 和目标目录交给 AI 后，AI 应按以下步骤执行：

1. 克隆或定位本仓库。
2. 读取 `gamekit.manifest.json`。
3. 运行 `scripts/create_project.py`。
4. 使用 `scripts/verify_kit.py` 校验生成项目。
5. 进入生成项目，运行 `python3 Tools/testrun_cli.py validate-request` 校验默认 TestRun request。
6. 汇报生成文件、锁定的 kit 版本和下一步开发建议。

## 版本机制

每个生成项目都会得到一个 `gamekit.lock` 文件，用于记录：

- 来源 kit 仓库。
- kit 版本或 commit。
- Unity 基线版本。
- 已选择的 packages。
- 使用的模板。

后续升级应通过 `scripts/upgrade_project.py` 执行，不应手动覆盖项目文件。

## Git 与 Generated

- `.gitignore` 默认忽略 Unity 生成目录和 `Generated/` 临时产物，但保留 `Generated/README.md` 与 `.gitkeep`。
- `.gitattributes` 默认为常见图片、音频、视频、模型、bundle 和 `.bytes` 配置 Git LFS。
- `Generated/` 是 AI 开发期间的固定临时目录，避免 AI 为临时 request/report/artifact 反复创建和删除不稳定目录。
- 大型资源进入仓库前应先确认 Git LFS 已启用。
- GitHub 推送默认走 SSH，主仓远端为 `git@github.com:hormanlu/unity-ai-game-kit.git`；推送前运行 `python3 scripts/git_guard.py prepush`。
- 如果仓库没有 `.gitmodules`，跳过子仓处理；如果存在子仓，先处理子仓提交与推送，再提交主仓子模块指针。

## 来源

第一版从以下项目抽取：

```text
/Users/bytedance/Documents/Slide3Kindoms
```

Slide3Kindoms 继续作为真实项目孵化场。稳定且可复用的能力，在真实项目验证通过后再回流到本 kit。
