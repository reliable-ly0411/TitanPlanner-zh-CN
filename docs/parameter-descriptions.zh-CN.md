# 参数表双语说明与验证边界

本功能保留参数键、官方英文及原始单位、范围、枚举编号，在“中文(简体)2”参数表增加独立中文说明与中文搜索。显示时完整英文在前，中文解释在后；缺译、待复核和冲突提示也放在原文之后。中文可重新组织解释，但只对已登记的机型、正式版本及原文/字段指纹生效。缺译保留英文；原文或关联字段变化显示“待复核”，不复用旧中文。首批只改变显示、搜索与阅读布局，参数读取、写入、范围校验、默认值及位掩码编辑算法沿用原链路。

## 当前范围

当前目录覆盖 10,944 个不同的机型参数键，按固件版本展开为 43,427 条中文说明。已登记 54 个末个正式版，另保留 9 个分版摘录。末个正式版目标范围内已译 32,795 条，仍有 86,436 个键保留英文。

| 固件 | 正式版本 | 官方不同参数键 | 已有中文说明 | 未覆盖 | OSD 字体已译／全部 |
| --- | --- | ---: | ---: | ---: | ---: |
| Copter | 4.1.6 | 2,839 | 681 | 2,158 | 1 / 1 |
| Copter | 4.2.4 | 2,974 | 722 | 2,252 | 1 / 1 |
| Copter | 4.3.8 | 3,166 | 814 | 2,352 | 1 / 5 |
| Copter | 4.4.4 | 3,485 | 871 | 2,614 | 1 / 5 |
| Copter | 4.5.7 | 4,426 | 1,498 | 2,928 | 5 / 5 |
| Copter | 4.6.3 | 4,776 | 1,577 | 3,199 | 5 / 5 |
| Copter | 4.7.1 | 5,688 | 781 | 4,907 | 5 / 5 |
| Copter | 4.7.2 | 5,688 | 1,263 | 4,425 | 5 / 5 |
| Copter | 4.7.3 | 5,692 | 2,125 | 3,567 | 5 / 5 |
| Plane／QuadPlane | 4.1.7 | 2,933 | 674 | 2,259 | 1 / 1 |
| Plane／QuadPlane | 4.3.8 | 3,207 | 804 | 2,403 | 1 / 5 |
| Plane／QuadPlane | 4.4.4 | 3,513 | 862 | 2,651 | 1 / 5 |
| Plane／QuadPlane | 4.5.7 | 4,485 | 1,502 | 2,983 | 5 / 5 |
| Plane／QuadPlane | 4.6.3 | 4,851 | 1,579 | 3,272 | 5 / 5 |
| Plane／QuadPlane | 4.7.1 | 5,722 | 793 | 4,929 | 5 / 5 |
| Plane／QuadPlane | 4.7.2 | 5,722 | 1,255 | 4,467 | 5 / 5 |
| Plane／QuadPlane | 4.7.3 | 5,726 | 2,144 | 3,582 | 5 / 5 |
| Rover | 4.1.5 | 2,650 | 610 | 2,040 | 1 / 1 |
| Rover | 4.2.3 | 2,749 | 642 | 2,107 | 1 / 1 |
| Rover | 4.4.0 | 3,275 | 784 | 2,491 | 1 / 5 |
| Rover | 4.5.7 | 4,209 | 1,411 | 2,798 | 5 / 5 |
| Rover | 4.6.3 | 4,559 | 1,491 | 3,068 | 5 / 5 |
| Rover | 4.7.2 | 5,442 | 1,495 | 3,947 | 0 / 5 |
| Rover | 4.7.3 | 5,446 | 2,506 | 2,940 | 5 / 5 |
| Sub | 4.0.3 | 1,355 | 270 | 1,085 | 0 / 0 |
| Sub | 4.1.2 | 1,686 | 361 | 1,325 | 0 / 0 |
| Sub | 4.7.1 | 5,369 | 743 | 4,626 | 5 / 5 |
| Sub | 4.7.2 | 5,369 | 1,285 | 4,084 | 5 / 5 |
| Sub | 4.7.3 | 5,373 | 2,002 | 3,371 | 5 / 5 |
| Tracker | 4.5.7 | 2,432 | 400 | 2,032 | 0 / 0 |
| Tracker | 4.6.3 | 2,728 | 475 | 2,253 | 0 / 0 |
| Tracker | 4.7.1 | 3,582 | 1,184 | 2,398 | 0 / 0 |
| Tracker | 4.7.2 | 3,582 | 1,216 | 2,366 | 0 / 0 |
| Tracker | 4.7.3 | 3,582 | 1,427 | 2,155 | 0 / 0 |

每行的分母是该版完整官方参数文件（PDEF）中不同的参数键数，同一键在不同版本分别计数。重名或字段冲突的键计入分母，只有与唯一原记录完全匹配的中文说明才计入已译。实际机体的参数数量取决于固件构建和硬件配置。文件地址、发布标签、源码提交和完整 SHA-256 见[来源登记](../localization/parameters/sources.json)。


Rover、Sub 和 Tracker 4.7.2 共复用 2,262 条说明。来源文件内的标签和完整提交与上游标签、各自的官方 SITL 构建记录一致。只复用同机型中原键、英文和完整记录指纹一致的已有译文。同名多定义的键和其余未审阅的键保留英文。

### 复用已审阅说明

同一参数组、参数键及完整记录指纹一致时，目录中的复用条目引用现有译文。机型间复用仅适用于两边的同名库参数组。生成器用各版本的固定原始 PDEF 核对每条来源和目标，排除重名定义、空说明和多个不同译文。生成结果按机型、正式版本与原键单独登记，完整记录变化时回到已有英文显示规则。

本批把 9,085 个分版参数说明登记为 2,918 条复用索引。Plane 4.7.3 新增 53 个，Copter 4.7.3 新增 161 个。可对本地核验过的完整 PDEF 重跑提案生成器，输入按 Family-version.xml 命名。

    python scripts/localization/reuse_parameter_descriptions.py /path/to/pinned-pdef /path/to/proposal

### 历史固件重建资料

固定官方 PDEF 缺失时，从已核对的上游正式标签或官方板卡的发布记录取得源码提交，用对应提交内的参数生成器重建完整英文元数据。登记分别保存源码归档摘要、PDEF 摘要、生成器与上游凭据。地面站以机型和完整正式版本号选择重建资料。启动横幅与 MAVLink 正式版本同时可用时，版本号必须一致。构建哈希用于追溯重建源码。同版本定制构建可能存在参数定义差异。

| 固件 | 正式版本 | 重建不同参数键 | 已有中文说明 | 未覆盖 |
| --- | --- | ---: | ---: | ---: |
| Copter | 2.7.3 | 117 | 19 | 98 |
| Copter | 2.8.1 | 124 | 21 | 103 |
| Copter | 2.9.1 | 173 | 22 | 151 |
| Copter | 3.1.5 | 412 | 30 | 382 |
| Copter | 3.2.1 | 511 | 30 | 481 |
| Copter | 3.4.6 | 749 | 44 | 705 |
| Copter | 3.5.7 | 999 | 85 | 914 |
| Copter | 3.6.12 | 1,457 | 248 | 1,209 |
| Copter | 4.0.8 | 2,163 | 503 | 1,660 |
| Plane | 3.0.3 | 410 | 29 | 381 |
| Plane | 3.1.0 | 460 | 29 | 431 |
| Plane | 3.2.2 | 528 | 29 | 499 |
| Plane | 3.3.0 | 565 | 38 | 527 |
| Plane | 3.5.3 | 750 | 38 | 712 |
| Plane | 3.6.0 | 799 | 38 | 761 |
| Plane | 3.7.1 | 848 | 42 | 806 |
| Plane | 3.8.5 | 1,137 | 209 | 928 |
| Plane | 3.9.11 | 1,600 | 246 | 1,354 |
| Plane | 4.0.9 | 2,201 | 505 | 1,696 |
| Plane | 4.2.3 | 3,055 | 713 | 2,342 |
| Rover | 3.2.3 | 811 | 155 | 656 |
| Rover | 3.3.0 | 900 | 145 | 755 |
| Rover | 3.4.2 | 937 | 167 | 770 |
| Rover | 3.5.2 | 1,631 | 212 | 1,419 |
| Rover | 4.0.0 | 1,955 | 430 | 1,525 |
| Sub | 3.5.4 | 863 | 64 | 799 |
| Tracker | 0.7.2 | 178 | 38 | 140 |
| Tracker | 1.0.0 | 230 | 38 | 192 |
| Tracker | 1.1.0 | 551 | 71 | 480 |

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

Sub 小批次仅翻译官方标为只读的统计说明。飞行时间/次数按固件记录的统计名称翻译，不推断潜水时间、驾驶条件或实际计数行为；不收录 `STAT_RESET`。来源为[版本固定的官方元数据](https://autotest.ardupilot.org/Parameters/versioned/Sub/stable-4.7.1/apm.pdef.xml)，文件内标记的 `Sub-4.7.1` SHA 与官方 Git 标签一致；完整源文件 SHA-256 见 `sources.json`。

`WP_YAW_BEHAVIOR` 和 `Q_RTL_MODE` 的枚举显示原英文及中文，原编号不变。4.7 的改名与单位变化分别保存官方原记录，不做参数别名替换或数值换算。解锁检查、失效保护、电机/舵机方向等高风险参数不在首批中文范围内。

Plane 4.6.3 的 `BARO1_DEVID` 依据同版本[官方参数资料](https://autotest.ardupilot.org/Parameters/versioned/Plane/stable-4.6.3/apm.pdef.xml)中的只读设备编号说明；不引申成气压计设定项。

### Copter 只读说明扩充

在原三版各 37 条基础上，新增 114 条精确分版说明。范围为传感器设备编号、校准后的地面气压及温度学习结果、固件统计、任务项计数、图传频率显示和 GPS 节点编号状态。逐版核对固定原始 PDEF 的英文、全部字段指纹及只读标记；保留单位、范围、增量和易变标记，不加入参数设置、重置或状态告警。旧版缺失的扩展编号及统计不套译；GPS 名称按所属版本独立登记，不使用别名。

| 正式版 | 精确中文／官方不同键（原来各 37） | 未覆盖 | 重名键／指纹冲突 |
| --- | ---: | ---: | ---: |
| 4.5.7 | 73 / 4,426 | 4,353 | 77 / 44 |
| 4.6.3 | 73 / 4,776 | 4,703 | 77 / 44 |
| 4.7.1 | 79 / 5,688 | 5,609 | 235 / 156 |

分母不是任意设备的实际参数数。固定原文件 SHA 和版本标记见 sources.json；4.5.7 文件内为标签与生成时间，构建提交另由官方标签核验。离线覆盖可用以下命令按版本复跑；重复或不同指纹的官方定义不得算入有效覆盖。

    python scripts/localization/audit_parameter_coverage.py Copter 4.7.1 /path/to/apm.pdef.xml

### Plane／QuadPlane 只读说明扩充

在原 51／52／53 条基础上，只增加 104 条 PDEF 英文、只读标记及完整指纹相符的分版说明。覆盖设备编号、校准后气压、统计、任务项计数、图传频率显示与 GPS 节点状态。不加入 TCAL 或重置，不翻译旧版缺失的扩展空速编号，也不将改名后的 GPS 字段当同义别名。原有 4.6.3 BARO1_DEVID 译文和签名不变。

| 正式版 | 精确中文／官方不同键 | 未覆盖 | 重名键／指纹冲突 |
| --- | ---: | ---: | ---: |
| 4.5.7 | 84 / 4,485 | 4,401 | 32 / 16 |
| 4.6.3 | 84 / 4,851 | 4,767 | 32 / 16 |
| 4.7.1 | 92 / 5,722 | 5,630 | 190 / 128 |

分母是固定官方文件的唯一键，不代表任意设备具备全部参数。可用离线审计脚本按版核对完整 PDEF，重复键保持排除：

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

每版有十个键继续显示英文。第四、第五个 IMU 的 `USE` 和三轴 `POS` 记录称为第一个 IMU，与源码实例位置冲突。快速采样和批量采样掩码只列前三个 IMU 的位标签。全部参数表保留原轴向、量程、单位、位编号、英文选项及顺序。[惯性传感器定义](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_InertialSensor/AP_InertialSensor.cpp) · [辅助 IMU 定义](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_InertialSensor/AP_InertialSensor_Params.cpp) · [温度校准定义](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_InertialSensor/AP_InertialSensor_tempcal.cpp) · [谐波陷波定义](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/Filter/HarmonicNotchFilter.cpp)

### Rover 与 Tracker 4.7.x 姿态参考与估计器输入源说明

Rover 4.7.2–4.7.3 与 Tracker 4.7.1–4.7.3 的固定官方 PDEF 各有 22 个 `AHRS_` 和 16 个 `EK3_SRC*` 原键，五版同名记录的原英文和完整指纹一致。每版登记 33 条，合计新增 165 条分版说明。范围包括 AHRS 估计器类型、DCM 的 GPS 用途、横滚和俯仰配平、原点记录、官方原点脚本，以及 EKF3 三组位置、速度、偏航来源和全局来源选项。原枚举及位标签照常显示，来源组位掩码的第 2 位由官方源码保留。AHRS 回退说明按机型区分。Rover 走地面载体的前向及非前向分支，Tracker 说明保留官方选项并标明源码的作用范围。

每版有五个键保留英文。三个 `AHRS_CUSTOM_*` 是旧安装角迁移字段。偏航配平的原说明与旋转实现不一致。板卡方向官方表的 38 号标签与代码旋转不同，另缺少代码中的 41 号记录。说明和搜索沿用官方参数名、范围、单位、选项值和顺序。[AHRS 定义](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_AHRS/AP_AHRS.cpp) · [EKF3 来源定义](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_NavEKF/AP_NavEKF_Source.cpp) · [旋转枚举](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_Math/rotations.h)

### Rover 与 Tracker 4.7.x 罗盘说明

Rover 4.7.2–4.7.3 与 Tracker 4.7.1–4.7.3 的固定官方 PDEF 各有 87 个 `COMPASS_` 键，包含 14 个逐电机补偿键。五版同名记录的英文和完整指纹一致。每版覆盖 78 个键，本批新增 374 条分版说明，其中 24 条依据同机型已审阅的只读设备编号。覆盖罗盘实例、外置标识、优先级、航向使用、偏移、软铁矩阵、磁偏角及补偿等。全部参数表保留原编号、单位、范围、选项标签和顺序。

每版有九个键保留英文。三个旧自定义角用于迁移，三个安装方向的枚举有记录疑点。驱动掩码缺少源码中的 SITL 第 13 位标签。偏移学习的原说明仍提到已撤下的选项，校准拟合阈值的原说明遗漏主罗盘为内置时使用双倍阈值的条件。不同构建的驱动编译条件沿用官方定义。[罗盘定义](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_Compass/AP_Compass.cpp) · [驱动与学习枚举](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_Compass/AP_Compass.h) · [拟合阈值](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_Compass/AP_Compass_Calibration.cpp)

### Rover 与 Tracker 4.7.x GPS 接收与定位说明

Rover 4.7.2–4.7.3 与 Tracker 4.7.1–4.7.3 的固定官方 PDEF 各有 66 个 GPS 组记录，每版覆盖 33 个键。本批新增 161 条分版说明，其中 6 条复用同机型已审阅的只读 DroneCAN 节点编号。覆盖现行接收机类型、主接收机与自动切换、融合精度、第一根天线的位置、移动基线、卫星系统、测量延迟和更新间隔。原编号、顺序、单位和量程照常显示。接收机类型表的 24 个正式选项逐条核对，源码中仅供条件编译的模拟接收机编号不补入 PDEF。

每版 26 个旧别名和 7 个有疑点的现行键继续显示英文。第二天线三轴说明误用第一天线的正文。导航滤波表缺少源码的 `−1`，自动配置模式 3 与驱动选项第 8 位的说明存在作用范围差异，SBP 日志掩码未在对应驱动中找到实际读用。现行实例键和旧名各自匹配固件原记录。[GPS 主组和切换](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_GPS/AP_GPS.cpp) · [实例参数](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_GPS/AP_GPS_Params.cpp) · [移动基线](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_GPS/GPS_Backend.cpp#L305-L310)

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

Rover 和 Tracker 的正式 4.7.2 在官方 `LOG` 组各登记 11 条已审阅说明，覆盖日志后端选择、缓冲、文件轮换、空闲空间和限速。两版的原键、英文和完整记录指纹一致，上游版本差异不涉及日志库。条目的原位号、范围、单位及 0 值含义保留。`LOG_DISARMED` 和 `LOG_REPLAY` 尚无可复用的同机型审阅说明，沿用英文。每机型本组共有 13 个原键。[上游两版差异](https://github.com/ArduPilot/ardupilot/compare/fb773567896014da007bca58358704d4a0d8516f...d9c5097c3d8333435712ffed86bca8ce00c4bb46)

### 五机型 4.7.2 通用串口说明

Copter、Plane／QuadPlane、Rover、Sub、Tracker 的正式 4.7.2 分别新增 14 条增强简中说明。各机型仅复用本机型 4.7.3 已登记、与固定 4.7.2 PDEF 的原键、英文及完整记录指纹一致的 `SERIAL0` 至 `SERIAL6` 协议和波特率说明。原编号、波特率选项、范围及重启字段均保留。原英文仍说明刷写其他机型固件会重置全部参数。

每机型 29 个编号串口键中有 15 个继续显示英文。`SERIAL1_OPTIONS` 至 `SERIAL6_OPTIONS` 涉及已迁移到 MAV 遥测选项的第 10、12 位，4.7.2 仍会检查旧位，留待专项审阅。`SERIAL7` 至 `SERIAL9` 的 9 个键缺少已审阅译文。串口透传键单独跟踪。[4.7.2 串口参数定义](https://github.com/ArduPilot/ardupilot/blob/fb773567896014da007bca58358704d4a0d8516f/libraries/AP_SerialManager/AP_SerialManager.cpp#L245-L278) · [4.7.2 旧选项位检查](https://github.com/ArduPilot/ardupilot/blob/fb773567896014da007bca58358704d4a0d8516f/libraries/AP_SerialManager/AP_SerialManager.cpp#L769-L786)

### Copter 与 Plane 4.7.2／4.7.3 通知灯

两机型在 4.7.2 和 4.7.3 均登记通知灯亮度和串行灯数量。记录的原英文、参数组及完整字段指纹一致。两机型固定 PDEF、上游发布标签和官方 SITL 构建记录均指向同一 4.7.2 完整提交。`NTF_LED_BRIGHT` 保留亮度选项 0 至 3 及 USB 连接时最高为低档的限制。`NTF_LED_LEN` 保留 NeoPixel／ProfiLED 数量范围 1 至 32 和重启要求。两份完整文件的 SHA-256 及构建提交见 `sources.json`。[ArduPilot 参数定义](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_Notify/AP_Notify.cpp#L136-L209)

### OSD 侧栏间距与长度

只给横向间距、竖向长度两个键增加说明，保留「向右按列扩展」「向上下按行等量延伸」的区别和原范围。当前目录已经登记的 Copter 和 Plane 4.6.3／4.7.1、Sub 4.7.1 共 5 版新增十条。4.5.7 无对应键。未引入新固件来源、修改默认值或写入；其他布局和告警不在此范围内。

### OSD 字体

七份完整 PDEF 中的 OSD 字体键均为 `OSD_FONT`、`OSD1_FONT`、`OSD2_FONT`、`OSD3_FONT` 和 `OSD4_FONT`，各版从 0/5 增至 5/5。通用字体编号从 0 开始，上限取决于可用字体，元数据标注需重启。四个分屏键分别选择第 1 至第 4 屏的字体，仅适用于 MSP DisplayPort，原范围均为 0 至 21。五个键均无单位或枚举选项。[通用字体定义](https://github.com/ArduPilot/ardupilot/blob/dbe792162d06cab66c3475fd5556bf7a120f119e/libraries/AP_OSD/AP_OSD.cpp#L92-L97) · [分屏字体定义](https://github.com/ArduPilot/ardupilot/blob/dbe792162d06cab66c3475fd5556bf7a120f119e/libraries/AP_OSD/AP_OSD_Screen.cpp#L1071-L1085)

PX4 v1.16.0 的参数参考、MSP 和 ATXXXX 两个 OSD 驱动均未列出这五个键。上表只统计已登记的 ArduPilot 固件，PX4 各构建的完整参数分母尚未核实。[PX4 固定版本参数参考](https://github.com/PX4/PX4-Autopilot/blob/6ea3539157ca358c70a515878b77077af7d4611d/docs/en/advanced_config/parameter_reference.md) · [MSP 驱动参数](https://github.com/PX4/PX4-Autopilot/blob/6ea3539157ca358c70a515878b77077af7d4611d/src/drivers/osd/msp_osd/module.yaml) · [ATXXXX 驱动参数](https://github.com/PX4/PX4-Autopilot/blob/6ea3539157ca358c70a515878b77077af7d4611d/src/drivers/osd/atxxxx/params.c)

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

Copter 和 Plane 的 4.7.2、4.7.3 正式版均有各自的固定来源。两版的元数据不能互换；各版本、构建和参数记录按登记范围核对，未登记说明沿用英文。

每次显示绑定机体对象、版本和语言；新来源、切换机体或语言会换用新会话，旧异步结果不能回填。搜索查当前快照中的说明与枚举，包含从未滚动到的行，支持一个汉字。全部参数表沿用默认行高。“中文(简体)2”中双击说明或选项，或选中单元格后按 F1，可在只读窗口滚动阅读完整内容。

## 已知盲点与后续阶段

- 官方最新文档来自开发源码，版本目录有空档；正式发布服务器的 `__METADATA__` 也是另一来源。本轮已加入按实际版本固定并经过文档版本/构建验证的备用来源，仍不接受移动 stable 别名。
- 官方 XML 本身可包含同名不同后端/机架定义。实测最新 Copter 的 `ATC_RAT_RLL_P` 有不同范围，部分 `BATT2_*` 有不同解释；原索引取第一条。新显示层保留冲突文本/范围并标示冲突，暂停这类中文，不据此改写原编辑器的限制。
- 同名枚举跨固件含义不同，例如 `FS_GCS_ENABLE=1` 在 Copter、Rover、Sub 并不等价。Rover 4.6.3 提供导航、四屏 OSD 和遥测说明。未覆盖的参数沿用英文。Sub 的中文说明覆盖上表所列的 4.7.1。Blimp、AP_Periph、旧 Heli、开发/定制固件、Lua 动态参数、外围组件与编译裁剪均未承诺完整覆盖。
- 实际参数列表仍以飞控收到的数据为准，不把元数据全集作为当前硬件的可写参数列表。板型引脚、可选驱动/后端、启用后才出现的参数，需要实际构建及设备上下文。
- 中文说明层与原控件/数值校验层分开。本批不统一基本/扩展调参页或位掩码编辑窗的翻译，也不修正原共享元数据缓存与约束匹配。普通编辑器的整数枚举 API 还会忽略小数枚举；新说明显示保留原小数字符串，不改变原编辑行为。
- 原文也可能不充分或含错，不能仅凭机器翻译生成缺失条件。高风险说明应逐项核对对应源码与官方文档，审阅解锁/上锁、失效保护优先级、条件、否定、特殊值和单位，完成对应 SITL/实机只读验证后再扩大覆盖。
- 将来可探测 MAVLink Component Metadata 的 URI/CRC/翻译能力，但不能假定所有 ArduPilot 构建都支持；厂商/脚本参数需可追溯的扩展包和独立许可。

## 维护和复跑

中文来源为 `localization/zh-Hans/parameter-translations.json`，经 `scripts/localization/build_parameter_catalog.py` 生成独立资源。生成器会拒绝原文/字段指纹变化和重复范围，不自动给新英文批准旧中文。官方摘录和完整源文件摘要见 `localization/parameters/official-first-batch.xml`、`sources.json`、`NOTICE.md`；不修改冻结的原版中文资源，不从第三方中文包批量搬运未知许可内容。

```powershell
python scripts/localization/build_parameter_catalog.py --check
python -m unittest discover -s scripts/ci/tests -p test_parameter_descriptions.py -v
dotnet run --project MissionPlannerTests/ParameterDescriptions/ParameterDescriptions.csproj -c Release
```

核心测试覆盖版本/构建冲突、4.7.3 与移动 stable=4.7.2 的区别、同版本不同源摘要、英文/范围/单位/枚举不变、待复核、重复定义、未知固件、缓存新鲜/过期/损坏/断网/写失败、XML DTD 拒绝及中文搜索数据。可选 `--source-directory` 对下载原文件与首批摘录逐记录比对；默认测试完全离线。

在独立 Windows 测试会话编译本分支，再运行：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/localization/test_parameter_descriptions.ps1 -BuildDirectory <已编译目录> -ResultsDirectory <独立结果目录>
```

GUI 探针加载实际程序和 Utilities DLL，只填合成参数，不激活连接、不发送参数/解锁命令；检查未呈现行的中文/英文搜索、双语枚举编号、说明加载后的默认行高和只读全文窗口，并输出截图。完整应用的系统缩放、主题和真实连接另行验收。

本轮云端执行了 .NET 8 核心断言、源文件比对、Python 目录校验及定向 .NET Framework 4.7.2 编译（新 UI 部分使用明确的宿主替身）。GUI 探针完成编译，未在云端执行 Windows 原生 GUI，也未执行完整应用构建或飞行验证。原程序已存在的显示、读写和元数据限制不因这些测试通过而视为全部解决。
