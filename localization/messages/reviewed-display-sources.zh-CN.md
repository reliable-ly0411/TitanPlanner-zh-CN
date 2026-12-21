# 消息显示来源清单

`reviewed-display-sources.v1.json` 是已审阅显示数据的独立快照。首次导入的提交记在 `importedFrom`。清单只用于离线比对，应用不读取它。工具不会写入 C#、清单或资源。仓库根目录下可执行以下命令。

```sh
python3 -B scripts/localization/check_reviewed_display_sources.py --check
python3 -B -m unittest discover -s scripts/ci/tests -p test_reviewed_display_sources.py -v
```

## 字段与对应位置

以下源文件均在 `ExtLibs/ArduPilot/Mavlink` 下。

| 清单分区 | 对应数据 | 比对方式 |
|---|---|---|
| `directVersions` | `MessageDisplayContext.cs` 的直接版本分支 | `id` 为内部编号，`version` 为原始版本字。命名常量同时比对名称和值。指纹按原匹配形式分别存入 `ascii`、`bytes3to7` 或 `bytes0to7`，字节索引从 0 开始。五字节比较不推定另外三个字节。 |
| `px4PinnedBuilds` | 同文件的 `Px4SourcePinnedBuilds` | 内部编号从 `Px4Release182 + 1` 开始，随数组下标变化。`fingerprintLE` 为按小端读取八字节得到的整数，不能与按收包顺序拼接的十六进制串混用。还核对原始版本字、传感器配置、存储格式标志和源码标签。`sourceTag` 不能替代版本字。 |
| `catalogReviews` | `Px4EventDisplay.Catalogs.cs` 的 `CatalogReviews` | 以 General 和 Type 4 CRC 两者为键，核对 V117、V118 目录归属。不同 General 可以引用同一个 Type 4。 |
| `earlierCatalogProfiles` | `Px4EventDisplay.EarlierCatalogs.cs` 的 `EarlierCatalogProfiles` | 以同样的 CRC 对核对旧目录的配置位编号。 |
| `earlierEventProfiles` | 同文件的 `EarlierEventProfiles` | 以事件 ID 和原等级为键核对完整配置掩码。单比特左移按等值的 32 位掩码记录。每个置位都须对应已登记的旧目录配置。 |

## 维护范围

审阅来源变更后，按原始依据更新受影响的清单行和代码。仅修改一侧会导致检查失败。不要将校验失败后的当前源码自动导回清单。表格新增写法需要同步审阅读取规则和反例。校验器只识别现有分支和单行表项的限定语法，无法解析的表项会报错。注释和字典行序不属于核对字段。

本检查不证明固件来源本身可信，也不验证匹配函数、机型、组件、冲突处置、消息行归属、字符串翻译、事件特例或语音准入。回放专用负编号和 ArduPilot 外部数据生成表不在本清单内。变更这些行为时仍需相应的生产路径测试。
