# Proto Data Pipeline

`Tools/ProtoDataPipeline/` 是项目级 CSV / Protobuf / GameData 工具链。

## 稳定入口

| 命令 | 说明 |
|---|---|
| `python Tools/ProtoDataPipeline/protodata_cli.py install-protoc` | 安装仓库受管 `protoc` |
| `python Tools/ProtoDataPipeline/protodata_cli.py check-protoc` | 检查 `protoc` |
| `python Tools/ProtoDataPipeline/protodata_cli.py generate-csharp --proto-kind All` | 从 `Docs/Data/Proto/` 生成 C# |
| `python Tools/ProtoDataPipeline/protodata_cli.py build-gamedata` | 从 `Docs/Data/Tables/` 构建 `.bytes`、JSON 预览、schema 预览和报告 |
| `python Tools/ProtoDataPipeline/protodata_cli.py copy-to-streaming-assets` | 将 `.bytes` 同步到 `Assets/StreamingAssets/GameData/` |

## 目录契约

- CSV 真源：`Docs/Data/Tables/**/*.csv`
- Proto 真源：`Docs/Data/Proto/Common|Protocols|Tables/**/*.proto`
- C# 生成：`Game/UnityProject/Assets/Scripts/Generated/`
- GameData bytes：`GameData/Bytes/*.bytes`
- Unity 运行时读取：`Game/UnityProject/Assets/StreamingAssets/GameData/*.bytes`
- 报告：`Generated/ProtoDataPipeline/Reports/`

## CSV 约定

默认兼容三行表头：第 1 行类型、第 2 行字段名、第 3 行注释，第 4 行开始为数据。
字段名必须与对应 `*TableRow` proto 字段名一致，repeated 标量使用 `|` 或 `;` 分隔。
