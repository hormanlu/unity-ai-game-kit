# Git 子仓与 SSH 推送标准

本标准用于 Unity AI Game Kit 自身，以及由 kit 生成的新 Unity 项目。核心目标是让 AI 和人类协作时可以安全处理 GitHub SSH 推送、Git LFS 和可选子仓。

## 基本原则

- 未经用户明确确认，不执行 `git commit`、`git push`、tag 推送或远端分支修改。
- 推送 GitHub 时默认使用 SSH URL，不使用 HTTPS token 写入凭证。
- 推送前必须验证 GitHub SSH key 可用，再执行 `git push`。
- 如果仓库没有 `.gitmodules`，就跳过所有子仓处理，不要为了流程强行创建子仓。
- 如果仓库有子仓，必须先处理子仓，再处理主仓；主仓只提交子模块指针，不提交子仓内部文件。
- 修改子仓内容后，必须在对应子仓提交并推送，再回到主仓提交新的子模块指针。
- `.gitattributes` 不会跨越子仓边界；主仓和每个子仓都要各自维护 Git LFS 规则。

## 默认远端

Unity AI Game Kit 主仓默认远端：

```text
git@github.com:hormanlu/unity-ai-game-kit.git
```

首次绑定远端：

```bash
git remote add origin git@github.com:hormanlu/unity-ai-game-kit.git
```

如果 `origin` 已存在但不是目标地址：

```bash
git remote set-url origin git@github.com:hormanlu/unity-ai-game-kit.git
```

## SSH Key 规则

默认 key 约定：

| 系统 | 默认 GitHub SSH key |
|---|---|
| macOS / bash | `~/.ssh/github_mac` |
| Windows PowerShell | `~/.ssh/github` |

多机器环境可以使用不同 key，但必须显式指定路径。不要读取、输出或提交私钥内容。需要确认 key 是否匹配时，只查看公钥指纹：

```bash
ssh-keygen -lf ~/.ssh/<key>.pub
```

macOS / bash 推送前验证：

```bash
ssh -T -o BatchMode=yes -o IdentitiesOnly=yes -i ~/.ssh/github_mac git@github.com
```

macOS / bash 推送：

```bash
GIT_SSH_COMMAND="ssh -i ~/.ssh/github_mac -o IdentitiesOnly=yes" git push
```

Windows PowerShell 推送前验证：

```powershell
ssh -T -o BatchMode=yes -o IdentitiesOnly=yes -i ~/.ssh/github git@github.com
```

Windows PowerShell 推送：

```powershell
$env:GIT_SSH_COMMAND = 'ssh -i ~/.ssh/github -o IdentitiesOnly=yes'
git push
```

如果团队已配置 `~/.ssh/config`，可以把 `github.com` 绑定到对应 key：

```sshconfig
Host github.com
    HostName github.com
    User git
    IdentityFile ~/.ssh/github_mac
    IdentitiesOnly yes
```

## 推荐检查脚本

推送前先运行 guard 脚本：

```bash
python3 scripts/git_guard.py prepush
```

指定 key 和远端：

```bash
python3 scripts/git_guard.py prepush \
  --ssh-key ~/.ssh/github_mac \
  --remote-url git@github.com:hormanlu/unity-ai-game-kit.git
```

脚本只检查状态并输出建议命令，不会执行 commit 或 push。

## 没有子仓时

如果当前仓库没有 `.gitmodules`：

```bash
git status --short
git remote -v
python3 scripts/git_guard.py prepush
```

确认 SSH 和 LFS 检查通过后，再由用户确认是否执行：

```bash
GIT_SSH_COMMAND="ssh -i ~/.ssh/github_mac -o IdentitiesOnly=yes" git push -u origin main
```

## 有子仓时

常规检查：

```bash
git status
git submodule status --recursive
git submodule foreach --recursive git status --short
python3 scripts/git_guard.py prepush
```

克隆或拉取后：

```bash
git submodule update --init --recursive
git submodule foreach --recursive git status --short
```

提交前：

```bash
git submodule foreach --recursive git status --short
```

如果子仓有改动，先进入子仓提交并推送：

```bash
cd <submodule-path>
git status
git add <files>
git commit -m "<message>"
GIT_SSH_COMMAND="ssh -i ~/.ssh/github_mac -o IdentitiesOnly=yes" git push
```

再回主仓提交子模块指针：

```bash
cd <main-repo>
git status
git add <submodule-path>
git commit -m "<message>"
GIT_SSH_COMMAND="ssh -i ~/.ssh/github_mac -o IdentitiesOnly=yes" git push
```

只提交实际变化的子仓。没有变化的子仓不要强行提交。

## Git LFS

首次使用：

```bash
git lfs install
```

提交前检查：

```bash
git lfs track
git lfs status
```

如果 `git lfs fetch` 或 `git lfs pull` 认证失败，优先检查当前 Git SSH 命令和 key，而不是改用 HTTPS token。LFS 认证跟随 Git 远端认证配置。

## AI 操作约束

- AI 可以执行 `git status`、`git diff`、`git remote -v`、`git lfs status`、`git submodule status` 等只读检查。
- AI 可以运行 `scripts/git_guard.py prepush` 做安全检查。
- AI 不得输出私钥内容，不得读取 `~/.ssh/*` 私钥文件。
- AI 不得在用户确认前执行 commit、push、tag 或远端分支修改。
- AI 发现子仓未提交、未推送或指针不一致时，必须停止并报告下一步建议。
