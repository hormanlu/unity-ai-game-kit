# 数据

项目数据真源放在这里。

推荐分区：

- `Tables/`：源数据表。
- `Proto/`：需要时放 schema 定义。
- `Pipeline/`：工具可读的预期、生产管线输入和验收输入。
- `TestRun/`：JSON-first 的冒烟与验收请求。

不要把生成报告放在这里；生成产物统一写入 `Generated/`。

## ProtoDataPipeline

- `Tables/`：CSV 真源，默认三行表头：类型、字段名、注释。
- `Proto/Common|Protocols|Tables/`：长期维护的 protobuf schema。
- `Tools/ProtoDataPipeline/protodata_cli.py build-gamedata`：生成 `GameData/Bytes/*.bytes`、JSON 预览、schema 预览和报告。
- `Tools/ProtoDataPipeline/protodata_cli.py copy-to-streaming-assets`：同步运行时 `.bytes` 到 `Game/UnityProject/Assets/StreamingAssets/GameData/`。
