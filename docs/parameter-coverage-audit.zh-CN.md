# 参数说明覆盖复核

用此脚本复查 #21 的登记范围，不联网、不改参数、不生成或修改汉化资源。报告只输出计数、固件身份与来源摘要，不输出参数正文、值、设置或日志。

```sh
python3 scripts/localization/audit_firmware_parameter_scope.py
# 如有与 sources.json 一致的本地完整官方 PDEF 原件，按 FAMILY-VERSION.xml 命名：
python3 scripts/localization/audit_firmware_parameter_scope.py --ap-source-dir /path/to/pinned-pdefs
python3 -m unittest discover -s scripts/ci/tests -p test_firmware_parameter_scope.py
```

- **ArduPilot 正式 4.4 起：**无原件只能报告随包登记的中文说明数，原始分母是 `null`。供给对应的完整原件后，复用已有审计验证版本来源、文件 SHA-256、单义原字段、完整记录和英文指纹，再分别统计原唯一键、附译键、未附译键和冲突键。某一机型／版本的数字不外推到其他板、Heli、AP_Periph 或整个发行范围。
- **PX4 正式 1.14 起：**按实际正式版本码和板型、构建、组件 CRC 分列登记目录；RC、旧版本和正式名但实际版本码不符的记录不会计为正式覆盖。目录只收录已登记项，目录行数不能作官方包或完整原始参数的分母。外部元数据未核实或缺失时不要推算。
- **Mission Planner 现有模拟器资源：**按构建、机型及固件类别报告嵌入的参数分母。复核中文对应的原文、完整字段及身份；不把重复冲突、英文回退或其他未登构建算作已译。这里的分母不是 MP 全部分发包或 UI 实测数。

在 `3504efd5` 上执行的首次离线复核：32 份固定 ArduPilot 原件为 **134,180／143,938** 个版本键，另有 49 个已登记范围没有在本轮重验本地原件。PX4 现有登记目录为 **431 个符合版本条件的身份、788,598 条附译目录行**，官方包全集仍无可信分母。MP 嵌入目录为 **9 个身份、47,489／51,596** 个版本键。三组数字口径不同，不加总为完成百分比；未做新的 Windows 实窗测试。
