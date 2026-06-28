# 架构

本项目遵循 Unity AI Game Kit 的分层模型。

## 分层

```text
项目运行时
  -> com.ai.framework
  -> atomic packages（原子能力包）
  -> com.ai.core.subsystem
```

## 规则

- 可复用的 `com.ai.*` packages 不得依赖项目运行时代码。
- 项目运行时可以依赖 framework 和 atomic packages。
- 跨 package 的组合逻辑放入 `com.ai.framework`。
- 游戏专属玩法、关卡、UI 页面和内容留在项目运行时。

## Unity 项目根目录

```text
Game/UnityProject/
  Assets/
  Packages/
  ProjectSettings/
```
