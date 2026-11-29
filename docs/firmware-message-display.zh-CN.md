# 固件消息显示证据：ArduPilot EKF3 初始倾斜对准

| 来源 | 发送点与条件 | 支持显示 |
| --- | --- | --- |
| [ArduPilot d9c5097c](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_NavEKF3/AP_NavEKF3_Control.cpp#L511-L524) | `NavEKF3_core::checkAttitudeAlignmentStatus`，首次初始化时倾斜误差方差收敛后发 INFO。原模板 `EKF3 IMU%u tilt alignment complete`，参数为无符号 IMU 索引。 | 复用接收方已验证的 ArduPilot 4.7.3 版本与构建标记、车辆类型及完整数据包门槛；仅支持原文中 0–2 的精确拼写。 |

简体 2 的飞行数据消息列表保留整条英文，另显示「EKF3 IMU# 倾斜对准完成」。这不是偏航已对准、原点已建立或可解锁的声明。未知索引、其他版本/飞控、非 INFO、不完整或分片，以及拼写不同的消息都不追加这条译文。没有新增语音、高优先 HUD 或结构化 PX4 Events 的翻译。

相关测试位于 `MissionPlannerTests/Utilities/MessageDisplayContextTests.cs`。使用离线合成 MAVLink 报文对照原接收上下文，不连接飞控。

## PX4 1.17.0 四旋翼 GNSS 消息

在 [PX4 1.17.0 源码 d6f12ad1](https://github.com/PX4/PX4-Autopilot/releases/tag/v1.17.0) 中，下表的传统消息都来自 [EstimatorChecks](https://github.com/PX4/PX4-Autopilot/blob/d6f12ad1c4f70ad3230afd7d86e971421e02fef4/src/modules/commander/HealthAndArmingChecks/checks/estimatorCheck.cpp#L224-L274)。三个传统模板都以制表符 `\t` 结尾，参数数目为零。

| STATUSTEXT 原文 | 原等级 | 发送条件 | 简体中文 2 |
| --- | --- | --- | --- |
| `GNSS data fusion started\t` | INFO | 飞行器已解锁，估计器开始融合 GNSS 数据，且允许发送传统消息 | GNSS 数据融合已开始 |
| `GNSS data fusion stopped\t` | WARN | 飞行器已解锁，估计器停止融合 GNSS 数据，且允许发送传统消息 | GNSS 数据融合已停止 |
| `GNSS signal spoofed\t` | CRIT | 估计器新置位 GNSS 欺骗检查标志，且允许发送传统消息 | 检测到 GNSS 信号欺骗 |

接收侧沿用主组件、四旋翼 HEARTBEAT 以及 [正式版本和构建标记](https://github.com/PX4/PX4-Autopilot/blob/d6f12ad1c4f70ad3230afd7d86e971421e02fef4/src/modules/mavlink/mavlink_main.cpp#L1088-L1098) 的证明。三条消息只有在完整单帧的正文和严重度同时匹配时才显示附注。[PX4 的 STATUSTEXT 流](https://github.com/PX4/PX4-Autopilot/blob/d6f12ad1c4f70ad3230afd7d86e971421e02fef4/src/modules/mavlink/streams/STATUSTEXT.hpp#L88-L118) 给短消息也分配 ID。测试使用真实报文编解码和离线 TLog 接收，保留原始帧、制表符、严重度及重复行。未知来源、文本或分片使用收到的原文。

同一发送函数也发布以下零参数结构化事件。完整 ID 来自上游元数据生成器给出的 24 位 ID 和 [飞控组件位](https://github.com/PX4/PX4-Autopilot/blob/d6f12ad1c4f70ad3230afd7d86e971421e02fef4/platforms/common/include/px4_platform_common/events.h#L100-L118)。外部事件等级独立于 STATUSTEXT 的等级。

| EVENT 名称 | 完整 ID | 外部等级 |
| --- | --- | --- |
| `check_estimator_gnss_fusion_started` | `0x01E95843` | Info |
| `check_estimator_gnss_fusion_stopped` | `0x01E04AA7` | Info 或 Error，取决于本地位置有效性 |
| `check_estimator_gnss_warning_spoofing` | `0x018C1577` | Alert |

这些 EVENT 尚待接入消息页。后续覆盖需要按构建验证 [组件元数据及 CRC](https://github.com/PX4/PX4-Autopilot/blob/d6f12ad1c4f70ad3230afd7d86e971421e02fef4/src/modules/mavlink/streams/COMPONENT_METADATA.hpp#L61-L75)，并按 [事件序列与参数](https://github.com/PX4/PX4-Autopilot/blob/d6f12ad1c4f70ad3230afd7d86e971421e02fef4/src/modules/mavlink/mavlink_events.cpp#L183-L225) 回放。其他板型、版本、编译选项、动态消息和未匹配模板仍待盘点。

正文栏较窄时，已确认译文显示在同一消息的下一行。悬停可查看完整原文和译文，复制仍使用原文。

## PX4 1.17.0 四旋翼 EKF2 预检消息

[固定源码 d6f12ad1 的 EstimatorChecks](https://github.com/PX4/PX4-Autopilot/blob/d6f12ad1c4f70ad3230afd7d86e971421e02fef4/src/modules/commander/HealthAndArmingChecks/checks/estimatorCheck.cpp#L73-L120) 在 `EKF2_EN=1` 且估计器数据或主实例不可用时，通过[传统消息发布阶段](https://github.com/PX4/PX4-Autopilot/blob/d6f12ad1c4f70ad3230afd7d86e971421e02fef4/src/modules/commander/HealthAndArmingChecks/HealthAndArmingChecks.cpp#L73-L97) 发出以下消息。

| STATUSTEXT 原文 | 原等级 | 简体中文 2 |
| --- | --- | --- |
| `Preflight Fail: ekf2 missing data` | CRIT | 飞行前检查失败：EKF2 缺少数据 |

正文为固定字符串，无参数或末尾制表符。该消息与 GNSS 报文共用四旋翼版本、构建、主组件及完整正文的检查。消息页保留原文与重复行，既有播报使用同一译文并沿用入队去重。结构化事件 `check_estimator_missing_data` 独立于这条 STATUSTEXT。

## PX4 1.17.0 四旋翼估计器状态预检

[固定源码的 `checkEstimatorStatus`](https://github.com/PX4/PX4-Autopilot/blob/d6f12ad1c4f70ad3230afd7d86e971421e02fef4/src/modules/commander/HealthAndArmingChecks/checks/estimatorCheck.cpp#L136-L223) 在未解锁的预检中发布下列六条非 GNSS 固定正文。前五项按源码顺序取第一个触发的稳定性检查。磁干扰是独立检查，要求 `COM_ARM_MAG_STR >= 1` 且磁场干扰标志置位。六条都是零参数 CRIT，正文无末尾制表符。

| STATUSTEXT 原文 | 预检条件 | 简体中文 2 |
| --- | --- | --- |
| `Preflight Fail: heading estimate not stable` | 航向新息检查失败 | 飞行前检查失败：航向估计不稳定 |
| `Preflight Fail: horizontal velocity unstable` | 水平速度新息检查失败 | 飞行前检查失败：水平速度不稳定 |
| `Preflight Fail: vertical velocity unstable` | 垂直速度新息检查失败 | 飞行前检查失败：垂直速度不稳定 |
| `Preflight Fail: horizontal position unstable` | 水平位置新息检查失败 | 飞行前检查失败：水平位置不稳定 |
| `Preflight Fail: height estimate not stable` | 高度新息检查失败 | 飞行前检查失败：高度估计不稳定 |
| `Preflight Fail: Strong magnetic interference` | 磁场干扰检查触发 | 飞行前检查失败：强磁干扰 |

消息页和现有告警队列共用精确的译文，准入仍要求四旋翼主组件、固定正式构建、CRIT 和完整正文。原始报文、时间、等级、顺序及日志照原样保留，增加数字或改变正文时沿用原文。GNSS 质量检查的动态文案、独立传感器偏差检查及结构化 Events 另有发送路径。

## PX4 1.17.0 四旋翼 GNSS 预检与传感器诊断

[GNSS 质量预检](https://github.com/PX4/PX4-Autopilot/blob/d6f12ad1c4f70ad3230afd7d86e971421e02fef4/src/modules/commander/HealthAndArmingChecks/checks/estimatorCheck.cpp#L276-L475) 在未解锁、启用 GPS 支持且质量检查失败时，按上游顺序选择首个原因。拒绝解锁模式用 `Preflight Fail: ` 和 CRIT，警告模式用 `Preflight: ` 和 WARN，禁用时没有传统文本。源码模板唯一的 `%s` 是这两个前缀之间的差别。最长正文 49 字节，26 种组合可走完整单帧 STATUSTEXT。

| 原因正文 | 简体中文 2 译文正文 |
| --- | --- |
| `GPS fix too low` | GPS 定位等级过低 |
| `not enough GPS Satellites` | GPS 卫星数量不足 |
| `GPS PDOP too high` | GPS PDOP 过大 |
| `GPS Horizontal Pos Error too high` | GPS 水平位置误差过大 |
| `GPS Vertical Pos Error too high` | GPS 垂直位置误差过大 |
| `GPS Speed Accuracy too low` | GPS 速度精度过低 |
| `GPS Horizontal Pos Drift too high` | GPS 水平位置漂移过大 |
| `GPS Vertical Pos Drift too high` | GPS 垂直位置漂移过大 |
| `GPS Hor Speed Drift too high` | GPS 水平速度漂移过大 |
| `GPS Vert Speed Drift too high` | GPS 垂直速度漂移过大 |
| `GPS signal spoofed` | GPS 信号遭欺骗 |
| `Estimator not using GPS` | 估计器未使用 GPS |
| `Poor GPS Quality` | GPS 信号质量差 |

下列五条也是估计器健康与解锁检查中的普通 CRIT。[偏置检查](https://github.com/PX4/PX4-Autopilot/blob/d6f12ad1c4f70ad3230afd7d86e971421e02fef4/src/modules/commander/HealthAndArmingChecks/checks/estimatorCheck.cpp#L482-L553) · [估计器状态标志和 GPS 干扰](https://github.com/PX4/PX4-Autopilot/blob/d6f12ad1c4f70ad3230afd7d86e971421e02fef4/src/modules/commander/HealthAndArmingChecks/checks/estimatorCheck.cpp#L556-L607)

| STATUSTEXT 原文 | 简体中文 2 |
| --- | --- |
| `Preflight Fail: High Accelerometer Bias` | 预检失败：加速度计偏置过大 |
| `Preflight Fail: High Gyro Bias` | 预检失败：陀螺仪偏置过大 |
| `Compass needs calibration - Land now!\t` | 罗盘需要校准，请立即降落 |
| `GNSS heading not reliable - Land now!\t` | GNSS 航向不可靠，请立即降落 |
| `GPS jamming detected\t` | 检测到 GPS 信号干扰 |

固定来源、等级和正文同时匹配时，飞行数据消息页和现有播报共享译文。原文、顺序、时间、严重度及日志按原记录保留。数字、单位或其他附加文本照原文处理。偏置和磁干扰事件可携带轴索引、数值及阈值，GNSS 质量正文只给出原因。[PX4 Events 发送器](https://github.com/PX4/PX4-Autopilot/blob/d6f12ad1c4f70ad3230afd7d86e971421e02fef4/src/modules/mavlink/mavlink_events.cpp#L209-L221)

当前产品的消息页和固件播报以 `STATUSTEXT` 为入口，生成的 MAVLink 表缺少 `EVENT`（410）定义。结构化消息与元数据的解码及展示留在 #41。

## PX4 1.17.0 四旋翼飞行中位置告警

在固定正式构建 d6f12ad1 中，估计器飞行中状态检查通过以下两个传统模板报告位置问题。[低位置精度](https://github.com/PX4/PX4-Autopilot/blob/d6f12ad1c4f70ad3230afd7d86e971421e02fef4/src/modules/commander/HealthAndArmingChecks/checks/estimatorCheck.cpp#L609-L642) · [接近失效保护阈值](https://github.com/PX4/PX4-Autopilot/blob/d6f12ad1c4f70ad3230afd7d86e971421e02fef4/src/modules/commander/HealthAndArmingChecks/checks/estimatorCheck.cpp#L693-L726)

| STATUSTEXT 原文 | 原等级 | 简体中文 2 |
| --- | --- | --- |
| `Position estimate has low accuracy\t` | WARN | 位置估计精度较低 |
| `Estimated position error is approaching the failsafe threshold\t` | CRIT | 估计的位置误差已接近失效保护阈值 |

两个传统模板均为固定正文，末尾包含制表符。长消息由 MAVLink 2 分两片发送，沿用现有组包。飞行数据消息页保留原文、时间、顺序和等级，现有播报按原门槛使用同一译文。缺片超时、等级不一致或来源不匹配时按原路径显示和处理收到的英文，日志使用原接收正文。
