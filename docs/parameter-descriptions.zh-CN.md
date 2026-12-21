# 参数表双语说明与验证边界

## PX4 历史日志中的名称参考

进入「配置/调试 → 全部参数表」，输入中文名称或原始参数键查找。先用匹配的固件说明。没有匹配板包时，增强简中按实际收到的参数键和类型查询参考资料，参考文字会提示「未核实当前固件」。键名释义只解释缩写，不能据此判断设置值。

8 份已有 PX4 TLog 按文件内参数键去重，共 4,893 行。文档提供 1,516 行长说明和 761 行短名称。本次新增 2,616 行，覆盖 752 个键、753 种键与类型组合。其中 2,604 行有同名资料，另 12 行来自 `LED_RGB2_MAXBRT`、`SENS_UWB_CFG`、`SYS_ZY_FOLLOW_EN`、`SYS_ZY_UART_EN` 四个扩展键。

这批样本可按中文查到 4,893 行，精确匹配当前固件说明的行数仍为 0。用户替换文档后如记录有改动或重复，则沿用原始显示。下表单独统计正式板包和固件目录。

本功能保留参数键、官方英文及原始单位、范围、枚举编号，在“中文(简体)2”参数表增加独立中文说明与中文搜索。显示时完整英文在前，中文解释在后；缺译、待复核和冲突提示也放在原文之后。中文可重新组织解释，但只对已登记的机型、正式版本及原文/字段指纹生效。缺译保留英文；原文或关联字段变化显示“待复核”，不复用旧中文。首批只改变显示、搜索与阅读布局，参数读取、写入、范围校验、默认值及位掩码编辑算法沿用原链路。

## 当前范围

| 当前范围 | 已登记来源 | 中文说明／可统计参数键 | 英文保留 |
| --- | ---: | ---: | ---: |
| ArduPilot 4.4 及以上正式 PDEF | 81 份完整原件 | 333,302／338,289 | 4,987 |
| PX4 1.14 及以上正式默认主飞控 | 349 个板包 | 625,394／626,526 | 1,132 |
| PX4 1.14 及以上正式非默认主飞控 | 149 个变体 | 243,448／244,138 | 690 |
| 实际 ArduPilot 模拟固件 | 3 个固定构建的 9 份文档 | 50,815／51,596 | 781 |

ArduPilot 正式版分母来自 81 份完整官方 PDEF。运行时内嵌摘录登记 333,307 个键，其中 333,302 个有中文；摘录外键继续走现有参数说明入口。模拟器按实际构建和文档计数，Heli 共用同一构建的 Copter 文档。PX4 当前清单的 24 个默认包和 13 个正式变体均已找回与原映像声明 CRC 相符的完整参数元数据。两个 PX4 RC2、历史包及 AP_Periph 单列，当前 CubeNode 登记的 22 个字段均有中文说明。

正式版有 12,462 条[官方 Lua 脚本参考](ardupilot-lua-reference.zh-CN.md)进入增强简中参数页。用中文或脚本名可搜索已出现的行。只有构建、文档来源、脚本分组、原键、英文和完整记录指纹都一致时才附译。提示中的脚本名指官方文档来源，无法证明设备加载了该脚本。缺少构建或来源不匹配时保留原文。另有 3,113 个动态脚本键和 1,874 个静态键尚无中文。

判断范围时按每条记录的英文正文、字段和来源核对。不能仅凭参数组、键名前缀或某个选项的用词排除整组。例如，`MIS_TOTAL` 描述只读数量，`SDLOG_PROFILE` 描述日志主题。相同英文可以共用译文，构建和完整指纹仍逐项匹配。

正式版 Lua 保留英文的 3,113 项中，534 项在[脚本对照表](ardupilot-lua-reference.zh-CN.md)中标注了文档与实现的差异，95 项前缀不符，20 项仍缺可靠定义，另有 2,464 项因用途或注册信息保留英文。模拟器对应四组为 117、39、9、597 项。数字按版本和键计数。

静态说明新增 7 项已加载条目计数和 6 项单位一致的速度、加速度及距离说明。48 项加加速度（jerk）的正文使用 `m/s/s`，单位字段使用 `m/s/s/s`，保留原文。Plane 4.7.1 的 `GPS_SBP_LOGMASK` 仍出现在文档中，但该版已[移除原始 SBP 日志功能](https://github.com/ArduPilot/ardupilot/commit/434c2b3efac6636f6309d75f806db2cb79d6504e)，不把旧说明当作当前功能。

同名键按版本只计一次。803 个键的不同定义共用一条中文说明，另外 3,145 个键按原文顺序逐条显示中文，保留冲突提示。后者包括[电池监测不同定义](ardupilot-battery-reference.zh-CN.md)和含实例或措辞差异的记录。多条解释均供查阅，未选择适用的后端，也不改变参数值、单位、选项或编辑限制。

在仓库根目录运行 `python3 scripts/localization/build_lua_parameter_references.py --check` 校验审译数据和内嵌 Lua 资源。`python3 scripts/localization/audit_firmware_parameter_scope.py` 分别列出共用说明、并列说明和 Lua 参考，每类按版本键去重。

ArduPilot 原目录按固件版本展开有 367,276 条中文说明，另计上述三类正式版附译。下表列出的 4.4 及以上 34 个机型版本已译 153,787／156,073 条。完整的 81 份正式原件按上表统计。

| 固件 | 正式版本 | 官方不同参数键 | 已有中文说明 | 未覆盖 | OSD 字体已译／全部 |
| --- | --- | ---: | ---: | ---: | ---: |
| Copter | 4.1.6 | 2,839 | 2,765 | 74 | 1 / 1 |
| Copter | 4.2.4 | 2,974 | 2,904 | 70 | 1 / 1 |
| Copter | 4.3.8 | 3,166 | 3,089 | 77 | 1 / 5 |
| Copter | 4.4.4 | 3,485 | 3,473 | 12 | 1 / 5 |
| Copter | 4.5.6 | 4,425 | 4,360 | 65 | 5 / 5 |
| Copter | 4.5.7 | 4,426 | 4,395 | 31 | 5 / 5 |
| Copter | 4.6.3 | 4,776 | 4,725 | 51 | 5 / 5 |
| Copter | 4.7.0 | 5,688 | 5,568 | 120 | 5 / 5 |
| Copter | 4.7.1 | 5,688 | 5,605 | 83 | 5 / 5 |
| Copter | 4.7.2 | 5,688 | 5,605 | 83 | 5 / 5 |
| Copter | 4.7.3 | 5,692 | 5,610 | 82 | 5 / 5 |
| Plane／QuadPlane | 4.1.7 | 2,933 | 2,894 | 39 | 1 / 1 |
| Plane／QuadPlane | 4.3.8 | 3,207 | 3,164 | 43 | 1 / 5 |
| Plane／QuadPlane | 4.4.4 | 3,513 | 3,501 | 12 | 1 / 5 |
| Plane／QuadPlane | 4.5.6 | 4,484 | 4,429 | 55 | 5 / 5 |
| Plane／QuadPlane | 4.5.7 | 4,485 | 4,455 | 30 | 5 / 5 |
| Plane／QuadPlane | 4.6.3 | 4,851 | 4,800 | 51 | 5 / 5 |
| Plane／QuadPlane | 4.7.0 | 5,722 | 5,612 | 110 | 5 / 5 |
| Plane／QuadPlane | 4.7.1 | 5,722 | 5,637 | 85 | 5 / 5 |
| Plane／QuadPlane | 4.7.2 | 5,722 | 5,640 | 82 | 5 / 5 |
| Plane／QuadPlane | 4.7.3 | 5,726 | 5,643 | 83 | 5 / 5 |
| Rover | 4.1.5 | 2,650 | 2,609 | 41 | 1 / 1 |
| Rover | 4.2.3 | 2,749 | 2,707 | 42 | 1 / 1 |
| Rover | 4.4.0 | 3,275 | 3,264 | 11 | 1 / 5 |
| Rover | 4.5.6 | 4,208 | 4,148 | 60 | 1 / 5 |
| Rover | 4.5.7 | 4,209 | 4,179 | 30 | 5 / 5 |
| Rover | 4.6.3 | 4,559 | 4,509 | 50 | 5 / 5 |
| Rover | 4.7.0 | 5,442 | 5,319 | 123 | 1 / 5 |
| Rover | 4.7.2 | 5,442 | 5,353 | 89 | 0 / 5 |
| Rover | 4.7.3 | 5,446 | 5,356 | 90 | 5 / 5 |
| Sub | 4.0.3 | 1,355 | 1,307 | 48 | 0 / 0 |
| Sub | 4.1.2 | 1,686 | 1,662 | 24 | 0 / 0 |
| Sub | 4.7.0 | 5,369 | 5,267 | 102 | 5 / 5 |
| Sub | 4.7.1 | 5,369 | 5,287 | 82 | 5 / 5 |
| Sub | 4.7.2 | 5,369 | 5,287 | 82 | 5 / 5 |
| Sub | 4.7.3 | 5,373 | 5,290 | 83 | 5 / 5 |
| Tracker | 4.5.6 | 2,431 | 2,397 | 34 | 0 / 0 |
| Tracker | 4.5.7 | 2,432 | 2,400 | 32 | 0 / 0 |
| Tracker | 4.6.3 | 2,728 | 2,682 | 46 | 0 / 0 |
| Tracker | 4.7.0 | 3,582 | 3,485 | 97 | 0 / 0 |
| Tracker | 4.7.1 | 3,582 | 3,502 | 80 | 0 / 0 |
| Tracker | 4.7.2 | 3,582 | 3,502 | 80 | 0 / 0 |
| Tracker | 4.7.3 | 3,582 | 3,502 | 80 | 0 / 0 |

每行的分母是该版完整官方参数文件（PDEF）中不同的参数键数，同一键在不同版本分别计数。同名键只计一次。若同一库组恰有两份不同定义，且已核实说明正文一致或仅相差句末标点，则在构建、来源、两份完整记录指纹和英文摘要都匹配时附加共用说明。仍显示原有冲突提示和各自的原始字段。实际机体的参数数量取决于固件构建和硬件配置。文件地址、发布标签、源码提交和完整 SHA-256 见[来源登记](../localization/parameters/sources.json)。


Rover、Sub 和 Tracker 4.7.2 共复用 2,262 条说明。来源文件内的标签和完整提交与上游标签、各自的官方 SITL 构建记录一致。只复用同机型中原键、英文和完整记录指纹一致的已有译文。同名多定义的键和其余未审阅的键保留英文。

Rover 4.7.2、4.7.3 及 Tracker 4.7.1–4.7.3 补齐累计飞行次数说明；Tracker 同时补齐累计飞行时间说明。五份固定 PDEF 的对应记录与[正式构建的统计定义](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_Stats/AP_Stats.cpp#L20-L46)一致。按官方原文显示这两个只读统计字段，不改变计数规则或加入重置说明。

Sub 4.0.3 的只读字段 GND_ABS_PRESS2 和 GND_ABS_PRESS3 分别显示第 2 和第 3 个气压计校准后的地面气压（Pa），不是实时气压。按该版[正式 PDEF](https://autotest.ardupilot.org/Parameters/versioned/Sub/stable-4.0.3/apm.pdef.xml)和[固定源码](https://github.com/ArduPilot/ardupilot/blob/96882ed0aeeb822dd80575312b782fe47c352b25/libraries/AP_Baro/AP_Baro.cpp#L123-L149)登记。另有 13 个历史正式版本按各自固定源码和完整记录补齐这两个字段，共 26 条，保留原单位标记 `Pa` 或 `pascals`。

Rover 4.7.3 与 Tracker 4.7.1、4.7.3 补齐 LOG_DISARMED 和 LOG_REPLAY 共 6 条。两份正式构建的[日志定义](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_Logger/AP_Logger.cpp)和各机型 PDEF 的完整记录一致，保留固件的原选项及顺序。

Copter、Plane／QuadPlane、Rover 和 Tracker 4.5.6 新登记 1,798 条常用显示、通知、只读状态与日志说明。登记依据包括各机型 4.5.6 的官方 PDEF、源码标签及固件清单中独立的构建身份。仅复用同机型、同参数组、原文与完整指纹一致且译文无冲突的说明。Sub 4.5.6 暂缺完整官方参数文件，保留现有显示。

Copter、Plane／QuadPlane、Rover、Sub、Tracker 4.7.0 新增 2,668 条显示、读数状态和日志说明。官方固件分发表与各机型正式标签均指向 [1511f271](https://github.com/ArduPilot/ardupilot/commit/1511f27194f1dcc3728270883047bdf022b3fd53)。从该提交读取固定源码，以该提交自带的生成器核对完整 PDEF 记录后登记，按各机型精确来源保留原记录字段。

### ArduSub 4.0.0–4.0.2

从三份带版本来源的官方参数文件中登记 90 条常见只读状态、传感器标识、显示和通用日志说明，每个正式构建 30 条。板卡分发记录及完整上游提交均与参数文件标签对应。

### ArduPilot 4.5 系列显示与日志

本组扩展 4.5 系列的屏显、通知灯、只读状态和通用日志说明，分别用版本化官方参数文件的标签、正式固件分发表及上游完整提交核对来源。各版仅登记同机型、同参数组、原英文和完整指纹一致的已审阅译文。有不同构建或缺少文件的版本保留现有英文。

| 机型 | 本批登记的版本 | 新说明 |
| --- | --- | ---: |
| Copter | 4.5.0、4.5.1、4.5.2、4.5.3、4.5.4、4.5.5 | 4,801 |
| Plane／QuadPlane | 4.5.0、4.5.1、4.5.2、4.5.3、4.5.4、4.5.5 | 4,801 |
| Rover | 4.5.0、4.5.1、4.5.2、4.5.3、4.5.4、4.5.5 | 482 |
| Sub | 4.5.1、4.5.3 | 46 |
| Tracker | 4.5.0、4.5.1、4.5.2、4.5.3、4.5.4、4.5.5 | 84 |

### ArduPilot 4.6 系列显示与日志

4.6.0 至 4.6.2 逐版核对原文件标签和正式构建后登记。通过同机型、同参数组和完整指纹复用审阅过的显示、通知、只读状态和通用日志说明。

| 机型 | 本批登记的版本 | 新说明 |
| --- | --- | ---: |
| Copter | 4.6.0、4.6.1、4.6.2 | 2,574 |
| Plane／QuadPlane | 4.6.0、4.6.1、4.6.2 | 2,574 |
| Rover | 4.6.0、4.6.1、4.6.2 | 225 |
| Tracker | 4.6.0、4.6.1、4.6.2 | 42 |

### 已登记版本的只读状态

在已核对的 41 个 ArduPilot 构建中补齐 698 条官方明确标记为只读的说明，涵盖设备标识、传感器状态和固件统计。只复用同机型、同参数组、原英文和完整记录指纹一致的审核译文。无精确审核记录或译文冲突的字段沿用现有英文。

另逐项审阅原英文，补齐传感器设备编号、校准所得地面气压、GPS 的 CAN 节点编号和 EEPROM 格式版本共 498 条说明，按各正式版本的完整记录指纹匹配。首批将 38 条 `STAT_RESET` 和 9 条存在译法冲突的 Tracker `STAT_FLTTIME` 单列复核。

Copter 和 Plane／QuadPlane 的 4.4.0–4.4.3，以及 Rover 4.7.1，首次登记 325 条只读诊断说明。范围包括设备编号、气压和温度诊断、GPS 节点、累计状态及频率读数。各构建通过官方分发表、发布目录中的完整构建记录、源码标签和原始 PDEF 核对。该批将 `STAT_RESET` 单列复核。

Copter 4.3.0–4.3.7 和 Plane／QuadPlane 4.3.0–4.3.5、4.3.7 补充 474 条只读诊断说明。每条均复用同机型 4.3.8 原文和完整记录指纹一致的译文。本批各构建的 `STAT_RESET` 可写入清零，保留英文。冻结分发表中没有 Plane 4.3.6 的正式构建身份。

Copter 4.2.0–4.2.3、Plane／QuadPlane 4.2.0–4.2.2 和 Rover 4.2.0–4.2.2 补充 309 条只读诊断说明。每条均绑定正式构建和原始 PDEF 的完整记录。Rover 的 21 条早期设备编号说明按同版原件审译。可写入清零的 `STAT_RESET` 保留英文。

Copter 4.1.0–4.1.5、Plane／QuadPlane 4.1.2–4.1.6、Rover 4.1.0–4.1.4 和 Sub 4.1.0 增加 486 条只读诊断说明。各条复用同机型原英文和完整记录指纹一致的已审译文。可写入清零的 `STAT_RESET` 保留英文。Plane 4.1.0／4.1.1 缺少正式版本 PDEF 索引条目，Sub 4.1.1 的 PDEF 源码标签与正式发布构建不一致，这三个版本沿用现有英文路径。

Plane／QuadPlane 4.7.3 的正式 PDEF 补入 21 条 GPS 说明，包括接收机类型、更新间隔、延迟、两路天线位置和 CAN 节点迁移。后续为 36 个正式版本补充 `GPS_COM_PORT2` 勘误。旧键属于第二个接收机。在支持相应后端的固件上，源码将旧值迁移到 `GPS2_COM_PORT`，原英文误写为 `GPS1_COM_PORT`。[固定官方 PDEF](https://firmware.ardupilot.org/Plane/stable-4.7.3/__METADATA__/apm.pdef.xml)

沿用同机型、同 GPS 组、同键及同完整指纹的审译说明，另为 Copter、Plane 和 Rover 的 29 个已登记正式版本补入 203 条。逐条核对固定 PDEF，单位、范围及位号保持原定义。

13 个已登记的正式版本另补 `INS_LOG_BAT_MASK`。说明保留了选择记录批量数据的 IMU 位掩码，以及下次重启生效的条件。

按同机型、同组、同键、同英文和完整记录指纹，在现行范围内对应的正式 PDEF 复用 400 条已审说明。逐条核对目标的原始字段。`AFS_TERMINATE` 另有正文与功能之间的差异。后续为 30 个正式版本补充 `COMPASS_CAL_FIT` 中文勘误。固定实现只对优先级第一且标记为外置的罗盘使用原阈值，其余罗盘使用两倍值，校准还要满足其他检查。后续按固定版本补齐 81 条 `STAT_RESET` 中文说明。显示值是自 2016 年 1 月 1 日 00:00:00 UTC 起的上次复位时间戳，单位为秒。45 条记录对应值变化或为零即触发复位的旧实现，36 条对应仅零值触发的实现。全部保留 PDEF 原有只读标记。[早期统计实现](https://github.com/ArduPilot/ardupilot/blob/2a3dc4b7bf2507120f7378a7b2fde73185e0c325/libraries/AP_Stats/AP_Stats.cpp) · [近期统计实现](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_Stats/AP_Stats.cpp)

四屏 OSD 的横纵坐标共复用 4,704 条正式说明。普通 OSD 与仅适用于 MSP OSD 的记录各自核对来源，每条保留目标固件的原文和完整字段指纹。

另有 1,760 条四屏 OSD 显示开关和 55 条仪表、接口说明按正式 PDEF 收录。已有译文须匹配同机型、原文和完整字段。

此次由 30 份固定正式 PDEF 新增 47,016 条说明。该范围有 131,970 个唯一键，其中 124,079 条已有中文。在同一分区与参数组内、完整字段一致的重复定义新增 895 条说明，按键只计一次。另有六份恢复的 Sub 与 Tracker 完整 PDEF 新增 928 条说明，其中 220 条也符合上述重复定义条件。36 份已纳入本阶段统计的完整原件合计 155,036 个唯一键，已有 144,890 条中文说明。分组或字段冲突、动态 Lua 和已确认原文冲突的说明保留英文；另有登记版本仅保留官方摘录。

现行范围的 81 份正式 PDEF 原件均已找齐。接入最后 45 份恢复原件新增 134,936 条说明，现行完整原件合计 338,289 个版本目标，已有 333,302 条中文说明。核心回归复核了五处正文与该版本实现冲突，Sub 4.7.3 的 `RCMAP_FORWARD` 和 `RCMAP_LATERAL`、Plane 4.7.3 的 `TECS_HDEM_TCONST`、Plane 4.4.4 的 `TKOFF_LVL_ALT`、Rover 4.7.3 的 `FS_GCS_ENABLE` 均保留英文。无译文、无法核实定义及范围外的项目保留英文。

Plane 4.6.0 补齐 `BATT_ESC_MASK` 的电调监测说明，沿用同机型审译并保留原 32 个位标签。[固定源码](https://github.com/ArduPilot/ardupilot/blob/9cc2b9d59a54868be94e53bd45fc4279e33f6b9f/libraries/AP_BattMonitor/AP_BattMonitor_ESC.cpp#L44-L85)

Copter、Plane 和 Rover 的 17 个正式版本补齐 `SERVO_VOLZ_MASK` 说明。旧版 PDEF 与同构建源码注释的位标签一致，均缺第 27 位标签，保留原字段。[固定源码](https://github.com/ArduPilot/ardupilot/blob/710b94a8851d723a3293cc459b2bfa7d74e1759d/libraries/AP_Volz_Protocol/AP_Volz_Protocol.cpp#L18-L24)

在 Copter、Plane 和 Rover 的 15 个正式版本中，新增 112 条精确着陆信标仿真说明。每条按同一版本的完整 PDEF 记录匹配，覆盖开关、经纬度、更新频率、覆盖形状、轴向、距离选项及随模拟船舶移动。[固定信标仿真实现](https://github.com/ArduPilot/ardupilot/blob/53ad2c2a2c7e7ae220cd140013510459c4c2e6a4/libraries/SITL/SIM_Precland.cpp)

Plane 4.4.0–4.4.3、4.5.0 和 4.6.0 补充 SBP 日志掩码中文说明。固定源码按消息类型筛选 SBRH 和 SBRM，原英文继续显示 SBR1 和 SBR2。4.7.1 已移除对应日志调用，保留英文。[SBP 固定实现](https://github.com/ArduPilot/ardupilot/blob/9cc2b9d59a54868be94e53bd45fc4279e33f6b9f/libraries/AP_GPS/AP_GPS_SBP.cpp)

Copter、Plane、Rover 和 Sub 的 30 个正式版本新增 60 条相机快门继电器说明。说明区分触发逻辑电平与支持反相版本的实际引脚电平，并标明原文引用的 RELAY_DEFAULT 属于旧版。[固定相机继电器实现](https://github.com/ArduPilot/ardupilot/blob/1511f27194f1dcc3728270883047bdf022b3fd53/libraries/AP_Camera/AP_Camera_Relay.cpp)

45 个 ArduPilot 正式版本的 `SIM_BAR3_GLITCH` 新增中文勘误。原英文保留。参照对应构建源码，中文说明该参数在第三个模拟气压计启用时叠加高度偏移，单位为米。各版本的原始字段和记录指纹原样保留。[固定气压计模拟后端](https://github.com/ArduPilot/ardupilot/blob/2a3dc4b7bf2507120f7378a7b2fde73185e0c325/libraries/AP_Baro/AP_Baro_SITL.cpp#L111-L124)

70 个 ArduPilot 正式版本补齐 210 条源码勘误。`EFI_THRLIN_COEF2/3` 分别说明二次项和三次项，中文指出固定公式与原括注的差异。`SIM_ARSPD2_FAIL` 说明对应第二个模拟空速传感器，区分原枚举标签和固定代码的替代值语义，并注明后续故障压力可能覆盖该值。各目标保留原始英文、选项、范围、单位字段和完整记录指纹。

另为 19 个正式版本补充 EFI 油门线性化一次项的中文勘误，区分系数 1 的恒等情形与拟合阶数。Tracker 四份正式 PDEF 共补 16 条空速使用说明，保留原选项并区分共享空速库的使用判定与跟踪机的俯仰、偏航控制。

13 个正式版本新增 AIS 船舶列表容量说明。4.7 的共同遥测流使用 MAVx_ADSB；两份旧 Tracker 固定源码保留 AIS_VESSEL 的单独发送路径，其默认遥测流不包含该消息。原英文、范围与指纹按各版保留。

30 个 ArduPilot 正式版本补充圆形围栏半径说明。中文区分以 Home 点为中心的水平越界判定与各机型按 FENCE_ACTION 处理越界的逻辑。保留原英文、米单位和 30–10000 范围。

按五个固定固件提交补 46 条电池监测说明。Rover 的功率限幅路径读取主监测器，次级监测器的同类字段保留并注明适用范围。Tracker 4.5.7 的常规解锁路径未调用这些共享容量检查。Sub 4.7.1 的电池汇总掩码复用同指纹且语义核实过的说明。

补充 Sub、Tracker 的罗盘学习和 Plane 地形跟随共 10 条正文。中文按实际源码解释各机型的偏移保存路径及地形模式位掩码，保留官方英文和原选项。

按 17 个固定 Rover 固件提交补 34 条水平位置与速度前馈说明。中文区分二维位置误差、目标速度以及速度反馈和前馈，原英文、范围与步进保留。

补充 42 条正式 PDEF 的地面转向积分限幅与直升机总距油门曲线端点说明。原文、原单位和字段保留，固定源码确认的单位及端点差异附中文勘误。

补充 15 条早期正式 Copter 地面站心跳超时及 Plane 遥控失效说明。中文说明实际超时来源、原枚举中的兼容项，以及输入失效与触发动作的区别。

按正式固件来源补充 11 条位置控制倾角限制说明。注明 Plane 旧版与 4.7.0 的倾角参数名称，以及 Copter 和 Sub 4.7.0 的姿态控制参数与运行时覆盖顺序。

补齐 5 个旧版 Plane 中实际注册的内燃机启停输入通道说明。另 4 个正式版本的 PDEF 保留旧注释，固件只迁移旧设置且不再注册原键，暂留原文。

按固定 Plane 源码补 33 条着陆距离模型和进近空速说明。保留英文、范围、步进及每个正式版本的原记录指纹。

补充 9 条 Rover 解锁条件及 Plane 自动着陆方向偏移说明。按固定代码解释安全开关、原共享标签以及罗盘与地面航迹方向的区别。

Copter、Plane 和 Rover 的 34 个正式版本目标补齐了 `AFS_GCS_TIMEOUT` 数据链路超时说明。两种原文仅末尾空格不同，分别保留原文及完整记录指纹，单位沿用秒。

### ArduPilot 模拟器的固定源码说明

Windows Stable/Beta 的 ArduPilot 4.7.3 使用已发布模拟器构建 `7881f752`。Windows 和 Linux 的 4.8.0-dev 分别匹配 `fe7540b4`、`373b86e8`。每个构建的参数文档由对应提交的原版生成器和校验过的输入生成，分别保留 Copter、Plane 和 Rover 的完整记录。Heli 使用其构建对应的 Copter 共用文档。主组件报告的版本类型和构建指纹须同时匹配，方可读取本地资源。[Windows Stable/Beta 源码](https://github.com/ArduPilot/ardupilot/tree/7881f7523ec89641bd8b12da40573f7bf38ea9d1) · [Windows Dev 源码](https://github.com/ArduPilot/ardupilot/tree/fe7540b4117ba6d4a7e56a2fa1969888643f27c3) · [Linux Dev 源码](https://github.com/ArduPilot/ardupilot/tree/373b86e8b5bf4c7ea267c0d54dd0e1f74544a50a)

九份原文档共含 53,549 条原始记录，按构建、机型与原键计为 51,596 项。已复用 41,274 条同机型完整记录和 88 条机型间完全相同的库记录。另有 152 条的中文说明与已审记录一致，只复制说明文字，继续使用目标版本自己的范围、选项、重启标记和完整记录指纹。另有 1,980 条按人工审定的措辞与目标指纹登记。另补齐 810 条模拟惯导温漂系数。固定实现区分 IMU 实例、轴向和多项式阶次，原英文照常显示。 依据固定实现核清 18 组电池、罗盘、串口、温度日志和低油门判定说明，新增 127 条。同批剩余原文清单中又完成 246 组、2,187 条分构建说明。第 4 和第 5 个 IMU、第二个 GPS 和空速传感器的编号按各自固定实现核对。字段变化或旧译有分歧的 442 条说明也已按目标记录逐项核对。固定源码明确地面站失联按 FS_GCS_TIMEOUT 计时，飞行模式开关按实际有效 PWM 分档。同组、完整字段一致的重复定义又新增 429 条，按键只计一次。同名共用说明 213 条，按原文顺序逐条附译 1,023 条，官方 Lua 脚本参考 2,090 条。合计 50,815 条可显示中文，其余 781 个键包括 762 个动态 Lua 实例及 19 个静态参数。固定模拟器目录仍按构建匹配。[模拟器资源](../localization/parameters/simulator-first-batch.xml) · [生成脚本](../scripts/localization/build_simulator_parameter_catalog.py)

### PX4 分版参数说明

参数页使用当前主飞控组件已经收到的固件版本、构建指纹、厂商和板卡身份，匹配官方板包。有组件元数据的版本还核对其地址与完整 CRC。中文说明按对应板包的完整参数记录登记，并显示原英文、单位、范围和选项顺序。身份不足、构建不符或记录尚未审核时，显示现有英文说明。

| 板包实际版本 | 已登记板型 | 参数页使用的组件身份 |
| --- | --- | --- |
| 1.7.0、1.8.0–1.8.2、1.9.0–1.9.2、1.10.0–1.10.1 | FMUv5 | 主飞控 AUTOPILOT_VERSION（148）完整线上身份 |
| 1.11.0–1.11.3 | FMUv6X | 主飞控 AUTOPILOT_VERSION（148）完整线上身份 |
| 1.12.1–1.12.3 | FMUv6X | 旧版 COMPONENT_INFORMATION（395） |
| 1.13.0–1.13.3 | FMUv6X | COMPONENT_METADATA（397） |
| 1.15.0 | FMUv5、FMUv5X、FMUv6C、FMUv6U、FMUv6X、FMUv6XRT、Cube Orange、Cube Orange+、Cube Yellow、ARK FMUv6X、CUAV Nora、CUAV X7 Pro、Holybro Kakute H7 Mini、H7 v2、Holybro Durandal、Matek H743、H743 Mini、H743 Slim、Holybro Pix32 v5、ARK Pi6X、ModalAI Flight Core v1、ModalAI Flight Core v2、mRo X21、mRo X21-777、mRo Pixracer Pro、mRo Ctrl Zero Classic、F7、F7 OEM、H7、H7 OEM、NXP FMUK66-E、NXP FMUK66-V3、FMUv3、FMUv4、FMUv4Pro、SIYI N7、SmartAP AirLink、AV X-v1、SPRacing H7 Extreme、ThePeach K1、ThePeach R1、UVify Core、Raspberry Pi Pico、Omnibus F4SD、Flywoo GN-F405、Holybro Kakute F7、Diatone Mamba F405 MK2、FMUv2、Bitcraze Crazyflie、Crazyflie 2.1 | COMPONENT_METADATA（397） |
| 1.16.0、1.16.2 | FMUv5、FMUv5X、FMUv6C、FMUv6U、FMUv6X、FMUv6XRT、Cube Orange、Cube Orange+、Cube Yellow、ARK FMUv6X、CUAV Nora、CUAV X7 Pro、CUAV 7-Nano、Holybro Kakute H7、H7 Mini、H7 v2、H7 Wing、Holybro Durandal、Matek H743、H743 Mini、H743 Slim、Auterion FMUv6S、Holybro Pix32 v5、MicoAir H743 AIO、MicoAir H743 V2、MicoAir H743、HKUST NXT v1、HKUST NXT Dual、ARK FPV、ARK Pi6X、ModalAI Flight Core v1、ModalAI Flight Core v2、Corvon 743v1、X-MAV AP-H743 V2、mRo X21、mRo X21-777、mRo Pixracer Pro、mRo Ctrl Zero Classic、F7、F7 OEM、H7、H7 OEM、3DR Ctrl Zero H7 OEM Rev G、NXP FMUK66-E、NXP FMUK66-V3、NXP Tropic Community、FMUv3、FMUv4、FMUv4Pro、AirMind MindPX v2、SIYI N7、SmartAP AirLink、ATL Mantis Edu、AV X-v1、SPRacing H7 Extreme、ThePeach K1、ThePeach R1、UVify Core、ZeroOne X6、Raspberry Pi Pico、Omnibus F4SD、Flywoo GN-F405、Holybro Kakute F7、Diatone Mamba F405 MK2、FMUv2、Bitcraze Crazyflie、Crazyflie 2.1 | COMPONENT_METADATA（397） |
| 1.17.0 | FMUv5、FMUv5X、FMUv6C、FMUv6U、FMUv6X、FMUv6XRT、Cube Orange、Cube Orange+、Cube Yellow、ARK FMUv6X、CUAV FMUv6X、Auterion FMUv6X、CUAV Nora、CUAV X7 Pro、CUAV 7-Nano、Holybro Kakute H7、H7 Mini、H7 v2、H7 Wing、H7 Dual IMU、Holybro Durandal、Matek H743、H743 Mini、H743 Slim、Auterion FMUv6S、Holybro Pix32 v5、MicoAir H743 AIO、MicoAir H743 V2、MicoAir H743、CUAV X25 Evo、HKUST NXT v1、HKUST NXT Dual、ARK FPV、ARK Pi6X、ModalAI Flight Core v1、ModalAI Flight Core v2、Corvon 743v1、NarinFC H7、X-MAV AP-H743 V2、mRo X21、mRo X21-777、mRo Pixracer Pro、mRo Ctrl Zero Classic、F7、F7 OEM、H7、H7 OEM、3DR Ctrl Zero H7 OEM Rev G、NXP FMUK66-E、NXP FMUK66-V3、NXP MR-Tropic、NXP Tropic Community、FMUv3、FMUv4、FMUv4Pro、AirMind MindPX v2、SIYI N7、SmartAP AirLink、Accton Godwit GA1、ATL Mantis Edu、AV X-v1、RadioLink PIX6、SPRacing H7 Extreme、ThePeach K1、ThePeach R1、UVify Core、XC-Fly XC-SLAM、XC-Fly XC-Slim、ZeroOne X6、Raspberry Pi Pico、Omnibus F4SD、Flywoo GN-F405、Holybro Kakute F7、Diatone Mamba F405 MK2、FMUv2、Bitcraze Crazyflie、Crazyflie 2.1 | COMPONENT_METADATA（397） |
| 1.18.0 | FMUv6C、FMUv6U、FMUv6X、FMUv6XRT、FMUv5、FMUv5X、Cube Orange、Cube Orange+、Cube Yellow、ARK FMUv6X、CUAV FMUv6X、Auterion FMUv6X、CUAV Nora、CUAV X7 Pro、CUAV 7-Nano、Holybro Kakute H7、H7 Mini、H7 v2、H7 Wing、H7 Dual IMU、Holybro Durandal、Matek H743、H743 Mini、H743 Slim、Auterion FMUv6S、ARK FMUv6S、Holybro Pix32 v5、MicoAir H743 AIO、MicoAir H743 LITE、MicoAir H743 V2、MicoAir H743、CUAV X25 Evo、X25 Mega、X25 Super、HKUST NXT v1、HKUST NXT Dual、ARK FPV、ARK Pi6X、ModalAI Flight Core v1、ModalAI Flight Core v2、Corvon 743v1、743v2、V5、GearUp AirBrainH743、NarinFC H7、X-MAV AP-H743 V2、X-MAV AP-H743 R1、mRo X21、mRo X21-777、mRo Pixracer Pro、mRo Ctrl Zero Classic、F7、F7 OEM、H7、H7 OEM、3DR Ctrl Zero H7 OEM Rev G、NXP FMUK66-E、NXP FMUK66-V3、NXP MR-Tropic、NXP Tropic Community、FMUv3、FMUv4、FMUv4Pro、AirMind MindPX v2、SIYI N7、SmartAP AirLink、3DR Ctrl N1、Accton Godwit GA1、Aedrox H7、ATL Mantis Edu、AV X-v1、CBUnmanned H753 SOM、RadioLink PIX6、SAAM SAAMPIX v1.1、SPRacing H7 Extreme、SVehicle E2、ThePeach K1、ThePeach R1、UVify Core、ZeroOne X6、Raspberry Pi Pico、Omnibus F4SD、Flywoo GN-F405、Holybro Kakute F7、Diatone Mamba F405 MK2、FMUv2、Bitcraze Crazyflie、Crazyflie 2.1 | COMPONENT_METADATA（397） |
| 1.16.1-rc2 | FMUv6C、FMUv6X | COMPONENT_METADATA（397），按实际 RC2 版本码匹配 |

官方 1.16.1 发布页上的这两个附件使用内嵌 RC2 标识，实际版本码为 `0x011001c0`。正式版码 `0x011001ff` 无法匹配这两个 RC2 目录。组件身份来自已收到的帧。PX4 1.12 系列使用旧报文时也沿用相同的板卡与 CRC 匹配条件。13 个已登记的旧版默认板包采用 AUTOPILOT_VERSION 的版本码、八个原始构建字节、厂商、产品与线上板号匹配。说明来自官方附件内的原始参数 XML。同板型的已查发布变体可能缺少某些键，已对照的同名记录字段均一致。其他构建、板型和未登记键继续使用英文。[PX4 1.12.3](https://github.com/PX4/PX4-Autopilot/releases/tag/v1.12.3) · [PX4 1.15.0](https://github.com/PX4/PX4-Autopilot/releases/tag/v1.15.0) · [PX4 1.16.1](https://github.com/PX4/PX4-Autopilot/releases/tag/v1.16.1)

说明已覆盖部分日志、状态、电池、通信、传感器、遥控、估计器和接口设置。同键同原文在语境一致时可以复用中文，每个目标继续保留自己的完整记录指纹与原始字段。507 个采用组件元数据的板包共有 885,507 个展开参数，13 个旧版默认板包共有 9,343 个。译文范围以[完整分版审计源（gzip）](../localization/parameters/px4-sd-logging.zh-CN.xml.gz)为准。该文件采用 schema 5，按原顺序保存参数集，只有完整字段相同的记录才共享词条。每个板包独立保存身份、来源与指纹。完整记录和有序集合的 SHA-256 在读取时校验。

从仓库根目录运行以下命令展开为便于审阅的 schema 1 XML。输出路径须为新文件。展开时还原字段、顺序与译文，XML 排版与属性顺序可不同。完成审阅后再执行第二条命令重新打包。构建会核对 [组件校验表](../localization/parameters/px4-component-crcs.xml)，直接嵌入压缩资源。

```sh
python scripts/localization/build_parameter_catalog.py --expand-px4-audit audit.xml
python scripts/localization/build_parameter_catalog.py --pack-px4-audit audit.xml
```

[1.17.0](https://github.com/PX4/PX4-Autopilot/blob/d6f12ad1c4f70ad3230afd7d86e971421e02fef4/.github/workflows/build_all_targets.yml#L254) 和 [1.18.0](https://github.com/PX4/PX4-Autopilot/blob/935addf1d6bec6e955b155494a52e7eb4b750eb3/.github/workflows/build_all_targets.yml#L296) 的发布流程按版本归档元数据。可从 `https://px4-travis.s3.amazonaws.com/Firmware/{tag}/{target}/parameters.json.xz` 取对应原件，先核对压缩字节的 CRC 与板包组件清单声明，再核对解压后元数据的 SHA-256 和每条完整记录指纹。运行时仍以组件清单 CRC 区分板包。

1.17.0 和 1.18.0 的上述 30 个归档板包共有 37,285 条参数，已附中文 36,731 条，仍有 554 条保留英文。

另补入 1.15.0 的 11 个正式板包及 1.16.0、1.16.2 各 13 个正式板包，新增 43,513／43,966 条中文说明。1.15.0 使用同提交的 1.15.0-rc2 归档，Flywoo 的归档目录带有 dirty 后缀。1.16.0 和 1.16.2 使用 1.16.2 同板归档。仅在压缩参数文件 CRC 与正式包组件清单相符、配套 XML 与映像内 XML 的 SHA-256 相同后复用资料。每个正式板包仍按自己的版本、构建、线上身份和组件清单 CRC 识别。归档目录名不参与运行时识别。

在 67 个正式板包中新增 3,610 条说明，覆盖 ADS-B 接收列表、模式槽位、日志主题和传感器坐标等。原始选项和单位不变。当前正式包共有 1,822 条未附中文。754 条涉及本次未纳入的用途，530 条涉及着陆参考估计，141 条涉及操作控制，86 条涉及安装或校准。另有 40 条地面车参数的公式引用与原键不同，253 条外设记录的正文与微秒单位不一致，18 条测试字段只有键名。板包登记数不代表说明已全译。

PX4 1.14 及以上已登记 349 个正式默认板包，626,526 个版本参数中有 625,394 条中文说明。两个 1.16.1-rc2 默认板包另计，4,019 个参数中有 4,015 条中文说明。Cube Orange 使用线上板号 `4118`（`0x1016`），Cube Orange+ 使用 `4184`（`0x1058`）。两者的封包板号分别为 `140` 和 `1063`。PX4 1.18.0 的两个默认包所含参数元数据逐字节一致，Cube Orange+ 复用 1,879 条已审说明并保留两条英文。ARK 和 CUAV 的 FMUv6X 默认包共复用 3,693 条已审说明。28 条的串口选项按各板原件保留。登记适用于表中各官方默认板包的精确构建和组件清单 CRC。

PX4 1.18.0 Auterion FMUv6X 的官方默认包通过 `AUTOPILOT_VERSION` 报告厂商号 `0`、产品号和线上板号 `53`，组件 CRC 为 `0x8ea11289`。首次登记时复用 1,843 条完整记录一致的中文说明。[固定板卡配置](https://github.com/PX4/PX4-Autopilot/blob/935addf1d6bec6e955b155494a52e7eb4b750eb3/boards/auterion/fmu-v6x/src/board_config.h#L478-L480)

Auterion FMUv6X 1.18.0 另有 14 条内燃机（ICE）中文说明。该批完成时有 1,863／1,866 条中文说明。后续审阅为 `ICE_STRT_DUR` 补充了中文说明，保留英文原文、秒单位和原范围。[固定 ICE 实现](https://github.com/PX4/PX4-Autopilot/blob/935addf1d6bec6e955b155494a52e7eb4b750eb3/src/modules/internal_combustion_engine_control/InternalCombustionEngineControl.cpp#L363-L387)

PX4 1.18.0 的 ARK、CUAV 与 Auterion FMUv6X 再补 19 条传感器、串口直通、PWM 接口电压及转速说明。原单位和选项按各板原件保留。ARK 的 `IMU_GYRO_FFT_LEN` 后续已补充中文说明，解释实现采用采样点数的差异，保留原单位 Hz 和全部原选项。[固定 FFT 实现](https://github.com/PX4/PX4-Autopilot/blob/935addf1d6bec6e955b155494a52e7eb4b750eb3/src/modules/gyro_fft/GyroFFT.cpp#L84-L144)

PX4 1.17.0 Cube Orange 和 Cube Orange+ 的两个默认包各有 1,962 个原始参数，首次登记时各提供 1,960 条中文说明。两包后来均补入 `PCA9685_DUTY_EN` 的中文说明，保留全部 16 个位选项。两包共用原参数记录，线上板号和组件 CRC 分别登记。

PX4 1.16.0 和 1.16.2 的 Cube Orange 与 Cube Orange+ 默认包各有 1,994 个原始参数，各提供 1,991 条中文说明。四包的完整参数记录相同，版本、构建、线上板号及组件 CRC 仍按各板包核对。

PX4 FMUv5X 的五个正式默认包共提供 9,770／9,795 条中文说明。1.16.0 和 1.16.2 共享完整参数集，两个构建分别匹配。FMUv5X 的线上板号为 51。

CUAV Nora 五个正式默认板包提供 10,079／10,095 条中文说明。Nora 和 CUAV FMUv6X 的线上板号均为 76，各版使用不同的组件 CRC 区分官方包。Nora 1.16.0 和 1.16.2 共用完整说明集，两个构建分别匹配。

CUAV X7 Pro 五个正式默认板包提供 10,156／10,180 条中文说明。它与 Nora 及 CUAV FMUv6X 的线上板号相同，由对应官方包的组件 CRC 区分。X7 Pro 的封包板号为 1010，线上板号为 76。

同版本源码核对后，为 193 个板包的 439 条 LPE 光流与 GPS、MicroStrain 安装偏移及姿态变换、UWB 偏移说明补充中文勘误。完整英文、单位、原字段和每条记录指纹照常显示。[LPE 固定实现](https://github.com/PX4/PX4-Autopilot/tree/935addf1d6bec6e955b155494a52e7eb4b750eb3/src/modules/local_position_estimator/sensors) · [MicroStrain 固定实现](https://github.com/PX4/PX4-Autopilot/tree/935addf1d6bec6e955b155494a52e7eb4b750eb3/src/drivers/ins/microstrain) · [UWB 固定实现](https://github.com/PX4/PX4-Autopilot/tree/935addf1d6bec6e955b155494a52e7eb4b750eb3/src/drivers/uwb/uwb_sr150)

PX4 1.15.0 至 1.18.0 的 231 个正式包新增 233 条中文说明，覆盖 PCA9685 占空比、PPS 捕获、AFBR 测距回差、陀螺仪 FFT 长度和发动机单次起动时长。每条说明关联该板包的完整原始记录。增强汉化附加源代码核对后的说明，英文正文及各原字段仍可查阅。[PCA9685 固定实现](https://github.com/PX4/PX4-Autopilot/blob/935addf1d6bec6e955b155494a52e7eb4b750eb3/src/drivers/pca9685_pwm_out/main.cpp) · [PPS 固定实现](https://github.com/PX4/PX4-Autopilot/blob/54f0455ffcd755534539a7cf33a09a20bf71d29d/src/drivers/pps_capture/PPSCapture.cpp) · [AFBR 固定实现](https://github.com/PX4/PX4-Autopilot/blob/935addf1d6bec6e955b155494a52e7eb4b750eb3/src/drivers/distance_sensor/broadcom/afbrs50/AFBRS50.cpp) · [陀螺仪 FFT 固定实现](https://github.com/PX4/PX4-Autopilot/blob/935addf1d6bec6e955b155494a52e7eb4b750eb3/src/modules/gyro_fft/GyroFFT.cpp) · [发动机固定实现](https://github.com/PX4/PX4-Autopilot/blob/935addf1d6bec6e955b155494a52e7eb4b750eb3/src/modules/internal_combustion_engine_control/InternalCombustionEngineControl.cpp)

针对上述历次补录，`--px4-exact-default-boards` 以开发线审阅提交 `8ee5cc26b` 中的 ARK、Auterion 和两个 Cube 板包为依据，核对 FFT 长度、单次起动时长及 PCA9685 占空比说明。板级审阅提交 `49d5139aa` 为 1.18.0 的 ARK、CUAV、Auterion FMUv6X 及 FMUv5 默认包补入 `PWM_AUX_FAIL9` 的说明。测试对照各自的键、英文、中文、单位及完整选项，并检查来源和其他板包缺失记录的回退。

156 个正式板包新增 403 条板级 PWM 中文说明。236 条说明捕获输入及其对应的功能参数，167 条说明各定时器组在该板包提供的协议选项。每条按同版板级定时器定义和实际参数元数据核对，增强汉化保留原文与原选项。[固定定时器元数据生成器](https://github.com/PX4/PX4-Autopilot/blob/935addf1d6bec6e955b155494a52e7eb4b750eb3/Tools/module_config/output_groups_from_timer_config.py) · [Durandal 固定板级定义](https://github.com/PX4/PX4-Autopilot/blob/935addf1d6bec6e955b155494a52e7eb4b750eb3/boards/holybro/durandal-v1/src/timer_config.cpp)

88 个正式板包新增 161 条载具参数中文说明。核对固定版本的 UUV 姿态和坐标系选项，以及差速和麦克纳姆轮车辆的偏航前馈单位与旧参数引用。各板包按完整原始记录匹配。[UUV 固定实现](https://github.com/PX4/PX4-Autopilot/blob/935addf1d6bec6e955b155494a52e7eb4b750eb3/src/modules/uuv_pos_control/uuv_pos_control.cpp) · [Rover 固定实现](https://github.com/PX4/PX4-Autopilot/blob/54f0455ffcd755534539a7cf33a09a20bf71d29d/src/lib/rover_control/RoverControl.cpp)

冻结的 222 个非默认发布列项中，已登记 149 个正式通用主飞控变体。这组变体共有 244,138 条版本参数，其中 243,448 条有中文说明。此次覆盖机型用途、串口或总线配套及普通板级变体，按实际组件清单 CRC 与各自正式源码匹配。另有 1 项实际是 dirty、49 项开发或测量构建、8 项外设和 15 项专用变体，分别留档。正式默认主飞控 349 包按原口径汇总。

FMUv6X Multicopter 的 1.16.0、1.16.2、1.17.0 和 1.18.0 四个官方变体单列。四个变体提供 7,020／7,032 条中文说明，按各自组件清单 CRC 匹配。默认包仍按其各自的 CRC 显示。[PX4 1.18.0 发布页](https://github.com/PX4/PX4-Autopilot/releases/tag/v1.18.0)

新增的 44 个官方默认板包提供 77,467／77,650 条中文说明。AV X-v1 的五个版本使用编译配置所证实的零值厂商、产品和线上板号，仍要求精确构建和组件清单 CRC。9 个 CAN 外设包单独统计。外部参数原件缺失或 CRC 不符的板包继续显示原文。

SmartAP AirLink 的五个正式默认包提供 10,087／10,101 条中文说明。各版本按各自的构建和组件清单 CRC 匹配。原文与本板原字段或实现冲突的说明保留英文。[PX4 1.18.0 发布页](https://github.com/PX4/PX4-Autopilot/releases/tag/v1.18.0)

SIYI N7 的五个正式默认包提供 9,502／9,510 条中文说明。线上板号为 56，封包板号为 1123。1.16.0 和 1.16.2 共用相同的完整参数元数据，各自按实际构建匹配。[PX4 1.18.0 发布页](https://github.com/PX4/PX4-Autopilot/releases/tag/v1.18.0)

PX4 FMUv3、FMUv4、FMUv4Pro 和 AirMind MindPX v2 的十九个正式默认包提供 38,749／38,856 条中文说明。从 1.16.0 起登记的 AirMind 包使用线上板号 48；发布页 1.15.0 的映像内标为 dirty，单列。FMUv2 的五个原映像均已核对：1.15.0 声明的外部参数文件不可用，其余四版的现有文件 CRC 不符。[PX4 1.15.0 发布页](https://github.com/PX4/PX4-Autopilot/releases/tag/v1.15.0)

NXP FMUK66-E、FMUK66-V3、MR-Tropic 与 Tropic Community 的十六个正式默认包提供 31,323／31,418 条中文说明。两种 FMUK66 报告相同的线上板号 28，按各自组件 CRC 区分。Tropic Community 的官方封包将镜像大小上限字段置零，录入时核对了各版固定链接脚本中的实际闪存长度。[固定 Tropic Community 链接脚本](https://github.com/PX4/PX4-Autopilot/blob/935addf1d6bec6e955b155494a52e7eb4b750eb3/boards/nxp/tropic-community/nuttx-config/scripts/script.ld)

mRo Ctrl Zero Classic、F7／F7 OEM、H7／H7 OEM 与 3DR Ctrl Zero H7 OEM Rev G 的二十九个正式默认包提供 58,189／58,329 条中文说明。F7 与 F7 OEM 同报线上板号 141，各自按组件 CRC 区分。mRo H7 和 H7 OEM 同版本使用相同的参数元数据，3DR Rev G 在 1.17.0 和 1.18.0 与它们的原参数元数据相同。各包按自己的线上身份、组件 CRC 和固件构建登记。[PX4 1.18.0 发布页](https://github.com/PX4/PX4-Autopilot/releases/tag/v1.18.0)

mRo X21、X21-777 和 Pixracer Pro 的十五个正式默认包提供 30,336／30,410 条中文说明。三块板的线上板号分别为 33、136、4119，各自按完整构建与组件 CRC 匹配。Pixracer Pro 的封包板号为 1017。[PX4 1.18.0 发布页](https://github.com/PX4/PX4-Autopilot/releases/tag/v1.18.0)

X-MAV AP-H743 V2／R1、NarinFC H7 和 GearUp AirBrainH743 的八个正式默认包提供 14,325／14,353 条中文说明。X-MAV 两板的线上标识相同，由各自组件 CRC 区分。[PX4 1.18.0 发布页](https://github.com/PX4/PX4-Autopilot/releases/tag/v1.18.0)

Diatone Mamba F405 MK2、Flywoo GN F405 和 Omnibus F4SD 的十五份正式包已核对原映像。原映像声明的外部参数文件中，1.15.0 三包的文件不可用，其他十二包的现有外部文件 CRC 与映像声明不符，等待与声明一致的原件。

Corvon 743v1、743v2 和 V5 的六份正式默认板包提供 10,684／10,723 条中文说明。743v1 的 1.16.0、1.16.2 与同版本 MicoAir H743 有相同的完整参数元数据，分别使用各自的组件 CRC。各板包的原字段与指纹以原始板包为准。[PX4 1.18.0 发布页](https://github.com/PX4/PX4-Autopilot/releases/tag/v1.18.0)

ModalAI Flight Core v1 和 v2 的十个正式默认板包提供 19,568／19,619 条中文说明。两种板型分别使用线上板号 41775 和 41776，构建和元数据 CRC 按各包登记。1.15.0 原件与固定分发记录及映像内的构建相互核实。[PX4 1.15.0 发布页](https://github.com/PX4/PX4-Autopilot/releases/tag/v1.15.0)

ARK FPV 和 ARK Pi6X 的九个正式默认板包提供 13,553／13,584 条中文说明。FPV 的线上板号为 59，Pi6X 1.15.0 为 57，后续为 58。Pi6X 1.15.0 的官方附件由固定分发记录和实际内嵌构建交叉核实。1.17.0 ARK DIST 为 CAN 测距节点，单列为外围设备。[固定 DIST 板卡配置](https://github.com/PX4/PX4-Autopilot/blob/d6f12ad1c4f70ad3230afd7d86e971421e02fef4/boards/ark/dist/default.px4board)

HKUST NXT v1 和 NXT Dual 的八个正式默认板包共提供 13,914／13,944 条中文说明。两块板均报告厂商号 7052 和线上板号 54，以原组件 CRC 区分。1.16.0 和 1.16.2 同板型使用相同的原参数元数据，各构建分别匹配。发布页 1.16.1 的两份 NXT 附件均内嵌 RC2，单列为待审先行版。[PX4 1.16.1 发布页](https://github.com/PX4/PX4-Autopilot/releases/tag/v1.16.1)

CUAV X25 Evo 1.17.0／1.18.0 与 X25 Mega、X25 Super 1.18.0 共提供 7,645／7,692 条中文说明。四个默认板包均使用线上板号 76，各自按构建与组件 CRC 匹配。47 条保留英文，其中 43 条的上游说明与板卡字段或驱动实现冲突。[PX4 1.17.0](https://github.com/PX4/PX4-Autopilot/releases/tag/v1.17.0) · [PX4 1.18.0](https://github.com/PX4/PX4-Autopilot/releases/tag/v1.18.0)

Holybro Pix32 v5 五个正式默认包提供 10,434／10,479 条中文说明。MicoAir H743 板族十三个正式默认包提供 23,313／23,418 条中文说明。该批审阅时，FMUv6X 五版的 `PWM_AUX_FAIL9` 与 1.18.0 的 `PWM_AUX_TIM2` 曾因原文冲突回退到英文。后续板级审阅按各板包记录补充说明，原字段与选项保留。

Auterion 和 ARK 的五个 FMUv6S 正式默认包提供 8,912／8,938 条中文说明。Auterion 1.16.0 与 1.16.2 的发布映像报告零厂商、产品与线上板号，各自仍须匹配实际构建和组件 CRC。Auterion 1.17.0 与 1.18.0 报告线上板号 60，ARK 1.18.0 报告厂商号 12677 与线上板号 60。

Holybro Durandal 的五个正式默认包提供 10,069／10,109 条中文说明，线上板号为 75。Matek H743、H743 Mini、H743 Slim 的十五个正式默认包提供 24,159／24,216 条中文说明。各板的构建和组件 CRC 独立匹配，同线上板号的板型保留各自的来源。

Holybro Kakute H7 板族新增 33,945／33,976 条中文说明，覆盖 20 个正式默认包。各板按实际构建、线上身份和组件 CRC 匹配。1.15.0 发布页上的基础 H7 附件报告开发版本码，未纳入正式目录。

CUAV 7-Nano 四个正式默认板包提供 7,341／7,375 条中文说明。封包板号为 7000，线上板号为 76。同板号的其他 CUAV 默认包由各自的组件 CRC 区分。1.16.0 和 1.16.2 的完整说明集相同，分别匹配各自构建。

FMUv6XRT 五个正式默认板包提供 9,972／10,003 条中文说明。各版本按实际构建、板号及组件 CRC 独立匹配。FMUv6XRT 1.16.0 和 1.16.2 的完整参数集有差异，各自保留原字段与选项。

FMUv6U 五个正式默认板包提供 9,668／9,688 条中文说明。线上厂商号为 7052，产品号和板号均为 54。1.16.0 和 1.16.2 参数集一致，每版使用独立构建匹配。

PX4 FMUv5 默认包覆盖 1.15.0、1.16.0、1.16.2、1.17.0 和 1.18.0。本批新增的前四个版本共有 8,422 个原始参数，提供 8,395 条中文说明。1.16.0 和 1.16.2 共用完整参数集，按各自的正式版本和构建独立匹配。

ARK FMUv6X 的四个正式默认包和 PX4 1.17.0 的 CUAV、Auterion FMUv6X 默认包共新增 10,236 条中文说明，覆盖 10,254 个官方参数。ARK 1.16.0 与 1.16.2 共用一套完整参数，两个构建独立匹配。Auterion 1.17.0 报告线上厂商号 0，产品号和板号均为 53。

PX4 1.15.0 Cube Orange+ 与相同版本的 Cube Orange 共用 1,960 条中文说明。Cube Yellow 1.16.0 和 1.16.2 共用 2,095 条说明，分别匹配各自的实际构建。Cube Yellow 的封包板号为 120，线上板号为 4114。Cube Yellow 1.15.0、1.17.0、1.18.0 另有 6,106／6,124 条中文说明，按各自的版本、构建和组件 CRC 匹配。

PX4 参数审计源在打包时去除标签之间的排版空白，内容及顺序完全相同的整套说明共用一份。不同集合也可共享内容完全一致的单条记录。集合校验仍使用完整记录及原顺序。版本、构建、线上板号、组件 CRC 和来源按各板包分别读取。内嵌 PX4 目录按 LF 换行测得 22,527,866 个 UTF-16 代码单元，专用上限为 35 Mi，外部 XML 仍为 24 Mi。

schema 5 将集合中重复记录的引用写为 `<r>编号:原参数名</r>`，编号为无前导零的十进制整数。读取时必须同时匹配编号和原参数名。词典中的完整记录、有序集合的摘要和仅使用一次的内联记录保持不变。新工具仍可展开 schema 4，应用保留旧目录读取能力。旧工具如需逐条查看新版资源，请先用上述展开命令生成 schema 1 XML。

### ArduPilot 直升机共用说明

直升机的心跳机型仍由原连接识别。对已证实共用文档的正式构建，现有参数页按同一构建的 Copter PDEF 匹配实际收到的键。4.7.2 与 4.7.3 的官方分发直接关联共用 PDEF，另 38 个正式构建由固定官方生成器、直升机构建入口及现存 PDEF 互相印证。共用目录可能包含某些板型未编译的键。重复定义、未登记构建和历史重建保留各自的原准入与英文回退。[Copter 4.7.3 官方参数原件](https://firmware.ardupilot.org/Copter/stable-4.7.3/__METADATA__/apm.pdef.xml)

### 复用已审阅说明

同一参数组、参数键及完整记录指纹一致时，目录中的复用条目引用现有译文。机型间复用仅适用于两边的同名库参数组。生成器用各版本的固定原始 PDEF 核对每条来源和目标，排除重名定义、空说明和多个不同译文。生成结果按机型、正式版本与原键单独登记，完整记录变化时回到已有英文显示规则。

本批把 9,085 个分版参数说明登记为 2,918 条复用索引。Plane 4.7.3 新增 53 个，Copter 4.7.3 新增 161 个。可对本地核验过的完整 PDEF 重跑提案生成器，输入按 Family-version.xml 命名。

    python scripts/localization/reuse_parameter_descriptions.py /path/to/pinned-pdef /path/to/proposal

补齐固定来源中同机型的已审阅说明。复用要求目标原键唯一，参数组、原英文和完整记录指纹一致。 本批共 7,764 条（Copter 1,810 条、Plane 2,098 条、Rover 2,292 条、Sub 528 条、Tracker 1,036 条）。

补齐同一正式构建中共用库的已审阅说明。两端必须存在同名库组和同一完整记录。存在译法冲突的记录保留英文。 本批共 3,161 条（Copter 687 条、Plane 687 条、Rover 772 条、Sub 993 条、Tracker 22 条）。

补齐四屏 OSD 显示项的横向和纵向位置说明。四种说明用语同时覆盖普通和仅限 MSP OSD 的坐标，按各固件的完整记录分别登记，保留 0–29／0–59 和 0–15／0–21 等原范围。 本批共 6,088 条（Copter 2,160 条、Plane 2,160 条、Rover 1,696 条、Sub 72 条）。

补齐现代 Copter 与 Plane／QuadPlane 的链路和导航失效保护说明。Copter 的地面站超时取自 FS_GCS_TIMEOUT，油门输入通道由遥控映射决定。各机型均保留官方英文、范围和选项。 本批共 26 条（Copter 3 条、Plane 23 条）。

补齐正式固件电池监测的模拟电压和电流采样、换算及偏移说明。合成电流的油门估算语义单独注明。各版沿用自己的旧板卡引脚标签、范围、原值和单位。 本批共 1,426 条（Copter 386 条、Plane 410 条、Rover 379 条、Sub 98 条、Tracker 153 条）。

补齐测距仪量程、安装方向和读数后端说明，按原记录区分厘米与米，保留各版后端枚举和原字段。 本批共 2,917 条（Copter 835 条、Plane 975 条、Rover 822 条、Sub 285 条）。

补齐罗盘使用、安装和校准数据说明，分别登记罗盘实例并保留坐标轴、量程及原枚举。 本批共 2,313 条（Copter 740 条、Plane 901 条、Rover 300 条、Sub 233 条、Tracker 139 条）。

补齐 EKF2 和 EKF3 的测量与融合说明，保留正式版本的输入源、单位、掩码和选项。 本批共 5,867 条（Copter 1,556 条、Plane 1,632 条、Rover 1,339 条、Sub 738 条、Tracker 602 条）。

复用惯导温度校准、陷波和滤波的已审阅说明。各版使用相同的原参数完整指纹，并由共用库源码的成员绑定确认适用。 本批共 2,196 条（Copter 884 条、Plane 884 条、Sub 428 条）。

复用电池监测后端、量程和读数的已审阅说明。充放电动作和机型解锁条件按各版配置分别审阅。 本批共 1,036 条（Copter 428 条、Plane 322 条、Sub 286 条）。

复用温度传感器实例和后端的已审阅说明，保留各版编号、单位和原选项。 本批共 540 条（Rover 108 条、Sub 216 条、Tracker 216 条）。

补齐 OSD 第 5、6 屏参数页面的 18 个槽位说明。槽位位置、内部参数标识、配置类型、范围和步长保留各版原字段。 本批共 5,040 条（Copter 1,620 条、Plane 1,620 条、Rover 1,260 条、Sub 540 条）。

补齐分版舵机输出功能说明，原功能表及标签按各机构建保存。 本批共 815 条（Copter 208 条、Plane 208 条、Rover 192 条、Sub 143 条、Tracker 64 条）。

补齐各版电池低压和临界保护的阈值及触发说明，区分电压、剩余容量和机型动作。 本批共 3,128 条（Copter 895 条、Plane 849 条、Rover 472 条、Sub 497 条、Tracker 415 条）。

补齐标准串口的分版协议、波特率和已核实选项，保留设置值和原表。 本批共 1,116 条（Copter 277 条、Plane 327 条、Rover 248 条、Sub 111 条、Tracker 153 条）。

补齐 GPS 接收机类型、选源、测量延迟、卫星系统和移动基线的分版说明，保留各版实例、编号、单位和原选项。 本批共 1,457 条（Copter 418 条、Plane 458 条、Rover 282 条、Sub 183 条、Tracker 116 条）。

补齐 Rover 3.5.2 舵机功能说明，单独保留仅 Disabled 通道接受任务或 MAVLink 舵机指令的历史条件。 本批共 16 条（Rover 16 条）。

补齐姿态参考源、机体安装配平、罗盘和 GPS 修正的分版说明，按各版保留源选项、原范围和单位。 本批共 604 条（Copter 189 条、Plane 216 条、Rover 81 条、Sub 78 条、Tracker 40 条）。

内嵌官方目录采用逐参数紧凑 XML，只调整布局空白。参数字段文本、原标签、顺序和指纹沿用登记来源。

补齐气压计参考高度、气流补偿和总线说明，保留各轴方向、原单位和原字段。 本批共 924 条（Copter 239 条、Plane 239 条、Rover 187 条、Sub 112 条、Tracker 147 条）。

补齐遥控输入和舵机输出各自的 PWM 端点、中位及方向说明，按版本保留原值、原单位和死区适用位置。 本批共 1,772 条（Copter 515 条、Plane 574 条、Rover 96 条、Sub 567 条、Tracker 20 条）。

补齐模拟燃油液位的输入、滤波与电压校正多项式说明，使用各版原单位和原范围。 本批共 1,637 条（Copter 388 条、Plane 388 条、Rover 323 条、Sub 168 条、Tracker 370 条）。

补齐遥控输入通道的辅助功能说明，各机型和正式版本保留自己的原编号及选项。 本批共 456 条（Copter 136 条、Plane 112 条、Rover 112 条、Sub 64 条、Tracker 32 条）。

补齐可配置滤波器槽位的类型、陷波频率、衰减量和品质因数说明。 本批共 704 条（Copter 160 条、Plane 160 条、Rover 128 条、Sub 96 条、Tracker 160 条）。

补齐三个旧版官方构建中 OSD 显示项的启用和坐标说明，旧注册名与 PDEF 不一致的继续回退。 本批共 876 条（Copter 204 条、Plane 312 条、Rover 360 条）。

补齐电池监测后端选择、额定容量、选项和汇总范围，保留各版原枚举与位标记。 本批共 1,178 条（Copter 303 条、Plane 313 条、Rover 253 条、Sub 115 条、Tracker 194 条）。

补齐正式版继电器通道用途、引脚、输出反相和开机状态说明，保留旧版共用设置。 本批共 1,245 条（Copter 362 条、Plane 382 条、Rover 290 条、Sub 211 条）。

补齐按钮检测、引脚、上报及 Sub 摇杆按钮的常规和功能切换映射说明。 本批共 748 条（Copter 150 条、Plane 150 条、Rover 128 条、Sub 320 条）。

补齐通用网络、网络串口及 DDS 的地址、传输和重试说明，按各版保留原协议值与地址分段。 本批共 1,400 条（Copter 318 条、Plane 318 条、Rover 254 条、Sub 192 条、Tracker 318 条）。

补齐各正式版的温度传感器实例、模拟校准、热电阻和消息来源说明。 本批共 1,848 条（Copter 387 条、Plane 387 条、Rover 325 条、Sub 324 条、Tracker 425 条）。

补齐空速传感器安装、校准、读数和各机型使用范围说明。 本批共 1,559 条（Copter 330 条、Plane 476 条、Rover 311 条、Sub 222 条、Tracker 220 条）。

补齐转速传感器的后端、比例、数据质量及遥测关联说明。 本批共 917 条（Copter 245 条、Plane 259 条、Rover 170 条、Sub 135 条、Tracker 108 条）。

补齐邻近传感器校准、测距、忽略扇区和 CAN 接收筛选说明。 本批共 1,312 条（Copter 580 条、Rover 452 条、Sub 280 条）。

补齐静态 SITL 惯性、GPS、气压与磁力传感器说明，逐键记录模拟温漂系数的原文冲突。 本批共 5,384 条（Copter 1,179 条、Plane 1,215 条、Rover 922 条、Sub 879 条、Tracker 1,189 条）。

补齐固件静态脚本运行时、用户输入、装载检查和串口设备说明。 本批共 516 条（Copter 131 条、Plane 131 条、Rover 102 条、Sub 66 条、Tracker 86 条）。

补齐电池监测的遥测关联、分流采样、地址和模拟信号换算说明。 本批共 1,826 条（Copter 453 条、Plane 463 条、Rover 392 条、Sub 154 条、Tracker 364 条）。

补齐静态模拟 Vicon、精确着陆信标、空速及可核实的气压计记录。 本批共 859 条（Copter 219 条、Plane 190 条、Rover 148 条、Sub 126 条、Tracker 176 条）。

补齐云台角度、工作模式、相机触发、反馈和各版 RunCam 说明。 本批共 3,448 条（Copter 1,057 条、Plane 1,180 条、Rover 780 条、Sub 419 条、Tracker 12 条）。

补齐 CAN 物理接口、虚拟驱动、SLCAN 和各正式后端的分版说明。 本批共 1,708 条（Copter 573 条、Plane 594 条、Rover 283 条、Sub 137 条、Tracker 121 条）。

补齐正式版通知灯显示、蜂鸣器和显示器的分版说明。 本批共 369 条（Copter 83 条、Plane 84 条、Rover 96 条、Sub 48 条、Tracker 58 条）。

按机型核对电池解锁最低电压和剩余容量说明，保持原检查行为。 本批共 588 条（Copter 172 条、Plane 160 条、Rover 110 条、Sub 104 条、Tracker 42 条）。

补齐光流、视觉里程计和精确着陆感知的分版说明，保留传感器坐标方向、单位、原枚举和选项。 本批共 1,140 条（Copter 431 条、Plane 310 条、Rover 251 条、Sub 93 条、Tracker 55 条）。

补齐货物夹爪分版说明，分别核对类型、PWM 参数、重夹间隔和电永磁夹爪的固定点编号。 本批共 313 条（Copter 91 条、Plane 84 条、Rover 61 条、Sub 45 条、Tracker 32 条）。

补齐板卡电源、启动、加热和安全开关，以及板载实时时钟和直连无线接收器的分版说明。 本批共 2,033 条（Copter 512 条、Plane 538 条、Rover 455 条、Sub 235 条、Tracker 293 条）。

补齐惯导校准、陀螺仪 FFT、批量采样和陷波参数说明。不同传感器实例、滤波模式和单位按固定版本分别登记。 本批共 2,215 条（Copter 575 条、Plane 690 条、Rover 514 条、Sub 218 条、Tracker 218 条）。

补齐 OSD 屏幕启用、遥控切换、保存按钮位置和显示项目的说明，区分普通屏与参数设置屏。 本批共 748 条（Copter 187 条、Plane 197 条、Rover 172 条、Sub 192 条）。

补齐电子围栏和备降点的分版说明，按同版源码区分高度参考系、距离限制和返航点候选。 本批共 533 条（Copter 161 条、Plane 162 条、Rover 100 条、Sub 75 条、Tracker 35 条）。

补齐固定 SITL 环境、传感器扰动、模型、虚拟通道和接口说明，按各正式版保留原单位及仿真用途。 本批共 1,724 条（Copter 380 条、Plane 380 条、Rover 321 条、Sub 243 条、Tracker 400 条）。

补齐按机型核实的高级失效保护说明，区分链路、定位与高度检查，按同版保留原阈值和可用选项。 本批共 719 条（Copter 222 条、Plane 294 条、Rover 203 条）。

补齐遥控输入通道映射和 FrSky S.Port 专用传感器 ID 及遥测选项说明。 本批共 374 条（Copter 104 条、Plane 120 条、Rover 82 条、Sub 43 条、Tracker 25 条）。

补齐两个自定义旋转实例的欧拉角说明，分别保留轴、3-2-1 顺序和原单位。 本批共 189 条（Copter 49 条、Plane 49 条、Rover 35 条、Sub 21 条、Tracker 35 条）。

补齐任务续跑规则、地形网格、地形高度修正及缓存说明。 本批共 254 条（Copter 85 条、Plane 105 条、Rover 27 条、Sub 37 条）。

补齐旧 GND 组的地面气压、气压计参考高度和外部传感器说明。 本批共 141 条（Copter 31 条、Plane 45 条、Rover 36 条、Sub 14 条、Tracker 15 条）。

补齐主控制循环频率和调度器选项的分版说明，保留原频率、风险条件和位定义。 本批共 87 条（Copter 22 条、Plane 24 条、Rover 19 条、Sub 10 条、Tracker 12 条）。

补齐 SITL 的舵机夹爪与电永磁夹爪说明，分别登记两个模拟后端。 本批共 175 条（Copter 42 条、Plane 42 条、Rover 35 条、Sub 21 条、Tracker 35 条）。

补齐 RSSI 来源、模拟电压和 PWM 端点说明，区分原引脚、通道及反向信号范围。 本批共 244 条（Copter 91 条、Plane 105 条、Rover 27 条、Sub 21 条）。

补齐正式版电机升速、推力补偿、转向与输出说明，按机型保留原百分比、输出协议和旋转编号。 本批共 832 条（Copter 277 条、Plane 262 条、Rover 91 条、Sub 202 条）。

补齐 BLHeli 和 Volz 后端的分版协议说明，只有位标签完整的输出掩码进入目录。 本批共 239 条（Copter 70 条、Plane 70 条、Rover 47 条、Sub 46 条、Tracker 6 条）。

补齐已核实固定翼油门消费者的电池功率阈值说明，按监测器实例和正式版登记。 本批共 131 条（Plane 131 条）。

补齐按原控制器和实例核实的角速度及车轮 PID 说明，保留各轴、滤波器、限制和单位。 本批共 1,206 条（Copter 153 条、Plane 687 条、Rover 180 条、Sub 186 条）。

补齐发电机类型和选项说明，保留各版原设备编号和位定义。 本批共 61 条（Copter 16 条、Plane 16 条、Rover 12 条、Sub 7 条、Tracker 10 条）。

补齐外部 AHRS 设备类型、传感器映射、请求频率和日志频率说明。 本批共 140 条（Copter 35 条、Plane 35 条、Rover 28 条、Sub 17 条、Tracker 25 条）。

补齐旧 RC 编号通道的辅助输出功能说明，分别保存两种 Disabled（0）语义。 本批共 120 条（Copter 46 条、Plane 74 条）。

补齐各电池监测器实例的 I²C 总线编号说明。 本批共 72 条（Copter 27 条、Plane 27 条、Rover 18 条）。

补齐旧版和现版 MAVLink 系统标识、遥测延迟和 PID 上报说明。 本批共 111 条（Copter 33 条、Plane 39 条、Rover 21 条、Sub 14 条、Tracker 4 条）。

补齐 ADS-B 接收和列表、近距警告与紧急避让说明，分别保留各版高度参考、阈值及原选项。 本批共 626 条（Copter 311 条、Plane 315 条）。

补齐 Plane 固件内置的 VTOL QuickTune 说明，保留原增益限制、轴和开关选项。 本批共 56 条（Plane 56 条）。

补齐 SITL 喷洒设备的模拟开关、泵和旋转盘引脚说明。 本批共 75 条（Copter 18 条、Plane 18 条、Rover 15 条、Sub 9 条、Tracker 15 条）。

补齐 KDE CAN 电调换算转速所用的电机磁极数说明。 本批共 22 条（Copter 5 条、Plane 5 条、Rover 4 条、Sub 3 条、Tracker 5 条）。

补齐旧 Plane 围栏高度、返回条件与原编号动作。 本批共 80 条（Plane 80 条）。

补齐速度、转向、定位和天线跟踪控制器的变化速率限制和微分前馈说明。 本批共 113 条（Copter 14 条、Plane 28 条、Rover 44 条、Sub 7 条、Tracker 20 条）。

补齐飞行与驾驶模式开关档位、启动模式和原 PWM 阈值说明。 本批共 275 条（Copter 57 条、Plane 95 条、Rover 96 条、Sub 21 条、Tracker 6 条）。

补齐跟随目标、偏移量、估算及丢失超时说明，位置误差增益按实际机型使用点登记。 本批共 329 条（Copter 125 条、Plane 98 条、Rover 106 条）。

补齐固件静态 StratoBlimp 仿真的质量、轴向力、转动惯量和模型目标说明。 本批共 306 条（Copter 68 条、Plane 68 条、Rover 51 条、Sub 51 条、Tracker 68 条）。

补齐早期旋翼和 QuadPlane 角速度控制器的原增益名称及历史直升机前馈。 本批共 39 条（Copter 27 条、Plane 12 条）。

补齐直驱定距尾桨的推力曲线、输出范围和电池补偿说明。 本批共 30 条（Copter 30 条）。

补齐旧板卡 CAN 配置及板载 UAVCAN 节点编号说明。 本批共 10 条（Copter 5 条、Sub 5 条）。

补齐位置、速度和加速度控制器中的位置轴、增益与滤波说明。 本批共 673 条（Copter 283 条、Plane 267 条、Sub 123 条）。

补齐 Rover 转向、车速、自平衡俯仰和帆船横倾控制器说明。 本批共 472 条（Rover 472 条）。

补齐 Plane 总能量控制、空速与高度调节及着陆阶段的参数说明。 本批共 475 条（Plane 475 条）。

补齐 Tracker 偏航、俯仰、扫描及初始位置设置说明。 本批共 322 条（Tracker 322 条）。

补齐两组车轮编码器的安装坐标、计数、半径及输入端说明。 本批共 224 条（Copter 32 条、Rover 192 条）。

补齐 Plane 滑翔、热气流盘旋、估计和巡航空速说明。 本批共 207 条（Plane 207 条）。

补齐 QuadPlane 飞行辅助、固定翼与多旋翼过渡及起降限制说明。 本批共 239 条（Plane 239 条）。

补齐 Plane 固定翼自动起飞、前向加速检测、地速检查与油门时序说明。 本批共 279 条（Plane 279 条）。

补齐各机型独立的遥控、地面站、传感器和机体状态失效保护说明。 本批共 357 条（Copter 73 条、Plane 102 条、Rover 98 条、Sub 84 条）。

补齐直升机主旋翼调速器、油门曲线及自转降落恢复说明。 本批共 236 条（Copter 236 条）。

补齐直升机斜盘、总距、尾桨控制及舵机设置的分版说明。 本批共 493 条（Copter 493 条）。

补齐图传发射器频段、频道、只读频率、选项和功率说明。 本批共 219 条（Copter 58 条、Plane 58 条、Rover 46 条、Sub 25 条、Tracker 32 条）。

补齐 Copter 和 Plane 降落伞释放机构、阈值和延时说明。 本批共 208 条（Copter 101 条、Plane 107 条）。

补齐 Copter 和 Plane 起落架展开、收起和轮载反馈说明。 本批共 184 条（Copter 96 条、Plane 88 条）。

补齐 Plane 内燃机点火、转速检测、起动机时序和怠速控制说明。 本批共 186 条（Plane 186 条）。

补齐 Copter 飞手摇杆、Acro 角速度、油门输入和 PosHold 刹车说明。 本批共 274 条（Copter 274 条）。

补齐 Plane 襟翼、方向舵、V 尾和飞手摇杆混控说明。 本批共 273 条（Plane 273 条）。

补齐 Copter 返航、着陆和航点导航的高度、速度与地形跟随说明。 本批共 158 条（Copter 158 条）。

补齐 Plane 自动着陆进近、拉平、复飞和深失速着陆参数说明。 本批共 461 条（Plane 461 条）。

补齐 Copter、QuadPlane 和 Sub 姿态轴限值、角度增益及油门混合说明。 本批共 577 条（Copter 258 条、Plane 209 条、Sub 110 条）。

补齐 Copter、Rover 和 Sub 避障输入、路径规划和障碍数据库说明。 本批共 404 条（Copter 226 条、Rover 147 条、Sub 31 条）。

补齐 OpenDroneID 的气压精度、接口和分版选项说明。 本批共 150 条（Copter 40 条、Plane 40 条、Rover 30 条、Sub 15 条、Tracker 25 条）。

补齐 QuadPlane 机架、电调说明、尾座式与倾转式设置。 本批共 394 条（Plane 394 条）。

补齐 Copter 简化操作模式的按键、初始模式和遥控设置说明。 本批共 209 条（Copter 209 条）。

补齐旧版 EKF1 传感器权重、GPS 与光流选项，并保留冲突原词。 本批共 267 条（Copter 56 条、Plane 211 条）。

补齐固定机型剩余解锁检查、传感器与任务要求的说明。 本批共 150 条（Copter 27 条、Plane 67 条、Rover 36 条、Sub 20 条）。

补齐 Plane 地面转向、滚转、俯仰与偏航舵面控制器的分版说明。 本批共 446 条（Plane 446 条）。

补齐 Rover 驾驶输入、定点驻留、航点与自动任务设置的分版说明。 本批共 247 条（Rover 247 条）。

补齐 Rover 帆船配置、风向仪校准与视风和真风输入的分版说明。 本批共 205 条（Rover 205 条）。

补齐 Plane 高度航迹、空速界限和地形跟随的分版说明。 本批共 273 条（Plane 273 条）。

补齐 Copter 和 Plane 遥控旋钮调参的通道、范围及选项说明。 本批共 141 条（Copter 57 条、Plane 84 条）。

补齐 EFI 通信方式、燃油流量与油门线性化的分版说明。 本批共 164 条（Copter 41 条、Plane 44 条、Rover 31 条、Sub 18 条、Tracker 30 条）。

补齐静态 SITL 载具、载荷与外设仿真模型的分版说明。 本批共 646 条（Copter 140 条、Plane 140 条、Rover 97 条、Sub 129 条、Tracker 140 条）。

补齐 Plane 特技和增稳模式、飞手输入及油门限值的分版说明。 本批共 338 条（Plane 338 条）。

补齐 QuadPlane 飞手输入、前向推力、引导与返航模式的分版说明。 本批共 246 条（Plane 246 条）。

补齐 Copter 盘旋、ZigZag 往返航线、AUTO 与 Guided 的分版说明。 本批共 151 条（Copter 151 条）。

补齐 Plane 航点判定、自动返航着陆和 Guided 航向控制的分版说明。 本批共 133 条（Plane 133 条）。

补齐 Copter 与 Rover 信标定位设备、位置基准和方向的分版说明。 本批共 120 条（Copter 60 条、Rover 60 条）。

补齐 AIS 船舶接收、列表超时和记录选项的分版说明。 本批共 96 条（Copter 25 条、Plane 25 条、Rover 22 条、Sub 9 条、Tracker 15 条）。

补齐车载日志后端、缓冲、频率、回放与类别记录的分版说明。 本批共 137 条（Copter 37 条、Plane 43 条、Rover 40 条、Sub 15 条、Tracker 2 条）。

补齐 Copter 光流保持、地效补偿、测距和地表跟踪说明。 本批共 133 条（Copter 133 条）。

补齐七个正式版本中三组 IMU 温度校准开关、上下限及分轴阶数系数说明。 本批共 441 条（Copter 189 条、Plane 189 条、Sub 63 条）。

补齐 Sub 的摇杆、姿态、推进器和深度设置说明。 本批共 153 条（Sub 153 条）。

补齐 Copter 抛飞、起飞检查和载荷放置的分版说明。 本批共 78 条（Copter 78 条）。

复用五机型 4.7.2 暂留的串口、气压计、OSD、日志、舵机功能和遥控输入说明，逐键核对同机型记录指纹与官方注册。 本批共 86 条（Copter 18 条、Plane 18 条、Rover 18 条、Sub 16 条、Tracker 16 条）。

补齐七个固定版本已核对注册的惯导安装位置、轴向校准和滤波说明，保留各版单位、位标签、范围和校准字段。 本批共 246 条（Copter 122 条、Plane 122 条、Sub 2 条）。

补齐 Loweheiser 发电机的怠速、温度条件、告警和累计运行及维护时间说明。 本批共 98 条（Copter 21 条、Plane 21 条、Rover 14 条、Sub 21 条、Tracker 21 条）。

补齐已核实的 MSP 遥测和 OSD 选项、NMEA 消息组和输出间隔说明。 本批共 118 条（Copter 30 条、Plane 30 条、Rover 24 条、Sub 14 条、Tracker 20 条）。

补齐主电池及 2–9 号监测器的后端说明，保留各实例的电调和汇总位、通道及实际电流和电压单位。 本批共 256 条（Copter 96 条、Plane 72 条、Sub 88 条）。

补齐固定惯导批量日志采样的选项说明，保留传感器速率与滤波前后采样的原位标签。 本批共 11 条（Copter 4 条、Plane 4 条、Sub 3 条）。

补齐 SmartRTL 路径点距离、最大保存数量和原位选项说明。 本批共 62 条（Copter 31 条、Rover 31 条）。

补齐 Sub 三路漏水传感器的输入引脚和干燥状态基准说明。 本批共 36 条（Sub 36 条）。

补齐全局舵机输出、DShot 和 FETtec 电调，以及 MAVLink 电调遥测编号说明。 本批共 176 条（Copter 47 条、Plane 58 条、Rover 32 条、Sub 29 条、Tracker 10 条）。

补齐直升机总距输入和自转说明，按各版实际速度单位、阶段滤波和控制器字段登记。 本批共 166 条（Copter 166 条）。

补齐 Copter 和 QuadPlane 自动调参的轴、限制、序列和增益说明，保留各版原选项。 本批共 103 条（Copter 73 条、Plane 30 条）。

补齐 Copter 和 Plane 的系统辨识激励轴、扫频和幅值时间说明，保留原选项顺序。 本批共 102 条（Copter 70 条、Plane 32 条）。

补齐 Copter 和 QuadPlane 风标转向、高度基准、速度门限和阶段选项说明。 本批共 126 条（Copter 54 条、Plane 72 条）。

补齐共用遥控输入选项和协议检测说明，保留各版原协议位和超时范围冲突的英文。 本批共 49 条（Copter 12 条、Plane 16 条、Rover 11 条、Sub 7 条、Tracker 3 条）。

补齐 Rover、Sub 和 QuadPlane 的航点速度、转弯加速度、原地转向及地形跟随说明。 本批共 78 条（Plane 33 条、Rover 24 条、Sub 21 条）。

补齐 Rover 靠泊速度、接近航线、航向修正强度和停车距离说明。 本批共 20 条（Rover 20 条）。

补齐 L1 航迹跟踪周期、阻尼、横向偏差，以及已验证的位置控制增益和滤波说明。 本批共 63 条（Plane 26 条、Rover 37 条）。

集中补齐 Copter 与 Plane 原生机架、输入、控制、失效保护与兼容配置说明，按该版本实际注册和完整字段匹配。 本批共 614 条（Copter 281 条、Plane 333 条）。

集中补齐已登记的载荷外设、船用驱动、旧舵机接口、执行器与温度校准说明。 本批共 298 条（Copter 182 条、Rover 98 条、Sub 18 条）。

统一复查剩余静态参数的固定来源、原选项和英文回退。 本批共 405 条（Copter 115 条、Plane 84 条、Rover 130 条、Sub 66 条、Tracker 10 条）。

### 历史固件重建资料

固定官方 PDEF 缺失时，从已核对的上游正式标签或官方板卡的发布记录取得源码提交，用对应提交内的参数生成器重建完整英文元数据。登记分别保存源码归档摘要、PDEF 摘要、生成器与上游凭据。地面站以机型和完整正式版本号选择重建资料。启动横幅与 MAVLink 正式版本同时可用时，版本号必须一致。构建哈希用于追溯重建源码。同版本定制构建可能存在参数定义差异。

| 固件 | 正式版本 | 重建不同参数键 | 已有中文说明 | 未覆盖 |
| --- | --- | ---: | ---: | ---: |
| Copter | 2.7.3 | 117 | 114 | 3 |
| Copter | 2.8.1 | 124 | 120 | 4 |
| Copter | 2.9.1 | 173 | 167 | 6 |
| Copter | 3.1.5 | 412 | 364 | 48 |
| Copter | 3.2.1 | 511 | 484 | 27 |
| Copter | 3.4.6 | 749 | 717 | 32 |
| Copter | 3.5.7 | 999 | 945 | 54 |
| Copter | 3.6.12 | 1,457 | 1,366 | 91 |
| Copter | 4.0.8 | 2,163 | 2,028 | 135 |
| Plane | 3.0.3 | 410 | 390 | 20 |
| Plane | 3.1.0 | 460 | 436 | 24 |
| Plane | 3.2.2 | 528 | 500 | 28 |
| Plane | 3.3.0 | 565 | 535 | 30 |
| Plane | 3.5.3 | 750 | 721 | 29 |
| Plane | 3.6.0 | 799 | 771 | 28 |
| Plane | 3.7.1 | 848 | 820 | 28 |
| Plane | 3.8.5 | 1,137 | 1,074 | 63 |
| Plane | 3.9.11 | 1,600 | 1,533 | 67 |
| Plane | 4.0.9 | 2,201 | 2,119 | 82 |
| Plane | 4.2.3 | 3,055 | 3,018 | 37 |
| Rover | 3.2.3 | 811 | 776 | 35 |
| Rover | 3.3.0 | 900 | 848 | 52 |
| Rover | 3.4.2 | 937 | 903 | 34 |
| Rover | 3.5.2 | 1,631 | 1,552 | 79 |
| Rover | 4.0.0 | 1,955 | 1,855 | 100 |
| Sub | 3.5.4 | 863 | 834 | 29 |
| Tracker | 0.7.2 | 178 | 172 | 6 |
| Tracker | 1.0.0 | 230 | 222 | 8 |
| Tracker | 1.1.0 | 551 | 508 | 43 |

Copter 2.7.3、2.8.1 和 2.9.1 的历史生成器只输出 Wiki。重建读取该生成器产生的 ArduCopter 参数和引用库对象，保留原键、说明和字段。表中分母是这些提交中生成器可识别的已注释键数。

Copter 2.4.1 与 2.5.5 的固定源码未附生成器，3.3.2 暂时只能恢复部分记录。Plane 3.4.0 的官方板卡记录与数字标签指向不同提交。Rover 2.4.2 和 2.5.1 目前只核实到 Beta 构建。Sub 4.5.7 的官方板卡源码提交暂未恢复。这七个候选仍沿用英文。

七份固定文件另收录 16 个 SITL 环境键和 Sub 4.7.1 的一条只读里程说明，共增加 93 条分版说明。[范围和来源](parameter-sitl-environment.zh-CN.md)。

调度器的 `SCHED_DEBUG` 只增加调试消息说明，区分 CPU 负载造成任务延迟和任务自身耗时超限。原选项 0、2、3 保持不变；不包含调度频率或其他调度选项。

OSD 消息仅增加显示时长说明。原范围 1 至 20 不变，单位秒来自官方说明；不更改计时、消息内容、告警规则或默认值。

本地日志文件计数与预留空间只增加说明，保留各版本原范围、单位和重启条件，不改变存储或日志轮换行为。

八个日志后端参数在上述七版各有一条中文说明，涵盖后端选择、上锁换文件、缓冲区、写入超时和流式日志限速。七版分别补齐了文件和块存储缓冲区说明，Sub 4.7.1 还补齐了未解锁记录与 EKF 重放日志说明。官方 `LOG` 参数组现已译 91/91 条。机型组的 `LOG_BITMASK` 在七版也已登记，按 `LOG_` 前缀计为 98/98。[八个后端参数](parameter-logger-backends.zh-CN.md) · [后三个原键的分版来源、单位与选项](parameter-logger-remaining.zh-CN.md) · [机型日志位掩码与只读代表行](parameter-vehicle-log-bitmask.zh-CN.md)

板载 I²C 显示屏类型只增加帮助，不更改默认禁用的原文条件、选项编号或其他通知功能。

下表保留首批示例；新增说明涵盖姿态角控制、Loiter、爬升下降、航点、固定翼空速和 TECS 等，完整精确范围以目录资源为准。

| 固件 | 正式版本 | 首批示例参数键 |
| --- | --- | --- |
| Copter | 4.5.7、4.6.3 | `RTL_ALT`、`RTL_LOIT_TIME`、`RTL_ALT_FINAL`、`WPNAV_SPEED`、`PILOT_SPEED_UP`、`WP_YAW_BEHAVIOR` |
| Copter | 4.7.1 | `RTL_ALT_M`、`RTL_LOIT_TIME`、`RTL_ALT_FINAL_M`、`WP_SPD`、`PILOT_SPD_UP`、`WP_YAW_BEHAVIOR` |
| Plane / QuadPlane | 4.5.7、4.6.3 | `RTL_ALTITUDE`、`WP_RADIUS`、`AIRSPEED_CRUISE`、`Q_RTL_MODE`、`Q_RTL_ALT`、`Q_WP_SPEED` |
| Plane / QuadPlane | 4.7.1 | `RTL_ALTITUDE`、`WP_RADIUS`、`AIRSPEED_CRUISE`、`Q_RTL_MODE`、`Q_RTL_ALT`、`Q_WP_SPD` |
| Sub | 4.7.1 | `STAT_BOOTCNT`、`STAT_FLTTIME`、`STAT_RUNTIME`、`STAT_FLTCNT` |

Sub 小批次仅翻译官方标为只读的统计说明。飞行时间/次数按固件记录的统计名称翻译，不推断潜水时间、驾驶条件或实际计数行为；后续补齐 `STAT_RESET` 的时间戳勘误，按原元数据标为只读。来源为[版本固定的官方元数据](https://autotest.ardupilot.org/Parameters/versioned/Sub/stable-4.7.1/apm.pdef.xml)，文件内标记的 `Sub-4.7.1` SHA 与官方 Git 标签一致；完整源文件 SHA-256 见 `sources.json`。

`WP_YAW_BEHAVIOR` 和 `Q_RTL_MODE` 的枚举显示原英文及中文，原编号不变。4.7 的改名与单位变化分别保存官方原记录，不做参数别名替换或数值换算。解锁检查、失效保护、电机/舵机方向等高风险参数不在首批中文范围内。

Plane 4.6.3 的 `BARO1_DEVID` 依据同版本[官方参数资料](https://autotest.ardupilot.org/Parameters/versioned/Plane/stable-4.6.3/apm.pdef.xml)中的只读设备编号说明；不引申成气压计设定项。

### Copter 只读说明扩充

在原三版各 37 条基础上，新增 114 条精确分版说明。范围为传感器设备编号、校准后的地面气压及温度学习结果、固件统计、任务项计数、图传频率显示和 GPS 节点编号状态。逐版核对固定原始 PDEF 的英文、全部字段指纹及只读标记；保留单位、范围、增量和易变标记，不加入参数设置、重置或状态告警。旧版缺失的扩展编号及统计不套译；GPS 名称按所属版本独立登记，不使用别名。

| 正式版 | 精确中文／官方不同键（原来各 37） | 未覆盖 | 重名键／指纹冲突 |
| --- | ---: | ---: | ---: |
| 4.5.7 | 73 / 4,426 | 4,353 | 77 / 44 |
| 4.6.3 | 73 / 4,776 | 4,703 | 77 / 44 |
| 4.7.1 | 79 / 5,688 | 5,609 | 235 / 156 |

分母不是任意设备的实际参数数。固定原文件 SHA 和版本标记见 sources.json；4.5.7 文件内为标签与生成时间，构建提交另由官方标签核验。离线覆盖可用以下命令按版本复跑；分组或完整字段有冲突的官方定义不得算入有效覆盖。

    python scripts/localization/audit_parameter_coverage.py Copter 4.7.1 /path/to/apm.pdef.xml

### Plane／QuadPlane 只读说明扩充

在原 51／52／53 条基础上，只增加 104 条 PDEF 英文、只读标记及完整指纹相符的分版说明。覆盖设备编号、校准后气压、统计、任务项计数、图传频率显示与 GPS 节点状态。不加入 TCAL 或重置，不翻译旧版缺失的扩展空速编号，也不将改名后的 GPS 字段当同义别名。原有 4.6.3 BARO1_DEVID 译文和签名不变。

| 正式版 | 精确中文／官方不同键 | 未覆盖 | 重名键／指纹冲突 |
| --- | ---: | ---: | ---: |
| 4.5.7 | 84 / 4,485 | 4,401 | 32 / 16 |
| 4.6.3 | 84 / 4,851 | 4,767 | 32 / 16 |
| 4.7.1 | 92 / 5,722 | 5,630 | 190 / 128 |

分母是固定官方文件的唯一键，不代表任意设备具备全部参数。可用离线审计脚本按版核对完整 PDEF，分组或字段有冲突的同名记录仍排除：

    python scripts/localization/audit_parameter_coverage.py Plane 4.7.1 /path/to/apm.pdef.xml

### Sub 4.7.1 的新增只读说明

原四条统计保留。另加 30 项设备编号与校准后地面气压、两项 GPS 节点状态、任务项计数和图传频率显示，共 34 条。均与固定 4.7.1 PDEF 的原文和全部字段指纹一致；不改任何设置、范围、单位或读写。不把元数据列出的设备当成每台潜航器的实际配置。5,369 个官方不同键中精确说明由 4 增至 38，仍缺 5,331；190 个重名含 128 个字段指纹冲突，均不计覆盖。4.6.3 官方首选、备用固定文件未取得，不借用 4.7.1 的说明。

### OSD 画面偏移

七份固定 PDEF 的水平、垂直画面偏移说明均已登记，共 14/14 条。原范围分别为 `0 63`、`0 31`，原字段均保留重启标记，单位格为空。[画面偏移的分版来源与只读代表行](parameter-osd-overlay-offsets.zh-CN.md)

### OSD 显示格式、闪烁与分屏风向

27 个原键在七版共增加 189 条说明，涵盖显示选项、单位制、项目闪烁、事件选屏、平均单体电压显示和四个画面的风速风向位置。该批完成时，全局 `OSD` 组已译 143/178 条，四个分屏组合计已译 112/5,628 条。[原键清单、分版指纹和只读代表用例](parameter-osd-display-batch.zh-CN.md)

### OSD 分屏信息显示

四个分屏各增加飞行模式文字、飞控当前文字提示和本地时钟的显示开关与位置说明。36 个原键在七份官方文件中各有唯一定义，共增加 252 条分版说明。该批完成时，四个分屏组合计已译 364/5,628 条，余 5,264 条。[完整原键、逐版来源与定向读表用例](parameter-osd-screen-info.zh-CN.md)

### OSD 分屏飞行时间与气压计温度

四屏各增加累计飞行时间、主气压计温度和第二个气压计温度的显示开关与位置说明。每份官方文件新增 36 条，七版共 252 条。飞行时间取本次开机的累计值，主温度取当前主气压计，第二温度取索引 1。四个分屏组合计已译 616/5,628 条，余 5,012 条。[36 个原键、逐版来源和回退用例](parameter-osd-time-temperature.zh-CN.md)

### 按稳定版本登记的 MAVLink 遥测说明

按机型选择每个主、次版本系列的末个正式版。官方固定 PDEF 可与上游标签提交核对时，登记对应的完整文件摘要。同一机型、参数键、英文和完整字段指纹一致的记录可复用已审阅译文。MAVLink 消息组按各版原文登记，保留消息名、可用条件、值和位编号。Copter 和 Plane 4.7.3 各覆盖 32 个通道的 352 条遥测说明，历史版本以各自实际提供的通道和参数为准。

Tracker 4.7.1 的 32 个通道各增加 10 条消息速率说明。每条都与同机型 4.7.2 和 4.7.3 的已审阅说明保持相同原键、英文、参数组和完整字段指纹。保留正式 PDEF 的 `0 50` 范围和重启标记，288 条沿用 `Hz`，32 条 `_EXTRA2` 保持原单位为空。同一版本的 32 个 `MAVn_OPTIONS` 复用 Tracker 4.7.2 和 4.7.3 的已审阅通道说明，保留原位编号、标签与重启标记。

另在持有完整构建标记的 Rover、Tracker 七个正式版本登记 30 条链路标识和全局选项说明。4.6.3 沿用各机型的旧系统 ID 键，4.7.x 使用该版的 `MAV_*` 原键。各版 `GCS_PID_MASK` 保留机型对应的原位编号和标签。全局 `MAV_OPTIONS` 说明按实现解释第 0 位，官方 PDEF 的英文位标签仍原样显示，其中两处键名顺序与实际定义不同。另有 14 条旧官方资料只有标签与日期，14 条来自历史重建资料，均沿用英文。[4.7.1 全局定义](https://github.com/ArduPilot/ardupilot/blob/dbe792162d06cab66c3475fd5556bf7a120f119e/libraries/GCS_MAVLink/GCS.cpp#L37-L66)

官方固定元数据缺失、构建无法核对或同名定义有歧义时沿用英文。按 [ArduPilot 固件发布目录](https://firmware.ardupilot.org/) 与 [ArduPilot 源码标签](https://github.com/ArduPilot/ardupilot/tags) 核对各版。

### Rover 与 Tracker 的电源、电池监测

在 Rover 4.7.2–4.7.3、Tracker 4.7.1–4.7.3 的五份正式 PDEF 分别登记 263 条 BATTx 说明，共新增 1,037 条、校正 34 条、撤出 2 条。覆盖监测器类型和选项、汇总与电调遥测、容量与阈值、模拟燃油液位和官方脚本监测。多个后端共享同一原键的 450 条记录、保护动作和功率输出限制的 108 条记录沿用英文。VSPeak 五份 PDEF 内的 BATT_IDX 注释与脚本实际键 VSPF_BAT_IDX 不一致，五版均沿用英文。

说明保留 mAh、V、s、Hz、原范围及各位编号，注明模拟或 PWM 燃油液位后端对容量值的 mL 用法。汇总掩码为 0 时使用本实例之后编号的健康监测器；电压默认取平均值，最小电压选项另有定义。低电压与严重低电压采用严格低于阈值并超过持续时间的条件，剩余容量保持独立判定。原值、位标签、保护动作及读写路径沿用原实现。[电池监测定义](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_BattMonitor/AP_BattMonitor_Params.cpp) · [阈值实现](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_BattMonitor/AP_BattMonitor_Backend.cpp) · [汇总实现](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_BattMonitor/AP_BattMonitor_Sum.cpp)

### Rover 与 Tracker 的舵机输出说明

覆盖 Rover 4.7.2–4.7.3 和 Tracker 4.7.1–4.7.3。五个正式版本各有 32 路 FUNCTION、MIN、MAX、TRIM 和 REVERSED 说明，共新增 638 条，包含 432 条来源与指纹一致的审阅说明复用。各版保留原功能表、全部英文标签及顺序。Rover 的每路 FUNCTION 有 93 项，Tracker 有 137 项。输出端点沿用原 PWM 单位和 800–2200 范围，方向沿用 0／1。

补齐相关输出协议选项说明和 Tracker 的俯仰、偏航舵机类型说明。BLHeli 测试触发项沿用英文，VOLZ 掩码在五份 PDEF 中均缺第 27 位的标签，按现有规则显示原文。双语范围为全部参数表的正文和搜索，原选项、数值绑定和舵机输出设置页沿用原实现。[通道定义](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/SRV_Channel/SRV_Channel.cpp) · [Tracker 类型定义](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/AntennaTracker/Parameters.cpp#L78-L92) · [VOLZ 定义](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_Volz_Protocol/AP_Volz_Protocol.cpp#L34-L40)

### Rover 与 Tracker 4.7.x 惯性传感器说明

范围为 Rover 4.7.2–4.7.3 与 Tracker 4.7.1–4.7.3。五份固定官方 PDEF 各有 242 个惯性传感器键，同名键的完整记录指纹一致。每版覆盖 232 个键，合计新增 1,098 条分版说明，其中 18 条复用同机型已审阅的滤波和日志说明。新译文涵盖加速度计和陀螺仪校准字段、IMU 配置、温度校准、谐波陷波和批量采样。已有设备编号说明保留。

首批有十个键单列复核。后续为 81 个 ArduPilot 正式版本补齐 648 条第四、第五个 IMU 的 `USE` 和三轴 `POS` 勘误。原英文将实例误写为第一个 IMU。中文按固定源码解释对应实例的估计器使用许可、机体系前／右／下方向和安装注意事项。快速采样和批量采样掩码只列前三个 IMU 的位标签。全部参数表保留原轴向、量程、单位、位编号、英文选项及顺序。[惯性传感器定义](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_InertialSensor/AP_InertialSensor.cpp) · [辅助 IMU 定义](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_InertialSensor/AP_InertialSensor_Params.cpp) · [温度校准定义](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_InertialSensor/AP_InertialSensor_tempcal.cpp) · [谐波陷波定义](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/Filter/HarmonicNotchFilter.cpp)

### Rover 与 Tracker 4.7.x 姿态参考与估计器输入源说明

Rover 4.7.2–4.7.3 与 Tracker 4.7.1–4.7.3 的固定官方 PDEF 各有 22 个 `AHRS_` 和 16 个 `EK3_SRC*` 原键，五版同名记录的原英文和完整指纹一致。每版登记 33 条，合计新增 165 条分版说明。范围包括 AHRS 估计器类型、DCM 的 GPS 用途、横滚和俯仰配平、原点记录、官方原点脚本，以及 EKF3 三组位置、速度、偏航来源和全局来源选项。原枚举及位标签照常显示，来源组位掩码的第 2 位由官方源码保留。AHRS 回退说明按机型区分。Rover 走地面载体的前向及非前向分支，Tracker 说明保留官方选项并标明源码的作用范围。

首批有五个键单列复核。三个 `AHRS_CUSTOM_*` 是旧安装角迁移字段。偏航配平的原说明与旋转实现不一致。后续为 81 个正式版本补齐板卡方向及三个外置罗盘方向的 324 条说明，分别核对板卡和外置罗盘路径、旧式自定义方向 100 的迁移、实际角度参数名与 38、41 号枚举差异。说明和搜索沿用官方参数名、范围、单位、选项值和顺序。[AHRS 定义](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_AHRS/AP_AHRS.cpp) · [EKF3 来源定义](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_NavEKF/AP_NavEKF_Source.cpp) · [旋转枚举](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_Math/rotations.h)

### Rover 与 Tracker 4.7.x 罗盘说明

Rover 4.7.2–4.7.3 与 Tracker 4.7.1–4.7.3 的固定官方 PDEF 各有 87 个 `COMPASS_` 键，包含 14 个逐电机补偿键。五版同名记录的英文和完整指纹一致。每版覆盖 78 个键，本批新增 374 条分版说明，其中 24 条依据同机型已审阅的只读设备编号。覆盖罗盘实例、外置标识、优先级、航向使用、偏移、软铁矩阵、磁偏角及补偿等。全部参数表保留原编号、单位、范围、选项标签和顺序。

每版有九个键保留英文。三个旧自定义角用于迁移，三个安装方向的枚举有记录疑点。驱动掩码缺少源码中的 SITL 第 13 位标签。偏移学习的原说明仍提到已撤下的选项，校准拟合阈值的原说明遗漏主罗盘为内置时使用双倍阈值的条件。不同构建的驱动编译条件沿用官方定义。[罗盘定义](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_Compass/AP_Compass.cpp) · [驱动与学习枚举](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_Compass/AP_Compass.h) · [拟合阈值](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_Compass/AP_Compass_Calibration.cpp)

### Rover 与 Tracker 4.7.x GPS 接收与定位说明

Rover 4.7.2–4.7.3 与 Tracker 4.7.1–4.7.3 的固定官方 PDEF 各有 66 个 GPS 组记录，每版覆盖 33 个键。本批新增 161 条分版说明，其中 6 条复用同机型已审阅的只读 DroneCAN 节点编号。覆盖现行接收机类型、主接收机与自动切换、融合精度、第一根天线的位置、移动基线、卫星系统、测量延迟和更新间隔。原编号、顺序、单位和量程照常显示。接收机类型表的 24 个正式选项逐条核对，源码中仅供条件编译的模拟接收机编号不补入 PDEF。

首批将每版 26 个旧别名和 7 个有疑点的现行键单列复核。后续按固定实现为 36 个 ArduPilot 正式版本补齐 `GPS2_POS_X/Y/Z`，共 108 条勘误。原英文误写为第一套天线，中文按第二套天线说明相对机体原点的位置、前／右／下正向及天线相位中心。导航滤波表缺少源码的 `−1`，自动配置模式 3 与驱动选项第 8 位的说明存在作用范围差异，SBP 日志掩码未在对应驱动中找到实际读用。现行实例键和旧名各自匹配固件原记录。[GPS 主组和切换](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_GPS/AP_GPS.cpp) · [实例参数](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_GPS/AP_GPS_Params.cpp) · [移动基线](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_GPS/GPS_Backend.cpp#L305-L310)

### Rover 与 Tracker 4.7.x CAN 总线与后端说明

Rover 4.7.2–4.7.3 与 Tracker 4.7.1–4.7.3 的五份固定官方 PDEF 各有 110 个 `CAN_` 键。同名键的参数组、原英文和完整记录指纹一致。每版登记 105 条，共新增 525 条分版说明。覆盖物理接口、虚拟驱动、主／辅协议、DroneCAN 本地和远端节点设置、Piccolo CAN 的可确认选项及两个 SLCAN 时间设置。参数表沿用原键、单位、枚举和位标签顺序，各构建按自身编译配置提供实际参数。[CAN 接口与驱动绑定](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_CANManager/AP_CANManager.cpp) · [主辅协议](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_CANManager/AP_CANManager_CANDriver_Params.cpp) · [DroneCAN 定义](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_DroneCAN/AP_DroneCAN.cpp)

每版有五个键保留原英文。`CAN_SLCAN_CPORT` 的选项只列出前两个物理接口，`CAN_SLCAN_SERNUM` 只列到 Serial6，源码在支持的构建中还可以读取更高的编号。三个 `CAN_Dn_PC_ESC_BM` 公开位标签各有 32 项，Piccolo 电调实现只处理 16 路。[SLCAN 定义](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_CANManager/AP_SLCANIface.cpp) · [串口数量](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_SerialManager/AP_SerialManager_config.h) · [Piccolo 电调通道上限](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_PiccoloCAN/AP_PiccoloCAN_ESC.h)

### Rover 与 Tracker 4.7.x 遥控接收与信号质量说明

Rover 4.7.2–4.7.3 的固定官方 PDEF 每版有 107 个遥控及 RSSI 键，覆盖 104 个。Tracker 4.7.1–4.7.3 的每版有 100 个遥控键，覆盖 99 个。Tracker 的官方 PDEF 无 `RSSI_` 组。五版合计新增 418 条，撤回 1 条。覆盖 16 路遥控输入的 PWM 端点、中位、死区、反向和辅助功能，以及全局接收选项、协议掩码和覆盖超时。Rover 另有失控超时、RSSI 来源和模拟引脚及电压端点说明。[通道定义](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/RC_Channel/RC_Channel.cpp) · [全局定义](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/RC_Channel/RC_Channels_VarInfo.h) · [RSSI 实现](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_RSSI/AP_RSSI.cpp)

每路 `RCx_OPTION` 沿用对应机型的原选项表，Rover 有 102 项，Tracker 有 20 项。说明复用 #39 和 #45 已审阅的辅助功能术语。两个机型的原编号、排序、绑定和参数单位均沿用各自正式记录。[共用术语审阅 #426](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/pull/426)

Tracker 的 `RC_FS_TIMEOUT` 保留英文，其实现明确固定为无遥控失控状态，已撤回 4.7.3 的旧说明。Rover 的 `RSSI_CHANNEL` 说明与实现的可用通道范围有出入，`RSSI_CHAN_LOW` 和 `RSSI_CHAN_HIGH` 对反向 PWM 的端点方向表述有冲突，这三项保留英文。[Tracker 失控判定](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/AntennaTracker/RC_Channel_Tracker.h) · [Rover 失控超时](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/Rover/radio.cpp) · [RSSI 缩放](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_RSSI/AP_RSSI.cpp)

### Copter 与 Plane 4.7.3 四屏说明

正式版在官方固件服务器的分版目录登记，完整 SHA-256、源码标签和构建提交见来源登记。与 4.7.1 的英文和完整记录指纹均一致时，逐条登记到 4.7.3。Copter 与 Plane／QuadPlane 各有四个完整屏组，每屏 201 个键均已覆盖，共 1,608 条分版说明。

四屏补齐空速传感器温度和两路电池累计耗电量的显示与位置。此前已登记的八个含这些原键的固件版本也增加了对应说明。Copter 与 Plane 4.7.3 的 `ALTITUDE` 屏显按源码读取相对于 Home 点的高度，英文元数据保留 AGL 写法。[官方绘制源码](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_OSD/AP_OSD_Screen.cpp#L1442-L1450)

### Copter 与 Plane／QuadPlane 4.7.2 说明复用

两份完整官方 PDEF 均绑定正式构建 fb773567896014da007bca58358704d4a0d8516f。仅复用同机型已审阅且原键唯一、英文、参数组和完整记录指纹均一致的说明。Copter 增加 1,247 条，Plane／QuadPlane 增加 1,239 条，涵盖四屏 OSD、MAVLink 遥测、日常诊断、SITL 环境、通知屏和只读字段。四屏 OSD 每个屏组均覆盖 201 项；全局告警阈值与失效保护切屏设置保留英文。所有新增内容均为参数说明。已登记的值、范围、单位和枚举沿用官方记录。

完整原文件中 Copter 与 Plane 分别有 235 和 190 个重名键，均未登记。同机型没有可证的已审阅来源、原文或字段变化，以及仍需专项审阅的安全关键参数继续显示原文。5,688 和 5,722 分别是完整官方文件的不同原键数，实际连接设备所收参数随固件和板卡而变。[Copter 固定 PDEF](https://firmware.ardupilot.org/Copter/stable-4.7.2/__METADATA__/apm.pdef.xml) · [Plane 固定 PDEF](https://firmware.ardupilot.org/Plane/stable-4.7.2/__METADATA__/apm.pdef.xml)

### Rover 和 Tracker 惯导传感器设备编号

在 63 份现有固定 PDEF 中核对了加速度计和陀螺仪设备编号。Rover 4.7.2、Tracker 4.7.1 和 Tracker 4.7.2 各登记十条全部匹配的只读说明，包括 `INS`、`INS4_` 和 `INS5_` 组里五组加速度计和陀螺仪的编号。逐条复用同机型 4.7.3 的已审阅说明，按原键、英文、全部元数据指纹和只读标记核对，保留空单位和原字段。其他已登记正式版中，官方存在的同组编号已覆盖。

### Rover 和 Tracker 4.7.2 气压计只读说明

Rover 和 Tracker 正式 4.7.2 各登记官方 `BARO` 组的全部六条只读说明，包括三个传感器的设备编号 `BARO1_DEVID` 至 `BARO3_DEVID` 和校准后的地面气压 `BARO1_GND_PRESS` 至 `BARO3_GND_PRESS`。原键、英文、完整记录指纹和同机型 4.7.3 的已审阅说明逐条吻合。校准气压保留原单位 Pa。每机型本组其余十个可写键继续使用官方英文。[4.7.2 官方气压计定义](https://github.com/ArduPilot/ardupilot/blob/fb773567896014da007bca58358704d4a0d8516f/libraries/AP_Baro/AP_Baro.cpp#L93-L212)

### Rover 和 Tracker 4.7.2 日志后端说明

Rover 和 Tracker 的正式 4.7.2 在官方 `LOG` 组各登记 11 条已审阅说明，覆盖日志后端选择、缓冲、文件轮换、空闲空间和限速。两版的原键、英文和完整记录指纹一致，上游版本差异不涉及日志库。条目的原位号、范围、单位及 0 值含义保留。`LOG_DISARMED` 和 `LOG_REPLAY` 在原批次暂留英文，后续专项已复用同机型审阅说明。每机型本组共有 13 个原键。[上游两版差异](https://github.com/ArduPilot/ardupilot/compare/fb773567896014da007bca58358704d4a0d8516f...d9c5097c3d8333435712ffed86bca8ce00c4bb46)

### 五机型 4.7.2 通用串口说明

Copter、Plane／QuadPlane、Rover、Sub、Tracker 的正式 4.7.2 分别新增 14 条增强简中说明。各机型仅复用本机型 4.7.3 已登记、与固定 4.7.2 PDEF 的原键、英文及完整记录指纹一致的 `SERIAL0` 至 `SERIAL6` 协议和波特率说明。原编号、波特率选项、范围及重启字段均保留。原英文仍说明刷写其他机型固件会重置全部参数。

原批次每机型暂留 15 个编号串口键。`SERIAL1_OPTIONS` 至 `SERIAL6_OPTIONS` 涉及已迁移到 MAV 遥测选项的第 10、12 位，4.7.2 仍会检查旧位。后续专项核对了旧位检查及其迁移目标。`SERIAL7` 至 `SERIAL9` 的 9 个键缺少已审阅译文。串口透传键单独跟踪。[4.7.2 串口参数定义](https://github.com/ArduPilot/ardupilot/blob/fb773567896014da007bca58358704d4a0d8516f/libraries/AP_SerialManager/AP_SerialManager.cpp#L245-L278) · [4.7.2 旧选项位检查](https://github.com/ArduPilot/ardupilot/blob/fb773567896014da007bca58358704d4a0d8516f/libraries/AP_SerialManager/AP_SerialManager.cpp#L769-L786)

### Copter 与 Plane 4.7.2／4.7.3 通知灯

两机型在 4.7.2 和 4.7.3 均登记通知灯亮度和串行灯数量。记录的原英文、参数组及完整字段指纹一致。两机型固定 PDEF、上游发布标签和官方 SITL 构建记录均指向同一 4.7.2 完整提交。`NTF_LED_BRIGHT` 保留亮度选项 0 至 3 及 USB 连接时最高为低档的限制。`NTF_LED_LEN` 保留 NeoPixel／ProfiLED 数量范围 1 至 32 和重启要求。两份完整文件的 SHA-256 及构建提交见 `sources.json`。[ArduPilot 参数定义](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_Notify/AP_Notify.cpp#L136-L209)

### OSD 侧栏间距与长度

只给横向间距、竖向长度两个键增加说明，保留「向右按列扩展」「向上下按行等量延伸」的区别和原范围。当前目录已经登记的 Copter 和 Plane 4.6.3／4.7.1、Sub 4.7.1 共 5 版新增十条。4.5.7 无对应键。未引入新固件来源、修改默认值或写入；其他布局和告警不在此范围内。

### OSD 字体

七份完整 PDEF 中的 OSD 字体键均为 `OSD_FONT`、`OSD1_FONT`、`OSD2_FONT`、`OSD3_FONT` 和 `OSD4_FONT`，各版从 0/5 增至 5/5。通用字体编号从 0 开始，上限取决于可用字体，元数据标注需重启。四个分屏键分别选择第 1 至第 4 屏的字体，仅适用于 MSP DisplayPort，原范围均为 0 至 21。五个键均无单位或枚举选项。[通用字体定义](https://github.com/ArduPilot/ardupilot/blob/dbe792162d06cab66c3475fd5556bf7a120f119e/libraries/AP_OSD/AP_OSD.cpp#L92-L97) · [分屏字体定义](https://github.com/ArduPilot/ardupilot/blob/dbe792162d06cab66c3475fd5556bf7a120f119e/libraries/AP_OSD/AP_OSD_Screen.cpp#L1071-L1085)

PX4 v1.16.0 的参数参考、MSP 和 ATXXXX 两个 OSD 驱动均未列出这五个键。上表统计已登记的 ArduPilot 固件。PX4 各板包的参数分母见前面的 PX4 分版参数说明。[PX4 固定版本参数参考](https://github.com/PX4/PX4-Autopilot/blob/6ea3539157ca358c70a515878b77077af7d4611d/docs/en/advanced_config/parameter_reference.md) · [MSP 驱动参数](https://github.com/PX4/PX4-Autopilot/blob/6ea3539157ca358c70a515878b77077af7d4611d/src/drivers/osd/msp_osd/module.yaml) · [ATXXXX 驱动参数](https://github.com/PX4/PX4-Autopilot/blob/6ea3539157ca358c70a515878b77077af7d4611d/src/drivers/osd/atxxxx/params.c)

### IMU 诊断日志帮助

只增加已登记的 7 版中样本总数、写入日志间隔和每间隔写入样本数的说明，共 21 条。保留官方英文、向下取为 32 倍数、毫秒单位和原重启条件，不是修改飞控的 IMU 采样率。没有加入位掩码选项、远程日志、推荐值或写入操作；不带其他未登记版本。三条帮助的作用范围仅为本地诊断日志。

### Rover 4.6.3

本批登记 `CRUISE_SPEED`、`TURN_RADIUS`、`WP_SPEED`、`WP_RADIUS` 的中文说明。原键、官方英文、单位和范围按对应正式版本的固定文件校验。

### Tracker 4.7.1

本批登记 `STAT_BOOTCNT`、`STAT_RUNTIME` 的中文说明。原键、官方英文、单位和范围按对应正式版本的固定文件校验。

### 四屏电池用量条（仅 MSP OSD）

恢复此前审过的 8 个位置原键在七版的 56 条显示说明。原横向范围为 0 至 59，纵向范围为 0 至 21。只显示帮助文字，不改变位置或电池测量、告警计算。新增 4 个分屏显示开关原键跨七版的 28 条说明，保留原选项 0 / 1，仅解释是否显示电池用量条。

### 四屏平均单体电压显示（仅 MSP OSD）

七份固定 PDEF 的 12 个原键新增 84 条显示说明，保留原显示选项 0 / 1 和横向 0 至 59、纵向 0 至 21 的范围。仅解释四屏项目显示和位置，不改变测量、估算、告警或遥测。此批连同电池用量条完成时，四分屏组共覆盖 784 / 5,628 条。

其余预备批次的来源和范围见 [osd-basic-speed](parameter-osd-basic-speed.zh-CN.md) · [raw-sensor-rate](parameter-raw-sensor-rate.zh-CN.md) · [vfr-hud-rate](parameter-vfr-hud-rate.zh-CN.md)。


## 普通英文说明从哪里来

ArduPilot 源码 `Parameters.cpp` 和各库中的 `@DisplayName`、`@Description`、`@Values`、`@Bitmask` 等注释，经官方 `Tools/autotest/param_metadata/param_parse.py` / `xmlemit.py` 生成 `apm.pdef.xml`。MAVLink 普通参数协议本身传参数名、值和类型，不随每个值传送完整英文或中文说明。

现有普通参数表实际走 `ConfigRawParams.LoadMetadataAndUpdateCells` → `ParameterMetaDataRepository.GetParameterMetaData`。原链路按每个字段查询：当前机型 PDEF → SITL PDEF → AP_Periph PDEF → 旧格式 APM XML；成功结果还有 5 分钟滑动内存缓存。旧格式先尝试用户目录的 `ParameterMetaData.xml`，加载失败才使用运行目录 `ParameterMetaDataBackup.xml`。这是代码规定的顺序，不能从截图或某个文件存在就认定当前进程实际采用了哪一份。

原 PDEF 下载地址是 `https://autotest.ardupilot.org/Parameters/{vehicle}/apm.pdef.xml.gz`，机型名为 `ArduCopter`、`ArduPlane`、`Rover`、`ArduSub`、`AntennaTracker`，另有 AP_Periph、Blimp、Heli、SITL。原代码也尝试 `Parameters/versioned/{Copter|Plane|Rover|Sub|Tracker}/stable-{版本}/apm.pdef.xml`。 gzip 下载先解压为机型 `.xml`，`Reload` 使用 `XDocument.Load` 读取 XML；例如共享数据目录下的 `ArduCopter.apm.pdef.xml`，版本文件则是 `Copter4.6.3.apm.pdef.xml`。版本加载会把内存中的机型索引指向版本文件；因此磁盘上通用文件存在，也不足以证明当前查询采用它。`app.config` 中的 `raw.oborne.me` C++ 地址用于旧解析器/调试生成路径，不能称为普通参数表每次查询时的唯一来源。

| 文件种类 | 当前源码的解析位置 | Windows 目录规则，非 GPD 实测路径 |
| --- | --- | --- |
| 下载的 `*.apm.pdef.xml(.gz)` 与版本文件 | `ParameterMetaDataRepositoryAPMpdef` | `Settings.GetDataDirectory()`，非 Mono 下为系统 `CommonApplicationData` 特殊目录加 `TitanPlanner` |
| 用户旧格式 `ParameterMetaData.xml` | `ParameterMetaDataRepositoryAPM` | `Settings.GetUserDataDirectory()`，Windows 默认是系统 `MyDocuments` 特殊目录加 `TitanPlanner`，也可受 `CustomUserDataDirectory` 影响 |
| `ParameterMetaDataBackup.xml` | 同上，旧格式后备 | `Settings.GetRunningDirectory()`，通常为入口程序集所在目录；桌面 csproj 将它作为 Content 复制到输出，非桌面程序集中的内嵌英文说明 |
| `ParameterFactMetaData.xml` | PX4 分支解析器 | 不属于 ArduPilot 的普通说明查询分支 |
| 首批官方子集与中文目录 | 新显示层 | 嵌入 `MissionPlanner.Utilities.dll` 的两个独立 XML 资源；原版 `zh-Hans` 资源字节保持不变 |
| 新显示层下载缓存 | `ParameterDescriptionStore` | 用户目录下 `ParameterDescriptions/<机型>/<实际版本>/<源 SHA256>.apm.pdef.xml`，`current.txt` 同时核对源 URL 与 SHA256 |

系统特殊目录可能被迁移或重定向，安装版也可能来自另一源码提交。这里没有读取 GPD 进程、安装文件或用户缓存，不能把上述规则写成某个真实 `C:\...` 路径，也不能断言 GPD 当前加载的文件。`Program.cs` 启动输出含 Data Dir、Running Dir、User Data Dir；原下载器日志会记录 URL。GPD 验收需另保存入口 EXE 路径/版本/源码 SHA、这些目录的实际值、相关 XML 的 SHA256，以及待核参数的实际源节点。仅查看安装目录中有后备文件仍不能证明它被采用。

## 新显示层的匹配、更新与离线行为

显示层独立解析正式固件的完整版本字符串，与已经收到的 `AUTOPILOT_VERSION` 数字版本及类型交叉核对。机型必须一致；beta/rc/dev/自定义后缀、未知固件或两个版本信号冲突时不应用中文。报告的 Git SHA 若无法与元数据出处对应，也不应用中文；没有报告 SHA 时只表示按正式版本查官方参考，不能证明任意同版本定制构建都相同。

下载先请求带实际版本号的官方 `Parameters/versioned/.../stable-x.y.z/apm.pdef.xml`，有空档时再试 `https://firmware.ardupilot.org/<目录>/stable-x.y.z/__METADATA__/apm.pdef.xml`（Tracker 目录为 `AntennaTracker`）。备用文件必须在文档内明确标识同版本和构建，不能只信 URL；缓存和提示记录实际采用的来源。不把移动的 `stable` 或最新开发目录冒充当前固件。下载后检查 XML 结构、机型、可用的版本出处及构建标识，原始元数据文件按源 SHA256 分开缓存；最后才原子更新指针。校验失败、超时、无写权限或断网保留旧的有效同版本数据；冷启动离线只提供上述小子集。缓存成功检查间隔为 7 天，网络不阻塞 UI；未知版本没有凭空生成的离线记录。中文只依赖登记的原文 SHA256 和整条字段指纹，不调用在线翻译服务。

如需排查参数说明加载失败，可在本机订阅 .NET EventSource `MissionPlanner-ParameterDescriptions` 的警告事件 1。事件仅包含读取缓存、刷新或写入缓存的阶段名和固定错误类别，不附带文件路径、网址、异常正文、设备标识或参数内容。该诊断不会主动创建日志文件。离线测试入口为 `--parameter-load-diagnostics`。

Copter 和 Plane 的 4.7.2、4.7.3 正式版均有各自的固定来源。两版的元数据不能互换；各版本、构建和参数记录按登记范围核对，未登记说明沿用英文。

每次显示绑定机体对象、版本和语言；新来源、切换机体或语言会换用新会话，旧异步结果不能回填。搜索查当前快照中的说明与枚举，包含从未滚动到的行，支持一个汉字。全部参数表沿用默认行高。“中文(简体)2”中双击说明或选项，或选中单元格后按 F1，可在只读窗口滚动阅读完整内容。

## 已知盲点与后续阶段

- 官方最新文档来自开发源码，版本目录有空档；正式发布服务器的 `__METADATA__` 也是另一来源。本轮已加入按实际版本固定并经过文档版本/构建验证的备用来源，仍不接受移动 stable 别名。
- 官方 XML 本身可包含同名不同后端/机架定义。实测最新 Copter 的 `ATC_RAT_RLL_P` 有不同范围，部分 `BATT2_*` 有不同解释；原索引取第一条。新显示层保留冲突文本/范围并标示冲突，在满足来源和记录条件时附加共用说明或按原顺序分别附译，不据此改写原编辑器的限制。
- 同名枚举跨固件含义不同，例如 `FS_GCS_ENABLE=1` 在 Copter、Rover、Sub 并不等价。Rover 4.6.3 提供导航、四屏 OSD 和遥测说明。未覆盖的参数沿用英文。Sub 的中文说明覆盖上表所列的 4.7.1。Blimp、AP_Periph、旧 Heli、开发/定制固件、Lua 动态参数、外围组件与编译裁剪均未承诺完整覆盖。
- 实际参数列表仍以飞控收到的数据为准，不把元数据全集作为当前硬件的可写参数列表。板型引脚、可选驱动/后端、启用后才出现的参数，需要实际构建及设备上下文。
- 中文说明层与原控件/数值校验层分开。本批不统一基本/扩展调参页或位掩码编辑窗的翻译，也不修正原共享元数据缓存与约束匹配。普通编辑器的整数枚举 API 还会忽略小数枚举；新说明显示保留原小数字符串，不改变原编辑行为。
- 原文也可能不充分或含错，不能仅凭机器翻译生成缺失条件。高风险说明应逐项核对对应源码与官方文档，审阅解锁/上锁、失效保护优先级、条件、否定、特殊值和单位，完成对应 SITL/实机只读验证后再扩大覆盖。
- 将来可探测 MAVLink Component Metadata 的 URI/CRC/翻译能力，但不能假定所有 ArduPilot 构建都支持；厂商/脚本参数需可追溯的扩展包和独立许可。

## 维护和复跑

中文来源为 `localization/zh-Hans/parameter-translations.json`，经 `scripts/localization/build_parameter_catalog.py` 生成独立资源。生成器会拒绝原文/字段指纹变化和重复范围，不自动给新英文批准旧中文。官方摘录和完整源文件摘要见 `localization/parameters/official-first-batch.xml.gz`、`sources.json`、`NOTICE.md`；不修改冻结的原版中文资源，不从第三方中文包批量搬运未知许可内容。

```powershell
python scripts/localization/build_parameter_catalog.py --check
python -m unittest discover -s scripts/ci/tests -p test_parameter_descriptions.py -v
dotnet run --project MissionPlannerTests/ParameterDescriptions/ParameterDescriptions.csproj -c Release
```

更新正式摘录时，将原记录生成的 XML 放在临时目录，运行 `python scripts/localization/build_parameter_catalog.py --pack-formal-bundle <临时 XML>`。命令按原字节打包，使用固定 gzip 时间戳。提交生成的 `official-first-batch.xml.gz` 及对应目录更新。构建直接嵌入该压缩资源。

核心测试覆盖版本/构建冲突、4.7.3 与移动 stable=4.7.2 的区别、同版本不同源摘要、英文/范围/单位/枚举不变、待复核、重复定义、未知固件、缓存新鲜/过期/损坏/断网/写失败、XML DTD 拒绝及中文搜索数据。可选 `--source-directory` 对下载原文件与首批摘录逐记录比对；默认测试完全离线。

在独立 Windows 测试会话编译本分支，再运行：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/localization/test_parameter_descriptions.ps1 -BuildDirectory <已编译目录> -ResultsDirectory <独立结果目录>
```

GUI 探针加载实际程序和 Utilities DLL，只填合成参数，不激活连接、不发送参数/解锁命令；检查未呈现行的中文/英文搜索、双语枚举编号、说明加载后的默认行高和只读全文窗口，并输出截图。完整应用的系统缩放、主题和真实连接另行验收。

本轮云端执行了 .NET 8 核心断言、源文件比对、Python 目录校验及定向 .NET Framework 4.7.2 编译（新 UI 部分使用明确的宿主替身）。GUI 探针完成编译，未在云端执行 Windows 原生 GUI，也未执行完整应用构建或飞行验证。原程序已存在的显示、读写和元数据限制不因这些测试通过而视为全部解决。
