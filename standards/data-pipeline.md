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

## ProtoDataPipeline 最小闭环

kit 模板必须自带 ProtoDataPipeline 最小闭环：

- CSV 真源位于 `Docs/Data/Tables/`，默认三行表头：类型、字段名、注释。
- Proto 真源位于 `Docs/Data/Proto/Common|Protocols|Tables/`。
- `Tools/ProtoDataPipeline/protodata_cli.py generate-csharp` 从 proto 生成 Unity C# 到 `Assets/Scripts/Generated/`。
- `Tools/ProtoDataPipeline/protodata_cli.py build-gamedata` 从 CSV + proto 生成 `GameData/Bytes/*.bytes`、JSON 预览、schema 预览和报告。
- `Tools/ProtoDataPipeline/protodata_cli.py copy-to-streaming-assets` 将运行时数据同步到 `Assets/StreamingAssets/GameData/`。
- 内容包或 DLC 表分片放 `Docs/Data/Packs/<pack_id>/Tables/`，不得覆盖主包 schema。
