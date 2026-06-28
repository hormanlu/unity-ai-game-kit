# com.ai.core.subsystem

这是一个内嵌 Unity Package，为 AI 生成或 AI 协作的子系统式架构提供最小运行时内核。

## 包含能力

- `AISubsystemManager`
- `AISubsystemBase`
- `AIGameInstanceSubsystem`
- `AIWorldSubsystem`
- `AIFeatureSubsystem`
- `AISubsystemHost`
- `AISubsystemBootstrap`
- `AIEditorSubsystem`
- 基于 Attribute 的系统发现和依赖排序。
- 基于子系统基类的运行时分类。
- 为 `GameInstance`、`World` 和 `Feature` 自动创建默认 Host。

## 说明

- 反射发现作为兼容性默认方案保留。
- 系统只需要继承正确的 subsystem 基类，并通过 `AISubsystemAttribute` 声明行为。
- 面向具体项目的系统应放在本 package 外部，并引用 runtime assembly。
