# 发布到 GitHub

首次把 Unity AI Game Kit 发布到 GitHub 时，按本清单执行。

## 初次发布

```bash
cd /Users/bytedance/Documents/Reverse/unity-ai-game-kit
git init
git lfs install
git add .
git commit -m "Initial Unity AI Game Kit"
git branch -M main
git remote add origin git@github.com:hormanlu/unity-ai-game-kit.git
python3 scripts/git_guard.py prepush
GIT_SSH_COMMAND="ssh -i ~/.ssh/github_mac -o IdentitiesOnly=yes" git push -u origin main
```

`git_guard.py` 只做检查并输出建议命令，不会执行 commit 或 push。推送前仍需要用户明确确认。

Windows PowerShell 使用：

```powershell
$env:GIT_SSH_COMMAND = 'ssh -i ~/.ssh/github -o IdentitiesOnly=yes'
git push -u origin main
```

## 第一个 Tag

第一次干净冒烟通过后再打 tag：

```bash
git tag v0.1.0
GIT_SSH_COMMAND="ssh -i ~/.ssh/github_mac -o IdentitiesOnly=yes" git push origin v0.1.0
```

Tag 推送同样需要用户确认。

## LFS 检查

本仓库已提供 `.gitattributes`，常见图片、音频、视频、模型、bundle 和 `.bytes` 默认走 Git LFS。

提交前建议检查：

```bash
git lfs track
git lfs status
```

如果 GitHub 仓库未启用或不希望使用 LFS，需要先调整 `.gitattributes`，不要在提交后再删除 LFS 指针。

## SSH 与子仓检查

详细流程见 `standards/git-submodule-sync.md`。

- macOS 默认 GitHub SSH key：`~/.ssh/github_mac`。
- Windows 默认 GitHub SSH key：`~/.ssh/github`。
- 如果没有 `.gitmodules`，`scripts/git_guard.py prepush` 会跳过子仓检查。
- 如果存在子仓，必须先提交并推送子仓，再回主仓提交子模块指针。
- LFS 认证跟随 Git SSH 配置，推送失败时优先检查 `GIT_SSH_COMMAND` 和 key。

## 推荐的 GitHub 首测

让 AI 读取：

```text
https://github.com/hormanlu/unity-ai-game-kit/blob/main/AI_BOOTSTRAP.md
```

然后提出请求：

```text
使用 unity-minimal 模板，在 <target_dir> 创建一个名为 SmokeGame 的新项目。
运行 kit 校验脚本，并汇报结果。
```

## 版本规则

- 早期孵化阶段允许 `main` 快速迭代。
- 创建正式项目时优先使用 `v0.1.0` 这类 tag。
- 生成项目必须保留 `gamekit.lock`。
- 破坏性变更必须先提供迁移说明，再补升级自动化。
