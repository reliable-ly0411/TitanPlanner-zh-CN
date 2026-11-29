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
