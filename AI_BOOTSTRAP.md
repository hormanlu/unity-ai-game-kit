# AI 初始化协议

本文件是 AI 使用 Unity AI Game Kit 创建新 Unity 项目的入口协议。

## 目标

创建一个带有共享 AI 游戏开发环境的新 Unity 项目，默认包含：

- Unity package 基座。
- 文档真源骨架。
- AI 开发标准。
- 可接入 TestRun 的工具目录结构。
- 记录 kit 版本的锁文件。

## 必要输入

执行前必须向用户确认缺失值：

- `project_name`：Unity 项目名。
- `target_dir`：新项目创建目标目录，必须是绝对路径。
- `unity_version`：期望使用的 Unity Editor 版本，默认读取 `gamekit.manifest.json`。
- `template`：模板名，默认 `unity-minimal`。

## 强制执行顺序

1. 定位或克隆 `unity-ai-game-kit` 仓库。
2. 读取 `gamekit.manifest.json`。
3. 检查 `target_dir` 中没有无关的既有项目。
4. 运行：

```bash
python3 scripts/create_project.py \
  --project-name <project_name> \
  --target-dir <target_dir> \
  --template unity-minimal
```

5. 运行：

```bash
python3 scripts/verify_kit.py --project-dir <target_dir>
```

6. 汇报：

- 项目路径。
- 使用的模板。
- 已安装的 packages。
- `gamekit.lock` 路径。
- 校验结果。
- 下一步推荐开发动作。

## AI 规则

- 除非用户明确要求，不要把 sample 玩法复制进正式新项目。
- 不要从 Slide3Kindoms 复制重型美术、音频、VFX 或项目专属资源。
- 升级时不要覆盖用户业务代码。
- 不要把 Markdown 当成唯一执行器；文件复制、初始化和校验必须优先使用脚本。
- 如果脚本能力不足，先补脚本，再执行一次性手工搭建。
- 优先小步、可验证地执行，并输出清晰的最终报告。
- 涉及 GitHub 推送、Git LFS 或子仓时，先读取 `standards/git-submodule-sync.md`；没有 `.gitmodules` 时跳过子仓处理。
- 未经用户明确确认，不执行 `git commit`、`git push`、tag 推送或远端分支修改。

## 第一版冒烟目标

新创建项目至少应包含：

- `AGENTS.md`.
- `.gitignore`.
- `.gitattributes`.
- `Docs/README.md`.
- `Tools/README.md`.
- `Tools/testrun_cli.py`.
- `Generated/README.md`.
- `Generated/.gitkeep`.
- `Game/UnityProject/Packages/manifest.json`.
- `Game/UnityProject/ProjectSettings/ProjectVersion.txt`.
- `Game/UnityProject/ProjectSettings/ProjectSettings.asset`.
- `Game/UnityProject/ProjectSettings/EditorBuildSettings.asset`.
- `Game/UnityProject/Assets/Bootstrap.unity`.
- `Game/UnityProject/Assets/Scripts/Runtime/.gitkeep`.
- `Docs/Data/TestRun/Framework/testrun-package-smoke.json`.
- `gamekit.lock`.

生成后应先运行：

```bash
python3 Tools/testrun_cli.py validate-request
```

Unity package 导入和完整 Editor TestRun 执行，可以在用户打开生成的 Unity 项目后继续补齐。
