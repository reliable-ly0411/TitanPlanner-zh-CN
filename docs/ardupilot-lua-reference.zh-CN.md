# ArduPilot Lua 脚本参数中英对照

按参数原键或脚本名搜索，再用版本栏的编号核对机型和版本。模拟器版本后列出构建提交的前八位。范围两端均包含。

本表只解释所列上游脚本的文档。固件版本不能证明设备加载了哪个脚本，用户脚本也能声明同名参数。请同时核对脚本来源和版本。实例参数是否出现还取决于脚本配置。本表不参与设备参数匹配或写入。

## 适用版本

- **V01** 正式版 Copter、Plane（4.4.0–4.4.4、4.5.0–4.5.7、4.6.0–4.6.3、4.7.0–4.7.3）。正式版 Rover（4.4.0、4.5.0–4.5.7、4.6.0–4.6.3、4.7.0–4.7.3）。正式版 Sub（4.5.1、4.5.3、4.7.0–4.7.3）。正式版 Tracker（4.5.0–4.5.7、4.6.0–4.6.3、4.7.0–4.7.3）。模拟器 Copter、Plane、Rover（4.7.3@7881f752、4.8.0@373b86e8、4.8.0@fe7540b4）。
- **V02** 正式版 Copter、Plane、Rover、Tracker（4.5.0–4.5.7、4.6.0–4.6.3、4.7.0–4.7.3）。正式版 Sub（4.5.1、4.5.3、4.7.0–4.7.3）。模拟器 Copter、Plane、Rover（4.7.3@7881f752、4.8.0@373b86e8、4.8.0@fe7540b4）。
- **V03** 正式版 Copter、Plane、Rover、Tracker（4.5.0–4.5.7、4.6.0–4.6.3、4.7.0–4.7.3）。正式版 Sub（4.7.0–4.7.3）。模拟器 Copter、Plane、Rover（4.7.3@7881f752、4.8.0@373b86e8、4.8.0@fe7540b4）。
- **V04** 正式版 Copter、Plane（4.5.0–4.5.7、4.6.0–4.6.3、4.7.0–4.7.3）。正式版 Rover（4.5.0–4.5.6、4.6.0–4.6.2、4.7.0–4.7.1）。正式版 Sub（4.5.1、4.5.3、4.7.0–4.7.3）。正式版 Tracker（4.5.0–4.5.6、4.6.0–4.6.2、4.7.0）。模拟器 Copter、Plane（4.7.3@7881f752、4.8.0@373b86e8、4.8.0@fe7540b4）。
- **V05** 正式版 Copter、Plane（4.5.0–4.5.7、4.6.0–4.6.3、4.7.0–4.7.3）。正式版 Rover（4.5.0–4.5.7、4.6.0–4.6.2、4.7.0–4.7.1）。正式版 Sub（4.5.1、4.5.3、4.7.0–4.7.3）。正式版 Tracker（4.5.0–4.5.7、4.6.0–4.6.2、4.7.0）。模拟器 Copter、Plane（4.7.3@7881f752）。
- **V06** 正式版 Copter（4.5.0–4.5.6、4.6.0–4.6.2、4.7.0–4.7.2）。正式版 Plane、Tracker（4.5.0–4.5.6、4.6.0–4.6.2、4.7.0）。正式版 Rover（4.5.0–4.5.6、4.6.0–4.6.2、4.7.0–4.7.1）。正式版 Sub（4.5.1、4.5.3、4.7.0–4.7.2）。
- **V07** 正式版 Copter、Plane、Rover、Tracker（4.6.0–4.6.3、4.7.0–4.7.3）。正式版 Sub（4.7.0–4.7.3）。模拟器 Copter、Plane、Rover（4.7.3@7881f752、4.8.0@373b86e8、4.8.0@fe7540b4）。
- **V08** 正式版 Copter、Plane、Rover、Tracker（4.6.0–4.6.3、4.7.0–4.7.3）。正式版 Sub（4.7.0–4.7.3）。模拟器 Copter、Plane、Rover（4.7.3@7881f752）。
- **V09** 正式版 Copter、Plane、Rover、Sub、Tracker（4.7.0–4.7.3）。模拟器 Copter、Plane、Rover（4.7.3@7881f752、4.8.0@373b86e8、4.8.0@fe7540b4）。
- **V10** 正式版 Copter、Plane、Sub（4.7.0–4.7.3）。正式版 Rover（4.7.0–4.7.1）。正式版 Tracker（4.7.0）。模拟器 Copter、Plane（4.7.3@7881f752、4.8.0@373b86e8、4.8.0@fe7540b4）。
- **V11** 正式版 Copter、Sub（4.7.0–4.7.2）。正式版 Plane、Tracker（4.7.0）。正式版 Rover（4.7.0–4.7.1）。
- **V12** 模拟器 Copter、Plane、Rover（4.8.0@373b86e8、4.8.0@fe7540b4）。

## 参数说明

脚本路径相对于 ArduPilot 的 `libraries/AP_Scripting/`。英文来自固定版本的 PDEF。仅尾随空格不同的原文在表中共用一行，原始记录按各自指纹保留。

### applets/BattEstimate.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `BATT_SOC1_C1` | V06 | 电池估算器的系数 1。 | Battery estimator coefficient1 |
| `BATT_SOC1_C2` | V06 | 电池估算器的系数 2。 | Battery estimator coefficient2 |
| `BATT_SOC1_C3` | V06 | 电池估算器的系数 3。 | Battery estimator coefficient3 |
| `BATT_SOC1_C4` | V11 | 电池估算器的系数 4。 | Battery estimator coefficient4 |
| `BATT_SOC1_IDX` | V06 | 电池估算器的索引。 | Battery estimator index |
| `BATT_SOC1_NCELL` | V06 | 电池估算器的电芯数量。 | Battery estimator cell count |
| `BATT_SOC2_C1` | V06 | 电池估算器的系数 1。 | Battery estimator coefficient1 |
| `BATT_SOC2_C2` | V06 | 电池估算器的系数 2。 | Battery estimator coefficient2 |
| `BATT_SOC2_C3` | V06 | 电池估算器的系数 3。 | Battery estimator coefficient3 |
| `BATT_SOC2_C4` | V11 | 电池估算器的系数 4。 | Battery estimator coefficient4 |
| `BATT_SOC2_IDX` | V06 | 电池估算器的索引。 | Battery estimator index |
| `BATT_SOC2_NCELL` | V06 | 电池估算器的电芯数量。 | Battery estimator cell count |
| `BATT_SOC3_C1` | V06 | 电池估算器的系数 1。 | Battery estimator coefficient1 |
| `BATT_SOC3_C2` | V06 | 电池估算器的系数 2。 | Battery estimator coefficient2 |
| `BATT_SOC3_C3` | V06 | 电池估算器的系数 3。 | Battery estimator coefficient3 |
| `BATT_SOC3_C4` | V11 | 电池估算器的系数 4。 | Battery estimator coefficient4 |
| `BATT_SOC3_IDX` | V06 | 电池估算器的索引。 | Battery estimator index |
| `BATT_SOC3_NCELL` | V06 | 电池估算器的电芯数量。 | Battery estimator cell count |
| `BATT_SOC4_C1` | V06 | 电池估算器的系数 1。 | Battery estimator coefficient1 |
| `BATT_SOC4_C2` | V06 | 电池估算器的系数 2。 | Battery estimator coefficient2 |
| `BATT_SOC4_C3` | V06 | 电池估算器的系数 3。 | Battery estimator coefficient3 |
| `BATT_SOC4_C4` | V11 | 电池估算器的系数 4。 | Battery estimator coefficient4 |
| `BATT_SOC4_IDX` | V06 | 电池估算器的索引。 | Battery estimator index |
| `BATT_SOC4_NCELL` | V06 | 电池估算器的电芯数量。 | Battery estimator cell count |
| `BATT_SOC_COUNT` | V06 | 电池荷电状态（SOC）估算器的数量。 | Number of battery SOC estimators |

### applets/BatteryTag.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `BTAG_CUR_CYCLES` | V09 | 所有已连接电池中最高的循环次数。 | this is the highest value for battery cycles for all connected batteries |
| `BTAG_ENABLE` | V09 | 启用电池信息支持。 | enable battery info support |
| `BTAG_MAX_CYCLES` | V09 | 允许解锁的电池循环次数上限。 | max battery cycles for arming |

### applets/RockBlock-9704.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `RK9_BOOTED` | V09 | 读取 RockBlock 启动状态的 SERVOn GPIO 通道，连接到 RockBlock 接头上的 I_BTD。要求 SERVON_FUNCTION=-1。 | SERVOn GPIO channel that reads the Rockblock booted state. This connects to I_BTD on the Rockblock header. Requires SERVON_FUNCTION=-1 |
| `RK9_DEBUG` | V09 | 通过状态文本向地面站发送 RockBlock 调试信息。 | Sends Rockblock debug text to GCS via statustexts |
| `RK9_ENABLE` | V09 | 启用 RockBlock 收发功能。 | Enables the Rockblock sending and recieving |
| `RK9_FORCEHL` | V09 | 若尚未启用高延迟模式，则自动启用。 | Automatically enables High Latency mode if not already enabled |
| `RK9_PERIOD` | V09 | 在高延迟模式下，每隔 N 秒发送一次 RockBlock 更新。 | When in High Latency mode, send Rockblock updates every N seconds |
| `RK9_RELAY` | V09 | 控制 RockBlock 电源的 RELAYn 输出，连接到 RockBlock 接头上的 I_EN。 | RELAYn output to control Rockblock power. This connects to I_EN on the Rockblock header. |
| `RK9_SERPORT` | V09 | RockBlock 所接串口的索引，按设置为 28（脚本）的 SERIALn_ 端口计数。 | Serial port number to which the Rockblock is connected.This is the index of the SERIALn_ ports that are set to 28 for "scripting" |
| `RK9_TIMEOUT` | V09 | 当 RK9_FORCEHL=2 时，地面站通信超时达到此秒数后自动启用高延迟模式。 | If RK9_FORCEHL=2, this is the number of seconds of GCS timeout until High Latency mode is auto-enabled |

### applets/RockBlock.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `RCK_DEBUG` | V01 | 通过状态文本向地面站发送 RockBlock 调试信息。 | Sends Rockblock debug text to GCS via statustexts |
| `RCK_ENABLE` | V01 | 启用 RockBlock 收发功能。 | Enables the Rockblock sending and recieving |
| `RCK_FORCEHL` | V01 | 若尚未启用高延迟模式，则自动启用。 | Automatically enables High Latency mode if not already enabled |
| `RCK_PERIOD` | V01 | 在高延迟模式下，每隔 N 秒发送一次 RockBlock 更新。 | When in High Latency mode, send Rockblock updates every N seconds |
| `RCK_TIMEOUT` | V09 | 当 RCK_FORCEHL=2 时，地面站通信超时达到此秒数后自动启用高延迟模式。 | If RCK_FORCEHL=2, this is the number of seconds of GCS timeout until High Latency mode is auto-enabled |

### applets/ahrs-set-origin.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `AHRS_ORIG_ALT` | V10 | 若尚未设置 AHRS/EKF 原点，则使用此海拔高度，单位为米。 | AHRS/EKF origin will be set to this altitude (in meters above sea level) if not already set |
| `AHRS_ORIG_LAT` | V10 | 若尚未设置 AHRS/EKF 原点，则使用此纬度。 | AHRS/EKF origin will be set to this latitude if not already set |
| `AHRS_ORIG_LON` | V10 | 若尚未设置 AHRS/EKF 原点，则使用此经度。 | AHRS/EKF origin will be set to this longitude if not already set |

### applets/ahrs-source-extnav-optflow.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `ESRC_EXTN_QUAL` | V03 | 质量高于此阈值时可使用外部导航。 | ExternalNav may be used if quality is above this threshold |
| `ESRC_EXTN_THRESH` | V03 | 新息低于此阈值时可使用外部导航。 | ExternalNav may be used if innovations are below this threshold |
| `ESRC_FLOW_QUAL` | V03 | 质量高于此阈值时可使用光流。 | OpticalFlow may be used if quality is above this threshold |
| `ESRC_FLOW_THRESH` | V03 | 新息低于此阈值时可使用光流。 | OpticalFlow may be used if innovations are below this threshold |
| `ESRC_RNGFND_MAX` | V03 | 测距仪测得的距离小于此阈值时可使用光流。 | OpticalFlow may be used if rangefinder distance is below this threshold |

### applets/net_webserver.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `WEB_BIND_PORT` | V02 | Web 服务器的 TCP 端口。 | web server TCP port |
| `WEB_BLOCK_SIZE` | V02 | Web 服务器下载文件时使用的数据块大小。 | web server block size for download |
| `WEB_DEBUG` | V02 | Web 服务器调试。 | web server debugging |
| `WEB_ENABLE` | V02 | 启用 Web 服务器。 | enable web server |
| `WEB_TIMEOUT` | V02 | 非活动连接的超时时间。 | timeout for inactive connections |

### applets/param-lockdown.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `PARAM_LOCK_ENAB` | V09 | 启用参数锁定。 | Param Lockdown enable |

### applets/revert_param.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `PREV_ENABLE` | V02 | 启用参数还原功能。 | Enable parameter reversion system |
| `PREV_RC_FUNC` | V02 | 触发参数还原的 RCn_OPTION 功能编号。 | RCn_OPTION number to used to trigger parameter reversion |

### drivers/BattMon_ANX.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `BATT_ANX_CANDRV` | V04 | 指定 ANX 使用的 CAN 驱动。 | Set ANX CAN driver |
| `BATT_ANX_ENABLE` | V04 | 启用对 ANX 电池的支持。 | Enable ANX battery support |
| `BATT_ANX_INDEX` | V04 | ANX CAN 电池索引。 | ANX CAN battery index |
| `BATT_ANX_OPTIONS` | V05 | ANX CAN 电池选项。 | ANX CAN battery options |

### drivers/CircuitStatus.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `DCS1_BATT_IDX` | V12 | 接收该电路数据的电池监测器实例。1 对应 BATT，2 对应 BATT2，依此类推。相应的 BATTn_MONITOR 必须为 29（脚本）。0 表示禁用。 | Battery monitor instance to feed with this circuit. Set to 1 for BATT, 2 for BATT2 etc. The corresponding BATTn_MONITOR must be 29 (scripting). Set to 0 to disable. |
| `DCS1_CIRCUIT_ID` | V12 | 本实例使用的 CircuitStatus 消息的 circuit_id。-1 表示禁用。 | circuit_id of the CircuitStatus message to use for this instance. Set to -1 to disable. |
| `DCS_NUM_CIRCUITS` | V12 | DroneCAN CircuitStatus 电池监测器的实例数。脚本据此为各实例创建 DCSx_ 参数。 | Number of DroneCAN CircuitStatus battery monitor instances. The per-instance DCSx_ parameters are created based on this value. |

### drivers/EFI_DLA.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `EFI_DLA_ENABLE` | V02 | 启用 DLA 电喷（EFI）驱动。 | Enable EFI DLA driver |
| `EFI_DLA_LPS` | V02 | DLA 电喷系统每秒喷油时间对应的燃油量，单位为升。 | EFI DLA litres of fuel per second of injection time |

### drivers/EFI_DLA64.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `EFI_DLA64_ENABLE` | V09 | 启用 DLA64 电喷（EFI）驱动。 | Enable EFI DLA64 driver |

### drivers/EFI_HFE.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `EFI_HFE_ENABLE` | V09 | 启用 HFE 电喷（EFI）驱动。 | Enable HFE EFI driver |

### drivers/EFI_Halo6000.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `EFI_H6K_CANDRV` | V02 | Halo6000 CAN 驱动。1 对应第一个 CAN 脚本驱动，2 对应第二个。 | Halo6000 CAN driver. Use 1 for first CAN scripting driver, 2 for 2nd driver |
| `EFI_H6K_ENABLE` | V02 | 启用 Halo6000 电喷（EFI）驱动。 | Enable Halo6000 EFI driver |
| `EFI_H6K_FUELTOT` | V02 | 油箱容量，单位为升。 | The capacity of the tank in litres |
| `EFI_H6K_OPTIONS` | V08 | Halo6000 选项。 | Halo6000 options |
| `EFI_H6K_TELEM_RT` | V02 | 发送附加发电机遥测数据的频率。 | The rate that additional generator telemetry is sent |

### drivers/EFI_NMEA2k.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `EFI_2K_CANDRV` | V07 | NMEA 2000 CAN 驱动。1 对应第一个 CAN 脚本驱动，2 对应第二个。 | NMEA 2000 CAN driver. Use 1 for first CAN scripting driver, 2 for 2nd driver |
| `EFI_2K_ENABLE` | V07 | 启用 NMEA 2000 电喷（EFI）驱动。 | Enable NMEA 2000 EFI driver |
| `EFI_2K_OPTIONS` | V08 | NMEA 2000 驱动选项。 | NMEA 2000 driver options |

### drivers/EFI_SkyPower.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `EFI_SP_CANDRV` | V01 | 指定 SkyPower 电喷系统的 CAN 驱动。 | Set SkyPower EFI CAN driver |
| `EFI_SP_ENABLE` | V01 | 启用对 SkyPower 电喷（EFI）系统的支持。 | Enable SkyPower EFI support |
| `EFI_SP_LOG_RT` | V01 | 记录 SkyPower 电喷系统附加日志的频率。 | SkyPower EFI log rate. This is the rate at which extra logging of the SkyPower EFI is performed |
| `EFI_SP_MIN_RPM` | V01 | SkyPower 电喷系统的最低转速。低于此转速时，系统认为发动机已停转。 | SkyPower EFI minimum RPM. This is the RPM below which the engine is considered to be stopped |
| `EFI_SP_MODEL` | V02 | SkyPower 电喷系统的 ECU 型号。 | SkyPower EFI ECU model |
| `EFI_SP_TLM_RT` | V01 | 向地面站发送 SkyPower 电喷系统附加遥测数据的频率。 | SkyPower EFI telemetry rate. This is the rate at which extra telemetry values are sent to the GCS |
| `EFI_SP_UPDATE_HZ` | V01 | SkyPower 电喷系统的更新频率。 | SkyPower EFI update rate |

### drivers/Generator_SVFFI.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `EFI_SVF_ENABLE` | V02 | 启用对 SVFFI 发电机的支持。 | Enable SVFFI generator support |

### drivers/Hobbywing_DataLink.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `ESC_HW_ENABLE` | V02 | 启用好盈电调遥测。 | Enable Hobbywing ESC telemetry |
| `ESC_HW_OFS` | V02 | 第一个电调对应的电机编号偏移量。 | Motor number offset of first ESC |
| `ESC_HW_POLES` | V02 | 换算电气转速（eRPM）时使用的电机磁极数。 | Number of motor poles for eRPM scaling |

### drivers/INF_Inject.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `EFI_INF_ENABLE` | V02 | 启用 INF-Inject 电喷（EFI）驱动。 | Enable EFI INF-Inject driver |
| `EFI_INF_OPTIONS` | V07 | INF 电喷驱动选项。 | EFI INF driver options |

### drivers/LTE_modem.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `LTE_BAND` | V09 | 选择 LTE 频段。-1 表示保持现有设置，0 表示全部频段，其他值表示指定频段。 | This allows selection of LTE band. A value of -1 means no band setting change is made. A value of 0 sets all bands. Otherwise the specified band is set. |
| `LTE_BAUD` | V09 | LTE 调制解调器建立连接后使用的串口波特率。上电初始波特率由 LTE_IBAUD 指定。 | Baud rate for the serial port to the LTE modem when connected. Initial power on baudrate is in LTE_IBAUD |
| `LTE_ENABLE` | V09 | 启用或禁用 LTE 调制解调器驱动。 | Enable or disable the LTE modem driver |
| `LTE_MCCMNC` | V09 | 选择网络运营商。 | This allows selection of network operator |
| `LTE_OPTIONS` | V09 | LTE 调制解调器驱动选项。启用 VerboseSignalInfoGCS 时，额外发送 NAMED_VALUE_FLOAT 消息，提供详细的信号信息。 | Options to control the LTE modem driver. If VerboseSignalInfoGCS is set then additional NAMED_VALUE_FLOAT values are sent with verbose signal information |
| `LTE_PROTOCOL` | V09 | 与 LTE 调制解调器通信的协议。选择 PPP 时建立 PPP 连接，忽略 LTE_SERVER 参数，网络端口通过 NET_ 参数启用。选择 MAVLink2 时使用 LTE_SERVER 参数与单个服务器建立 TCP 或 UDP 连接。 | The protocol that we will use in communication with the LTE modem. If this is PPP then the LTE_SERVER parameters are not used and instead a PPP connection will be established and you should use the NET_ parameters to enable network ports. If this is MAVLink2 then the LTE_SERVER parameters are used to create a TCP or UDP connection to a single server. |
| `LTE_SERPORT` | V09 | LTE 调制解调器使用的串口索引，按设置为 28（脚本）的 SERIALn_ 端口计数。 | Serial port to use for the LTE modem. This is the index of the SERIALn_ ports that are set to 28 for "scripting" |
| `LTE_SERVER_IP0` | V09 | 要连接的服务器 IP 地址的第1个八位组。 | First octet of the server IP address to connect to |
| `LTE_SERVER_IP1` | V09 | 要连接的服务器 IP 地址的第2个八位组。 | Second octet of the server IP address to connect to |
| `LTE_SERVER_IP2` | V09 | 要连接的服务器 IP 地址的第3个八位组。 | Third octet of the server IP address to connect to |
| `LTE_SERVER_IP3` | V09 | 要连接的服务器 IP 地址的第4个八位组。 | Fourth octet of the server IP address to connect to |
| `LTE_SERVER_PORT` | V09 | 要连接的服务器的 IPv4 端口。 | IPv4 Port of the server to connect to |
| `LTE_TIMEOUT` | V09 | LTE 连接的超时时间，单位为秒。在这段时间内未收到数据就重置连接。设为零时禁用超时。 | Timeout in seconds for the LTE connection. If no data is received for this time, the connection will be reset. A value of zero disables the timeout |
| `LTE_TX_RATE` | V09 | 向调制解调器发送数据的最高速率，单位为字节/秒。零表示不限速。 | Maximum data transmit rate to the modem in bytes/second. Use zero for unlimited |

### drivers/TOFSense-M/TOFSense-M_CAN.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `TOFSENSE_ID1` | V02 | 第一个 TOFSENSE-M 传感器的 ID。仅有一个传感器且需接收所有 ID 时保留为 0。可用 NAssistant 软件更改传感器 ID。 | First TOFSENSE-M sensor ID. Leave this at 0 to accept all IDs and if only one sensor is present. You can change ID of sensor from NAssistant Software |
| `TOFSENSE_INST1` | V02 | 第一个 TOFSENSE-M 传感器的后端实例。设为 1 时，根据 TOFSENSE_PRX 选择 PRX_ 或 RNG_ 参数中的第一个后端。 | First TOFSENSE-M sensors backend Instance. Setting this to 1 will pick the first backend from PRX_ or RNG_ Parameters (Depending on TOFSENSE_PRX) |
| `TOFSENSE_MODE` | V02 | TOFSENSE-M 工作模式。0 表示 8x8，1 表示 4x4。 | TOFSENSE-M mode to be used. 0 for 8x8 mode. 1 for 4x4 mode |
| `TOFSENSE_NO` | V02 | 已连接的 TOFSENSE-M CAN 传感器数量。 | Number of TOFSENSE-M CAN sensors connected |
| `TOFSENSE_PRX` | V02 | 0 表示用作一维测距仪，发送所有距离中的最小值，通常用于测高。1 表示用作三维接近传感器，例如用于避障。 | Set 0 if sensor is to be used as a 1-D rangefinder (minimum of all distances will be sent, typically used for height detection). Set 1 if it should be used as a 3-D proximity device (Eg. Obstacle Avoidance) |

### drivers/TOFSense-M/TOFSense-M_Serial.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `TOFSENSE_S1_BR` | V02 | 串口波特率。传感器的波特率可在 Nassistant 软件中更改。 | Serial Port baud rate. Sensor baud rate can be changed from Nassistant software |
| `TOFSENSE_S1_PRX` | V02 | 0 表示用作一维测距仪，发送所有距离中的最小值，通常用于测高。1 表示用作三维接近传感器，例如用于避障。 | Set 0 if sensor is to be used as a 1-D rangefinder (minimum of all distances will be sent, typically used for height detection). Set 1 if it should be used as a 3-D proximity device (Eg. Obstacle Avoidance) |
| `TOFSENSE_S1_SP` | V02 | 传感器所接的 UART 实例。1 对应第一个 SERIALx_PROTOCOL = 28 的端口。 | UART instance sensor is connected to. Set 1 if sensor is connected to the port with fist SERIALx_PROTOCOL = 28. |

### drivers/torqeedo-torqlink.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `TRQL_DEBUG` | V09 | Torqeedo TorqLink 调试级别。 | Torqeedo TorqLink Debug Level |
| `TRQL_ENABLE` | V09 | 启用 Torqeedo TorqLink。 | Torqeedo TorqLink Enable |

英文原文归 ArduPilot 及其贡献者所有。原文与本对照表按 GPL-3.0-or-later 提供。
