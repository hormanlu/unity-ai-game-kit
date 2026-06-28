# 数据管线标准

本标准定义 Unity AI Game Kit 项目的默认数据工作流。

## 原则

- 数据真源放在 `Docs/Data/`。
- 运行时代码消费生成或导入后的数据，不直接消费临时设计草稿。
- Schema 变更必须显式记录，并在运行时逻辑依赖前完成评审。
- 生成文件必须能从已提交的真源文件复现。
- 工具报告写入 `Generated/`，不要混入源码目录。

## 推荐目录

```text
Docs/Data/
  Tables/
  Proto/
  Pipeline/
  TestRun/

Tools/
  ProtoDataPipeline/

Generated/
  Reports/
  ProtoDataPipeline/
```

## 新项目最小规则

1. 只有在 owner 和 schema 清晰时，才新增 CSV 或 JSON 表。
2. 大量新增表前，先建立表索引。
3. 项目专属表不得放进可复用 packages。
4. 不允许通过硬编码表行、关卡 id、道具 id、技能 id 或测试 id 绕过缺失的数据模型。
5. 当玩法依赖数据时，先构建或校验数据，再运行玩法冒烟。

## AI 工作流

实现数据驱动功能时，AI 必须：

1. 阅读功能设计文档。
2. 识别数据 owner 和真源文件。
3. 在写运行时代码前，先更新 schema 和表索引。
4. 实现校验或导入逻辑。
5. 运行最小相关数据验证。
6. 汇报生成产物和未解决的 schema 风险。

## 演进路径

第一版 kit 只定义契约。项目专属管线可以先保持简单，后续逐步接入：

- CSV 到 protobuf bytes 的构建链路。
- TestRun JSON request manifest。
- Schema 预览报告。
- 运行时数据目录。
- 内容包或 DLC 表分片。
