# Unity AI Game Kit 工作区指南

本仓库是 Unity AI Game Kit 的通用真源。它用于孵化可复用的 Unity 游戏开发基座，而不是承载某个具体游戏项目。

## 默认目标

- 维护可复用 packages、模板、标准文档和初始化脚本。
- 保证新项目可以通过 `AI_BOOTSTRAP.md` 和 `scripts/create_project.py` 重复生成。
- 保持业务内容、样例内容和通用框架分离。
- 让 AI 开发时产生的临时文件都有稳定目录，避免反复创建、删除和污染源码。

## 工作流

1. 先读 `README.md`、`AI_BOOTSTRAP.md` 和 `gamekit.manifest.json`。
2. 涉及标准或流程时，读取 `standards/` 下对应文档。
3. 涉及新项目模板时，修改 `templates/unity-minimal/`。
4. 涉及 Unity package 时，优先保证 package 可独立复用，避免引入项目业务依赖。
5. 每次改动后至少运行 `python3 scripts/verify_kit.py`。
6. 修改脚本后运行 `python3 -m py_compile scripts/create_project.py scripts/verify_kit.py scripts/upgrade_project.py`。
7. 涉及 GitHub push、子仓或 LFS 时，先读 `standards/git-submodule-sync.md`，再运行 `python3 scripts/git_guard.py prepush` 做检查。

## 目录边界

- `packages/`：可复用 Unity packages，不放项目业务代码。
- `templates/`：新项目初始化模板，内容应尽量少而稳定。
- `standards/`：AI 和人都要遵守的长期开发标准。
- `scripts/`：确定性初始化、验证和升级脚本。
- `samples/`：样例项目或样例片段，不作为模板默认内容。
- `Generated/`：AI、脚本、测试和验证产生的临时产物，不提交大多数内容。

## Generated 规则

- 临时 request、report、截图、录屏、导出日志、AI 中间产物都写入 `Generated/`。
- 不要把 `Generated/` 下的临时产物移动到源码目录，除非它已经变成长期真源。
- `Generated/README.md` 和 `.gitkeep` 可以提交，用来保留目录和说明用途。
- 删除 Generated 产物前先确认它不是当前任务的验证证据。

## Package 规则

- `com.ai.*` package 不得依赖具体游戏项目命名空间。
- 原子包只提供单一能力；跨包组合放在 `com.ai.framework`。
- 业务样例只能放在 `Samples~`、`Tests` 或 `samples/`，不得污染通用 runtime。
- `package.json` 的 dependencies 必须与 asmdef 引用保持一致。

## Git 与推送规则

- 未经用户明确确认，不执行 `git commit`、`git push`、tag 推送或远端分支修改。
- 本仓库默认远端是 `git@github.com:hormanlu/unity-ai-game-kit.git`。
- GitHub 推送默认走 SSH；macOS 使用 `~/.ssh/github_mac`，Windows 使用 `~/.ssh/github`，特殊机器通过参数显式传入 key。
- 推送前运行 `python3 scripts/git_guard.py prepush`；如果没有 `.gitmodules`，脚本会跳过子仓检查。
- 如果存在子仓，必须先处理子仓提交与推送，再提交主仓子模块指针。
- 不读取、不输出、不提交任何 SSH 私钥内容。

## 文档规则

- 面向人和 AI 阅读的文档默认使用中文。
- 包名、路径、命令、Unity API、代码符号和菜单字面量保留英文。
- 过期规则要删除或降级为参考，不要长期保留冲突标准。
