# ArduPilot Lua 脚本参数中英对照

按参数原键或脚本名搜索，再用版本栏的编号核对机型和版本。模拟器版本后列出构建提交的前八位。范围两端均包含。

本表只解释所列上游脚本的文档。固件版本不能证明设备加载了哪个脚本，用户脚本也能声明同名参数。请同时核对脚本来源和版本。实例参数是否出现还取决于脚本配置。本表不参与设备参数匹配或写入。

标注“仅文档勘误”的条目用于解释固定版本的原文差异，不加入参数页的中文检索。原文与实现不一致时，参数页保留英文。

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
- **V13** 正式版 Copter、Plane（4.4.4、4.5.0–4.5.7、4.6.0–4.6.3、4.7.0–4.7.3）。正式版 Rover（4.4.0、4.5.0–4.5.7、4.6.0–4.6.3、4.7.0–4.7.3）。正式版 Sub（4.5.1、4.5.3、4.7.0–4.7.3）。正式版 Tracker（4.5.0–4.5.7、4.6.0–4.6.3、4.7.0–4.7.3）。模拟器 Copter、Plane、Rover（4.7.3@7881f752、4.8.0@373b86e8、4.8.0@fe7540b4）。
- **V14** 正式版 Copter、Plane、Rover、Tracker（4.6.3、4.7.0–4.7.3）。正式版 Sub（4.7.0–4.7.3）。模拟器 Copter、Plane、Rover（4.7.3@7881f752、4.8.0@373b86e8、4.8.0@fe7540b4）。
- **V15** 正式版 Copter、Plane（4.4.0–4.4.3）。
- **V16** 正式版 Copter、Plane、Rover、Tracker（4.5.0–4.5.7、4.6.0–4.6.3）。正式版 Sub（4.5.1、4.5.3）。
- **V17** 正式版 Copter、Plane、Rover、Sub、Tracker（4.7.0–4.7.3）。模拟器 Copter、Plane、Rover（4.7.3@7881f752）。
- **V18** 正式版 Copter、Plane、Rover、Tracker（4.6.3）。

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
| `RK9_SCRPORT` | V09 | **仅文档勘误** RockBLOCK 传输 HL2 消息使用的脚本串口索引。脚本在协议号为 43 的 SCR_SDEV 端口中查找，原文所列协议号 2 与实现不符。 | Scripting Serial port number to which the Rockblock is connected for HL2 messages This is the index of the SCR_SDEV ports that are set to 2 for "MavlinkHL" |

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
| `WEB_SENDFILE_MIN` | V02 | **仅文档勘误** 文件下载使用 sendfile 加速的最小字节数。脚本要求阈值大于 0，且文件大小达到或超过阈值。原文未说明等于阈值也符合条件。若 sendfile 未成功，仍使用常规传输。 | sendfile is an offloading mechanism for faster file download. If this is non-zero and the file is larger than this size then sendfile will be used for file download |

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
| `EFI_HFE_CANDRV` | V09 | HFE 电喷驱动的CAN 驱动编号。原文写作 HFI，对应的脚本和参数前缀均为 HFE。 | HFI EFI CAN driver |
| `EFI_HFE_ECU_IDX` | V09 | HFE 电喷驱动的CAN 总线上的 ECU 索引，0 表示自动识别。原文写作 HFI，对应的脚本和参数前缀均为 HFE。 | HFI EFI ECU index, 0 for automatic |
| `EFI_HFE_FUEL_DTY` | V09 | HFE 电喷驱动的燃油密度，单位为克每升。原文写作 HFI，对应的脚本和参数前缀均为 HFE。 | HFI EFI fuel density in gram per litre |
| `EFI_HFE_OPTIONS` | V17 | HFE 电喷驱动的选项，包括 CAN 日志记录。原文写作 HFI，对应的脚本和参数前缀均为 HFE。 | HFI EFI options |
| `EFI_HFE_RATE_HZ` | V09 | HFE 电喷驱动的脚本更新频率，单位为赫兹。原文写作 HFI，对应的脚本和参数前缀均为 HFE。 | HFI EFI Update rate |

### drivers/EFI_Halo6000.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `EFI_H6K_CANDRV` | V02 | Halo6000 CAN 驱动。1 对应第一个 CAN 脚本驱动，2 对应第二个。 | Halo6000 CAN driver. Use 1 for first CAN scripting driver, 2 for 2nd driver |
| `EFI_H6K_ENABLE` | V02 | 启用 Halo6000 电喷（EFI）驱动。 | Enable Halo6000 EFI driver |
| `EFI_H6K_FUELTOT` | V02 | 油箱容量，单位为升。 | The capacity of the tank in litres |
| `EFI_H6K_OPTIONS` | V08 | Halo6000 选项。 | Halo6000 options |
| `EFI_H6K_TELEM_RT` | V02 | 发送附加发电机遥测数据的频率。 | The rate that additional generator telemetry is sent |
| `EFI_H6K_START_FN` | V02 | 发电机启停对应的遥控辅助功能编号。零表示禁用启动功能。 | The RC auxilliary function number for start/stop of the generator. Zero to disable start function |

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
| `EFI_SP_GEN_FN` | V01 | SkyPower 电喷系统的发电机控制功能。此 RCn_OPTION 值用于识别控制发电机启停的遥控通道。 | SkyPower EFI generator control function. This is the RCn_OPTION value to use to find the R/C channel used for controlling generator start/stop |
| `EFI_SP_START_FN` | V01 | SkyPower 电喷系统的启动功能。此 RCn_OPTION 值用于识别控制发动机启动的遥控通道。 | SkyPower EFI start function. This is the RCn_OPTION value to use to find the R/C channel used for controlling engine start |
| `EFI_SP_THR_RATE` | V01 | SkyPower 电喷系统向发动机发送油门更新的频率。 | SkyPower EFI throttle rate. This sets rate at which throttle updates are sent to the engine |

### drivers/Generator_SVFFI.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `EFI_SVF_ENABLE` | V02 | 启用对 SVFFI 发电机的支持。 | Enable SVFFI generator support |
| `EFI_SVF_ARMCHECK` | V02 | 解锁前是否检查发电机的解锁状态。 | Check for Generator ARM state before arming |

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
| `EFI_INF_IGN_AUX` | V07 | INF 电喷系统的油门点火辅助功能。 | EFI INF throttle ignition aux function |
| `EFI_INF_THR_HZ` | V07 | INF 电喷系统的油门输出频率。 | EFI INF throttle output rate |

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
| `LTE_IBAUD` | V09 | **仅文档勘误** LTE 调制解调器上电时串口使用的初始波特率。原文提到的 AT+IREX 并非此脚本通用的波特率设置命令，实际处理取决于调制解调器型号。 | This is the initial baud rate on power on for the modem. This is set in the modem with the AT+IREX=baud command |
| `LTE_SCRPORT` | V09 | **仅文档勘误** LTE 调制解调器使用的脚本串口索引。脚本在与 LTE_PROTOCOL 匹配的 SCR_SDEV 端口中查找，原文仅描述了 MAVLink2 的情形。 | Scripting Serial port to use for the LTE modem. This is the index of the SCR_SDEV ports that are set to 2 for "MAVLink2" |

### drivers/TOFSense-M/TOFSense-M_CAN.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `TOFSENSE_ID1` | V02 | 第一个 TOFSENSE-M 传感器的 ID。仅有一个传感器且需接收所有 ID 时保留为 0。可用 NAssistant 软件更改传感器 ID。 | First TOFSENSE-M sensor ID. Leave this at 0 to accept all IDs and if only one sensor is present. You can change ID of sensor from NAssistant Software |
| `TOFSENSE_INST1` | V02 | 第一个 TOFSENSE-M 传感器的后端实例。设为 1 时，根据 TOFSENSE_PRX 选择 PRX_ 或 RNG_ 参数中的第一个后端。 | First TOFSENSE-M sensors backend Instance. Setting this to 1 will pick the first backend from PRX_ or RNG_ Parameters (Depending on TOFSENSE_PRX) |
| `TOFSENSE_MODE` | V02 | TOFSENSE-M 工作模式。0 表示 8x8，1 表示 4x4。 | TOFSENSE-M mode to be used. 0 for 8x8 mode. 1 for 4x4 mode |
| `TOFSENSE_NO` | V02 | 已连接的 TOFSENSE-M CAN 传感器数量。 | Number of TOFSENSE-M CAN sensors connected |
| `TOFSENSE_PRX` | V02 | 0 表示用作一维测距仪，发送所有距离中的最小值，通常用于测高。1 表示用作三维接近传感器，例如用于避障。 | Set 0 if sensor is to be used as a 1-D rangefinder (minimum of all distances will be sent, typically used for height detection). Set 1 if it should be used as a 3-D proximity device (Eg. Obstacle Avoidance) |
| `TOFSENSE_ID2` | V02 | **仅文档勘误** 原文描述 TOFSENSE-M 第二个传感器 ID。脚本将 ID2 和 ID3 依次绑定到第二个后端的同一字段，后者覆盖前者。因此该字段不再引用此参数。 | Second TOFSENSE-M sensor ID. This cannot be 0. You can change ID of sensor from NAssistant Software |
| `TOFSENSE_ID3` | V02 | **仅文档勘误** 原文描述 TOFSENSE-M 第三个传感器 ID。脚本将 ID2 和 ID3 依次绑定到第二个后端的同一字段，后者覆盖前者。因此不能据此认定第三个后端独立使用此参数。 | Third TOFSENSE-M sensor ID. This cannot be 0. You can change ID of sensor from NAssistant Software |
| `TOFSENSE_INST2` | V02 | **仅文档勘误** 原文描述 TOFSENSE-M 第二个传感器的后端实例。脚本将 INST2 和 INST3 依次绑定到第二个后端的同一字段，后者覆盖前者。因此该字段不再引用此参数。 | Second TOFSENSE-M sensors backend Instance. Setting this to 2 will pick the second backend from PRX_ or RNG_ Parameters (Depending on TOFSENSE_PRX) |
| `TOFSENSE_INST3` | V02 | **仅文档勘误** 原文描述 TOFSENSE-M 第三个传感器的后端实例。脚本将 INST2 和 INST3 依次绑定到第二个后端的同一字段，后者覆盖前者。因此不能据此认定第三个后端独立使用此参数。 | Third TOFSENSE-M sensors backend Instance. Setting this to 3 will pick the second backend from PRX_ or RNG_ Parameters (Depending on TOFSENSE_PRX) |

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

### applets/Aerobatics/FixedWing/plane_aerobatics.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `AEROM_ALT_ABORT` | V02 | 单个特技动作或一组动作相对起始高度允许损失的最大高度。 | Maximum allowable loss in altitude during a trick or sequence from its starting altitude. |
| `AEROM_ANG_ACCEL` | V02 | 特技动作中的最大角加速度。 | Maximum angular acceleration in maneuvers |
| `AEROM_ANG_TC` | V02 | 平滑期望横滚角的滤波时间。 | This is the time over which we filter the desired roll to smooth it |
| `AEROM_BOX_WIDTH` | V02 | 特技飞行区域的长度。 | Length of aerobatic "box" |
| `AEROM_DEBUG` | V02 | 是否输出额外的航迹调试信息。 | This controls the printing of extra debug information on paths |
| `AEROM_ENTRY_RATE` | V02 | 通过横滚进入新姿态的快慢。 | This controls how rapidly we roll into a new orientation |
| `AEROM_ERR_COR_D` | V02 | 偏离预定航迹后的回归速度。 | This controls how rapidly we correct back onto the desired path |
| `AEROM_ERR_COR_P` | V02 | 偏离预定航迹后的回归速度。 | This controls how rapidly we correct back onto the desired path |
| `AEROM_KE_RUDD` | V02 | 按特技飞行速度维持刀锋飞行时通常使用的方向舵量百分比。 | Percent of rudder normally uses to sustain knife-edge at trick speed |
| `AEROM_KE_RUDD_LK` | V02 | 根据坡度角计算方向舵修正量时沿航迹向前预看的时间。 | Time to look ahead in the path to calculate rudder correction for bank angle |
| `AEROM_LKAHD` | V02 | 计算航迹变化率时沿航迹向前预看的时间。 | This is how much time to look ahead in the path for calculating path rates |
| `AEROM_MIS_ANGLE` | V02 | 非零时表示假定的任务方向，零表示采用航点方向角。 | When set to a non-zero value, this is the assumed direction of the mission. Otherwise the waypoint angle is used |
| `AEROM_OPTIONS` | V02 | 特技飞行选项。 | Options to control aerobatic behavior |
| `AEROM_PATH_SCALE` | V02 | 航迹和特技飞行区域的缩放系数。0.5 表示动作中的距离减半，半径不变。 | Scale factor for Path/Box size. 0.5 would half the distances in maneuvers. Radii are unaffected. |
| `AEROM_ROL_COR_TC` | V02 | 修正横滚误差的时间常数。数值越小，修正越快。 | This is the time constant for correcting roll errors. A smaller value leads to faster roll corrections |
| `AEROM_SPD_I` | V02 | 为补偿速度误差而增加油门的快慢。 | This controls how rapidly the throttle is raised to compensate for a speed error |
| `AEROM_SPD_P` | V02 | 为补偿速度误差而增加油门的快慢。 | This controls how rapidly the throttle is raised to compensate for a speed error |
| `AEROM_STALL_PIT` | V02 | 进入失速转弯最后阶段的俯仰角阈值。 | Pitch threashold for moving to final stage of stall turn |
| `AEROM_STALL_THR` | V02 | 失速转弯时油门减小到的数值。 | Amount of throttle to reduce to for a stall turn |
| `AEROM_THR_BOOST` | V02 | 在动作序列中标记为需要增加油门的环节所用的额外油门量。 | This is the extra throttle added in schedule elements marked as needing a throttle boost |
| `AEROM_THR_MIN` | V02 | 特技动作中使用的最低油门。 | Lowest throttle used during maneuvers |
| `AEROM_THR_PIT_FF` | V02 | 随俯仰角增加的额外油门量。该值对应 90 度，实际增量与俯仰角成正比。 | This controls how much extra throttle to add based on pitch ange. The value is for 90 degrees and is applied in proportion to pitch |
| `AEROM_TIME_COR_P` | V02 | 修正航迹位置误差的时间常数。 | This is the time constant for correcting path position errors |
| `AEROM_TS_I` | V02 | 两架飞机恢复时间同步的快慢。 | This controls how rapidly two aircraft are brought back into time sync |
| `AEROM_TS_P` | V02 | 两架飞机恢复时间同步的快慢。 | This controls how rapidly two aircraft are brought back into time sync |
| `AEROM_TS_RATE` | V02 | 飞机间时间同步数据的发送频率。 | This sets the rate we send data for time sync between aircraft |
| `AEROM_TS_SPDMAX` | V02 | 飞机间时间同步允许的最大速度调整量。 | This sets the maximum speed adjustment for time sync between aircraft |
| `AEROM_YAW_ACCEL` | V02 | 最大偏航角加速度。 | This is maximum yaw acceleration to use |
| `TRIK_ACT_FN` | V02 | 用于中止、播报或执行特技动作的遥控通道 _OPTION 功能编号。 | Setting an RC channel's _OPTION to this value will use it for trick action (abort,announce,execute) |
| `TRIK_COUNT` | V02 | 特技选择遥控通道在整个行程范围内可选的特技动作数量。 | Number of tricks which can be selected over the range of the trik selection RC channel |
| `TRIK_ENABLE` | V02 | 是否启用开关选择特技动作的功能。启用前隐藏 TRIK 参数。 | Enables Tricks on Switch. TRIK params hidden until enabled |
| `TRIK_SEL_FN` | V02 | 用于选择特技动作的遥控通道 _OPTION 功能编号。 | Setting an RC channel's _OPTION to this value will use it for trick selection |

### applets/UniversalAutoLand.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `ALAND_ENABLE` | V09 | 是否启用自动着陆脚本功能。 | enable Auto land script action |
| `ALAND_WP_ALT` | V09 | 脚本创建的最后进近航点的高度。 | Altitude of final approach waypoint created by script |
| `ALAND_WP_DIST` | V09 | 着陆点（HOME）到脚本创建的最后进近航点的距离。该航点位于初始起飞方向的反方向。 | Distance from landing point (HOME) to final approach waypoint created by script in the opposite direction of initial takeoff |

### applets/VTOL-quicktune.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `QUIK_AUTO_FILTER` | V01 | 启用后，脚本根据 INS_GYRO_FILTER 自动设置 PID 滤波器。 | When enabled the PID filter settings are automatically set based on INS_GYRO_FILTER |
| `QUIK_AUTO_SAVE` | V01 | 调参完成到自动保存之间的秒数，适用于使用两段开关的快速调参。 | Number of seconds after completion of tune to auto-save. This is useful when using a 2 position switch for quicktune |
| `QUIK_AXES` | V01 | 参与调参的轴。 | axes to tune |
| `QUIK_DOUBLE_TIME` | V01 | 调参参数增至两倍所需的时间。时间越长，调参越慢。 | Time to double a tuning parameter. Raise this for a slower tune. |
| `QUIK_ENABLE` | V01 | 是否启用快速调参。 | Enable quicktune system |
| `QUIK_GAIN_MARGIN` | V01 | 检测到振荡后的增益降低幅度。数值越大，调参结果越保守。 | Reduction in gain after oscillation detected. Raise this number to get a more conservative tune |
| `QUIK_OSC_SMAX` | V01 | 振荡检测阈值。阈值越低，调参结果越保守。 | Threshold for oscillation detection. A lower value will lead to a more conservative tune. |
| `QUIK_RC_FUNC` | V01 | 控制调参停止、启动和保存的 RCn_OPTION 功能编号。 | RCn_OPTION number to use to control tuning stop/start/save |
| `QUIK_RP_PI_RATIO` | V01 | 横滚和俯仰的 P 增益与 I 增益之比。比值越大，I 增益越低。 | Ratio between P and I gains for roll and pitch. Raise this to get a lower I gain |
| `QUIK_YAW_D_MAX` | V01 | 偏航 D 增益上限。 | Maximum value for yaw D gain |
| `QUIK_YAW_P_MAX` | V01 | 偏航 P 增益上限。 | Maximum value for yaw P gain |
| `QUIK_Y_PI_RATIO` | V01 | 偏航 P 增益与 I 增益之比。比值越大，I 增益越低。 | Ratio between P and I gains for yaw. Raise this to get a lower I gain |

### applets/copter-deadreckon-home.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `DR_ENABLE` | V01 | 是否启用航位推算。 | Deadreckoning Enable |
| `DR_ENABLE_DIST` | V01 | 启用航位推算的距返航点的距离阈值，单位为米。超过该距离时启用。 | Distance from home (in meters) beyond which the dead reckoning will be enabled |
| `DR_FLY_ALT_MIN` | V01 | 航位推算期间 Copter 相对返航点的最低飞行高度，单位为米。 | Copter will fly at at least this altitude (in meters) above home during deadreckoning |
| `DR_FLY_ANGLE` | V01 | 航位推算期间的倾斜角，单位为度。 | lean angle (in degrees) during deadreckoning |
| `DR_FLY_TIMEOUT` | V01 | 航位推算持续指定秒数后，Copter 尝试切换到 NEXT_MODE。切换失败时保持 Guided_NoGPS 模式。0 表示禁用超时。 | Copter will attempt to switch to NEXT_MODE after this many seconds of deadreckoning.  If it cannot switch modes it will continue in Guided_NoGPS.  Set to 0 to disable timeout |
| `DR_GPS_SACC_MAX` | V01 | GPS 速度精度指标的上限，默认值为 0.8。超过上限时开始按航位推算返航。上限越低，GPS 质量尚好时也可能触发。上限越高，触发前允许的 GPS 质量越差。0 表示不使用此指标。 | GPS speed accuracy maximum, above which deadreckoning home will begin (default is 0.8).  Lower values trigger with good GPS quality, higher values will allow poorer GPS before triggering. Set to 0 to disable use of GPS speed accuracy |
| `DR_GPS_SAT_MIN` | V01 | GPS 卫星数下限，默认值为 6。低于下限时开始按航位推算返航。下限越高，GPS 质量尚好时也可能触发。下限越低，触发时的 GPS 质量越差。0 表示不使用卫星数。 | GPS satellite count threshold below which deadreckoning home will begin (default is 6).  Higher values trigger with good GPS quality, Lower values trigger with worse GPS quality. Set to 0 to disable use of GPS satellite count |
| `DR_GPS_TRIGG_SEC` | V01 | 触发航位推算前 GPS 检查必须连续失败的秒数。 | GPS checks must fail for this many seconds before dead reckoning will be triggered |
| `DR_NEXT_MODE` | V01 | GPS 恢复或 DR_FLY_TIMEOUT 到期后 Copter 切换到的模式。默认为 6/RTL，-1 表示恢复到触发航位推算前的模式。 | Copter switch to this mode after GPS recovers or DR_FLY_TIMEOUT has elapsed.  Default is 6/RTL.  Set to -1 to return to mode used before deadreckoning was triggered |

### applets/copter_terrain_brake.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `TERR_BRK_ALT` | V07 | 地形制动的离地高度阈值。处于 LOITER 模式且离地高度低于此值时，切换到 BRAKE 模式。 | terrain brake altitude. The altitude above the ground below which BRAKE mode will be engaged if in LOITER mode. |
| `TERR_BRK_ENABLE` | V07 | 是否启用地形制动。 | terrain brake enable |
| `TERR_BRK_HDIST` | V07 | 自动地形制动的返航点距离阈值。处于返航点周围此距离以内时，脚本不触发制动。 | terrain brake home distance. The distance from home where the auto BRAKE will be enabled. When within this distance of home the script will not activate |

### applets/quadplane_terrain_avoid.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `TA_ACT_FN` | V14 | 地形避让开关对应的遥控通道 _OPTION 功能编号。 | Setting an RC channel's _OPTION to this value will use it for Terrain Avoidance enable/disable |
| `TA_ALT_MAX` | V14 | 地形避让期间允许飞行器爬升到的高度上限，用于防止持续失控爬升。 | This is a limit on how high the terrain avoidane will take the vehicle. It acts a failsafe to prevent vertical flyaways. |
| `TA_CMTC_ENABLE` | V14 | 地形避让期间是否启用“无法完成爬升”（Can't Make That Climb）功能。 | Whether to enable Can't Make That Climb while running Terrain Avoidance |
| `TA_CMTC_RAD` | V14 | 盘旋爬升时使用的半径。未设置或小于等于 0 时使用 WP_LOITER_RAD。 | Use this radius for the loiter when trying to gain altitude. If not set or &lt;=0 use WP_LOITER_RAD |
| `TA_GSP_AIRBRAKE` | V14 | 触发空中制动以降低地速的空速与地速差值阈值。-1 表示禁用。 | This is the limit for triggering airbrake to slow groundspeed as a difference between the airspeed and groundspeed. -1 for disabled. |
| `TA_GSP_MAX` | V14 | 地形避让期间的地速上限，用于保证传感器读数可靠。-1 表示禁用。 | This is a limit on how fast in groundspeeed terrain avoidance will take the vehicle. This is to allow for reliable sensor readings. -1 for disabled. |
| `TA_HOME_DIST` | V14 | 距返航点小于此距离时不执行地形避让。 | Terrain avoidance will not be applied if the vehicle is less than this distance from home |
| `TA_PTCH_DWN_MIN` | V14 | 下方测距值低于此阈值时，开始抬头爬升。 | If the downward distance is less than this value then start Pitching up to gain altitude. |
| `TA_PTCH_FWD_MIN` | V14 | 前方测距值低于此阈值时，开始抬头爬升。 | If the farwardward distance is less than this value then start Pitching up to gain altitude. |
| `TA_PTCH_GSP_MIN` | V14 | 允许使用俯仰方式爬升的最低地速。此处按地速判定，与空速无关。 | Minimum Groundspeed (not airspeed) to be flying for Pitching to be used. |
| `TA_PTCH_TIMEOUT` | V14 | 开始抬头爬升前，下方或前方距离达到阈值的持续时间必须超过此秒数。 | Minimum down or forward distance must be triggered for more than this many seconds to start Pitching |
| `TA_QUAD_DWN_MIN` | V14 | 下方测距值低于此阈值时，开始以多旋翼方式爬升。 | If the downward distance is less than this value then start Quading up to gain altitude. |
| `TA_QUAD_FWD_MIN` | V14 | 前方测距值低于此阈值时，开始以多旋翼方式爬升。 | If the farwardward distance is less than this value then start Quading up to gain altitude. |
| `TA_UPDATE_RATE` | V14 | 地形避让的处理频率。 | Avoidance processing rate |

### applets/rover-quicktune.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `RTUN_AUTO_FILTER` | V01 | 启用后，脚本根据 INS_GYRO_FILTER 自动设置 PID 滤波器。 | When enabled the PID filter settings are automatically set based on INS_GYRO_FILTER |
| `RTUN_AUTO_SAVE` | V01 | 调参完成到自动保存之间的秒数，适用于使用两段开关的快速调参。 | Number of seconds after completion of tune to auto-save. This is useful when using a 2 position switch for quicktune |
| `RTUN_AXES` | V01 | 参与调参的轴。 | axes to tune |
| `RTUN_DOUBLE_TIME` | V15 | 调参参数增至两倍所需的时间。时间越长，调参越慢。 | Time to double a tuning parameter. Raise this for a slower tune. |
| `RTUN_ENABLE` | V01 | 是否启用快速调参。 | Enable quicktune system |
| `RTUN_FF_GAINMARG` | V15 | 根据实测输出和响应确定的转向角速度前馈（FF）增益削减量。数值越大，调参结果越保守。 | Reduction in Steering Turn Rate FF gain from measured outputs and response. Raise this number to get a more conservative tune |
| `RTUN_OSC_SMAX` | V15 | 振荡检测阈值。阈值越低，调参结果越保守。 | Threshold for oscillation detection. A lower value will lead to a more conservative tune. |
| `RTUN_PD_GAINMARG` | V15 | 检测到振荡后 P 和 D 增益的降低幅度。数值越大，调参结果越保守。 | Reduction in P and D gain after oscillation detected. Raise this number to get a more conservative tune |
| `RTUN_PI_RATIO` | V15 | P 增益与 I 增益之比。比值越大，I 增益越低。0 表示禁用。 | Ratio between P and I gains. Raise this to get a lower I gain, 0 to disable |
| `RTUN_RC_FUNC` | V01 | 控制调参停止、启动和保存的 RCn_OPTION 功能编号。 | RCn_OPTION number to use to control tuning stop/start/save |
| `RTUN_SPD_D_MAX` | V15 | 速度 D 增益上限。 | Maximum value for speed D gain |
| `RTUN_SPD_FFRATIO` | V13 | 实测响应与 CRUISE_THROTTLE 值之间的比率。比率越大，得到的 CRUISE_THROTTLE 值越高。 | Ratio between measured response and CRUISE_THROTTLE value. Raise this to get a higher CRUISE_THROTTLE value |
| `RTUN_SPD_I_RATIO` | V13 | 速度前馈（FF）增益与 I 增益之间的比率。比率越大，得到的 I 增益越高。0 表示保持 I 增益不变。 | Ratio between speed FF and I gain. Raise this to get a higher I gain, 0 to leave I unchanged |
| `RTUN_SPD_P_MAX` | V15 | 速度 P 增益上限。 | Maximum value for speed P gain |
| `RTUN_SPD_P_RATIO` | V13 | 速度前馈（FF）增益与 P 增益之间的比率。比率越大，得到的 P 增益越高。0 表示保持 P 增益不变。 | Ratio between speed FF and P gain. Raise this to get a higher P gain, 0 to leave P unchanged |
| `RTUN_SPEED_MIN` | V07 | 开始调参所需的最低速度，单位为 m/s。 | The mimimum speed in m/s required for tuning to start |
| `RTUN_STR_FFRATIO` | V13 | 实测响应与前馈（FF）增益之间的比率。比率越大，得到的前馈增益越高。 | Ratio between measured response and FF gain. Raise this to get a higher FF gain |
| `RTUN_STR_I_RATIO` | V13 | 转向前馈（FF）增益与 I 增益之间的比率。比率越大，得到的 I 增益越高。0 表示保持 I 增益不变。 | Ratio between steering FF and I gains. Raise this to get a higher I gain, 0 to leave I unchanged |
| `RTUN_STR_P_RATIO` | V13 | 转向前馈（FF）增益与 P 增益之间的比率。比率越大，得到的 P 增益越高。0 表示保持 P 增益不变。 | Ratio between steering FF and P gains. Raise this to get a higher P gain, 0 to leave P unchanged |

### applets/video-stream-information.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `VID1_BITRATE` | V07 | 视频流比特率。 | Video stream bitrate |
| `VID1_CAMMODEL` | V07 | 视频流所用的摄像头型号。 | Video stream camera model |
| `VID1_ENCODING` | V07 | 视频流编码格式。 | Video stream encoding |
| `VID1_FLAG` | V07 | 视频流标志位。 | Video stream flags |
| `VID1_FRAME_RATE` | V07 | 视频流帧率。 | Video stream frame rate |
| `VID1_HFOV` | V07 | 视频流的水平视场角。 | Video stream horizontal FOV |
| `VID1_HRES` | V07 | 视频流的水平分辨率。 | Video stream horizontal resolution |
| `VID1_ID` | V07 | 视频流标识符。 | Video stream id |
| `VID1_IPADDR0` | V07 | 视频流 IPv4 地址的第一段。 | Video stream IP Address first octet |
| `VID1_IPADDR1` | V07 | 视频流 IPv4 地址的第二段。 | Video stream IP Address second octet |
| `VID1_IPADDR2` | V07 | 视频流 IPv4 地址的第三段。 | Video stream IP Address third octet |
| `VID1_IPADDR3` | V07 | 视频流 IPv4 地址的第四段。 | Video stream IP Address fourth octet |
| `VID1_IPPORT` | V07 | 视频流的网络端口号。 | Video stream IP Address Port |
| `VID1_TYPE` | V07 | 视频流类型。 | Video stream type |
| `VID1_VRES` | V07 | 视频流的垂直分辨率。 | Video stream vertical resolution |

### applets/x-quad-cg-allocation.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `CGA_RATIO` | V07 | 稳定悬停时前后电机输出的比值。正值表示重心在前后电机中点之前，前电机出力更大。 | The ratio between the front and back motor outputs during steady-state hover. Positive when the CoG is in front of the motors midpoint (front motors work harder). |

### drivers/UltraMotion.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `UM_CANDRV` | V07 | 指定 CAN 驱动。 | Set CAN driver |
| `UM_OPTIONS` | V07 | 可选设置。 | Optional settings |
| `UM_RATE_HZ` | V07 | UltraMotion 舵机的更新频率。 | Update rate for UltraMotion servos |
| `UM_SERVO_MASK` | V07 | UltraMotion 舵机掩码。 | Mask of UltraMotion servos |

### applets/arming-checks.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `ARM_C_RTL_ALT` | V18 | **仅文档勘误** Copter 返航高度检查。此版脚本把 RTL_ALT 读入同名变量，检查函数却引用 RTL_ALTITUDE，因此不能据此认定脚本已核对原文所述的高度上限。检查未通过时，严重级别 0 至 3 会阻止解锁。-1 表示此项检查已禁用。 | RTL_ALT should be &lt; 120m (400ft). 3 or less to prevent arming. -1 to disable. |
| `ARM_ESTOP` | V14 | 检查电机是否处于紧急停止状态。处于该状态时，此项检查不通过。检查未通过时，严重级别 0 至 3 会阻止解锁。-1 表示此项检查已禁用。 | Emergency Stop disables arming. 3 or less to prevent arming. -1 to disable. |
| `ARM_FENCE` | V14 | 围栏已加载，但未启用任何围栏。检查未通过时，严重级别 0 至 3 会阻止解锁。-1 表示此项检查已禁用。 | Fences loaded but no fence enabled. 3 or less to prevent arming. -1 to disable. |
| `ARM_P_AIRSPEED` | V14 | **仅文档勘误** Plane 空速顺序检查。脚本依次比较失速空速（已设置且大于零时）、最小空速、巡航空速和最大空速。与原文的严格小于不同，脚本允许相邻两项相等。检查未通过时，严重级别 0 至 3 会阻止解锁。-1 表示此项检查已禁用。 | Validate that AIRSPEED_STALL(if set) &lt; MIN &lt; CRUISE &lt; MAX d. 3 or less to prevent arming. -1 to disable. |
| `ARM_P_QRTL_ALT` | V14 | **仅文档勘误** QuadPlane 垂直返航高度检查。脚本在 Q_ENABLE 为 1 时检查 Q_RTL_ALT 是否超过 ARM_V_ALT_LEGAL。原文中的 120 米是默认上限。检查未通过时，严重级别 0 至 3 会阻止解锁。-1 表示此项检查已禁用。 | Q_RTL_ALT should be &lt; 120m (400ft). 3 or less to prevent arming. -1 to disable. |
| `ARM_P_Q_FS_LAND` | V14 | QuadPlane 失效保护着陆提示的严重级别。脚本根据 Q_OPTIONS 判断是否显示提示，此参数本身不选择失效保护动作。检查未通过时，严重级别 0 至 3 会阻止解锁。-1 表示此项检查已禁用。 | Notify the user that on failsafe a QuadPlan will land. 3 or less to prevent arming. -1 to disable. |
| `ARM_P_Q_FS_RTL` | V14 | QuadPlane 失效保护垂直返航（QRTL）提示的严重级别。脚本根据 Q_OPTIONS 判断是否显示提示，此参数本身不选择失效保护动作。检查未通过时，严重级别 0 至 3 会阻止解锁。-1 表示此项检查已禁用。 | Notify the user that on failsafe a QuadPlan will QRTL. 3 or less to prevent arming. -1 to disable. |
| `ARM_P_RTL_ALT` | V14 | **仅文档勘误** Plane 返航高度检查。脚本读取 RTL_ALTITUDE，原文误写为 RTL_ALTITITUDE。高度超过 ARM_V_ALT_LEGAL 时检查不通过，原文中的 120 米是默认上限。检查未通过时，严重级别 0 至 3 会阻止解锁。-1 表示此项检查已禁用。 | RTL_ALTITITUDE should be &lt; 120m (400ft). 3 or less to prevent arming. -1 to disable. |
| `ARM_P_SCALING` | V14 | 检查 SCALING_SPEED 与 AIRSPEED_CRUISE 的偏差是否在巡航空速的 20% 以内。SCALING_SPEED 变化后，飞行器可能需要重新调参。检查未通过时，严重级别 0 至 3 会阻止解锁。-1 表示此项检查已禁用。 | Validate that SCALING_SPEED is within 20% of AIRSPEED_CRUISE. If SCALING_SPEED changes the vehicle may need to be retuned. 3 or less to prevent arming. -1 to disable. |
| `ARM_P_STALL` | V14 | **仅文档勘误** Plane 最小空速与失速空速的关系检查。原文要求最小空速至少高出 25%，但此版脚本在失速空速为正且最小空速高出超过 25% 时判为不通过。原文与实现的判断方向不同。检查未通过时，严重级别 0 至 3 会阻止解锁。-1 表示此项检查已禁用。 | Validate that AIRSPEED_MIN is at least 25% above AIRSPEED_STALL(if set). 3 or less to prevent arming. -1 to disable. |
| `ARM_RALLY` | V14 | 集结点到返航点的距离超过 RALLY_LIMIT_KM 指定的公里数。检查未通过时，严重级别 0 至 3 会阻止解锁。-1 表示此项检查已禁用。 | Rally Point more than RALLY_LIMIT_KM kilometers away. 3 or less to prevent arming. -1 to disable. |
| `ARM_RTL_CLIMB` | V14 | **仅文档勘误** 检查返航最小爬升高度。脚本在取得该参数时与 ARM_V_ALT_LEGAL 比较，超过上限才判为不通过。原文中的 120 米是默认上限。检查未通过时，严重级别 0 至 3 会阻止解锁。-1 表示此项检查已禁用。 | RTL_CLIMB_MIN should be &lt; 120m (400ft). 3 or less to prevent arming. -1 to disable. |
| `ARM_SYSID` | V14 | 检查本机 MAVLink 系统编号。脚本读取 SYSID_THISMAV 或 MAV_SYSID，编号缺失或不大于 1 时检查不通过。原文中的 SYDID_THISMAV 与脚本拼写不同。检查未通过时，严重级别 0 至 3 会阻止解锁。-1 表示此项检查已禁用。 | Check that MAV_SYSID (or SYDID_THISMAV) has been set. 3 or less to prevent arming. -1 to disable. |
| `ARM_V_ALT_LEGAL` | V14 | 当地法规允许无人机或遥控航空器飞行的最大高度。 | Legal max altitude for UAV/RPAS/drones in your jurisdiction |

### applets/camera-change-setting.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `CAM1_THERM_GAIN` | V07 | 相机 1 的热成像测温范围。 | thermal image temperature range |
| `CAM1_THERM_PAL` | V07 | 相机 1 的热成像调色板。 | thermal image colour palette |

### applets/plane_precland.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `PLND_ALT_CUTOFF` | V03 | 精确着陆传感器的截止高度，以测距仪读数为准。读数低于此阈值时，脚本停止使用精确着陆传感器并继续着陆。 | The altitude (rangefinder distance) below which we stop using the precision landing sensor and continue landing |

### applets/plane_ship_landing.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `SHIP_ENABLE` | V01 | 是否启用船上着陆脚本。 | Enable ship landing system |

### applets/planedaa.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `DAA_ACT_FN` | V12 | 探测与避让（DAA）功能的辅助开关编号。脚本默认启用避让。 | Disable the DAA capability or turn it off (defaults to on) |
| `DAA_ALT_COOL_S` | V12 | 两次高度围栏改平提示之间的最短间隔，单位为秒。用于减少短时间内重复发送给地面站的提示，不影响避让本身。 | Minimum time (in seconds) between altitude-fence "levelling off" notices, so brief re-engagements do not re-spam the GCS. Does not affect the avoidance itself. |
| `DAA_ALT_HYST_M` | V12 | 高度围栏避让的滞回带宽度，单位为米。避让开始后，飞机须回到安全范围内达到这段距离才结束避让，以减少改平时的反复切换。此值还决定提前多远发出改平提示。 | Hysteresis band (in metres) for altitude-fence avoidance. Once engaged, avoidance stays engaged until the altitude is this far back inside the safe band, preventing chatter as the plane levels off. Also sets how far before the level-off altitude the notice is announced. |
| `DAA_AVD_ACTION` | V12 | 探测与避让功能采用的避让动作。 | Action for DAA Avoidance |
| `DAA_AVD_ALERT` | V12 | 是否发出避让告警。 | Alert or not Alert |
| `DAA_AVD_ALT` | V12 | 探测到附近有人驾驶航空器时，避让脚本盘旋下降所用的高度。0 表示不使用此功能。 | DAA will loiter and descent to this altitude if a crewed aircraft is detected within DAA_MARGIN_CA of the vehicle. Ignored if zero (0). |
| `DAA_AVD_ALT_TP` | V12 | 避让时盘旋下降所用高度 DAA_AVD_ALT 的参考坐标系。 | DAA will loiter and descent to DAA_AVD_ALT in this frame. |
| `DAA_BR_ANGLE` | V12 | 方位变化超过此角度时，BendyRuler 倾向于保持当前方位。 | DAA BendyRuler will resist changing current bearing if the change in bearing is over this angle |
| `DAA_BR_RATIO` | V12 | BendyRuler 比较上一次与本次算出的障碍物或围栏间距。两者之比低于此阈值时，算法倾向于保持原方位。 | DAA BendyRuler will avoid changing bearing unless ratio of previous margin from obstacle (or fence) to present calculated margin is at least this much. |
| `DAA_CPA_MIN` | V12 | 判断移动障碍物是否构成冲突的最低接近速度。CPA 表示按当前航迹预测的最小间距。若 CPA 超出安全间隔且远离速度超过此值，则忽略该障碍物。0 表示没有最低接近速度要求，CPA 足够大且正在远离的障碍物仍会被忽略。 | Minimum closing speed for a moving obstacle to be treated as a conflict. CPA (Closest Point of Approach) is the predicted minimum separation between the vehicle and a moving obstacle on their current tracks. A moving obstacle whose CPA stays beyond the well-clear distance and which is opening range faster than this is not avoided (it is leaving). 0 removes the minimum closing speed; an opening contact whose CPA remains beyond well clear is still ignored. |
| `DAA_DETECT_M` | V12 | 障碍物探测与通报范围，也决定高度围栏的预判范围。缩小范围会减少可探测到的围栏和无人机。有人驾驶航空器另按 AVD_WCLR_XY 与 DAA_MARGIN_CA 之和判定。 | Range within which obstacles are detected and announced. Shortening it costs detection of fences and drones. Crewed traffic is unaffected (AVD_WCLR_XY + DAA_MARGIN_CA). Also sets the altitude-fence anticipation horizon. |
| `DAA_LTR_COOL_S` | V12 | 最后一次探测到有人驾驶航空器后，继续保持盘旋至指定高度状态的时间。用于减少 ADS-B 数据短时中断或延迟造成的 GUIDED 与 AUTO 模式反复切换。0 表示未再探测到时立即结束保持。 | Time the aircraft loiter-to-altitude is held after the aircraft was last detected, before releasing back to the mission. Acts as hysteresis so a briefly-dropped or laggy ADS-B feed cannot thrash the vehicle between GUIDED (loiter) and AUTO (mission). Set to 0 to release as soon as the aircraft is no longer detected. |
| `DAA_MARGIN_AIS` | V12 | 通过 MAVLink 接收的 AIS 船舶信息所对应的避让半径。 | Avoidance radius for AIS (MAVLink sourced) |
| `DAA_MARGIN_CA` | V12 | 对固定翼飞机、直升机、电动垂直起降航空器等有人驾驶航空器，在水平安全间隔 AVD_WCLR_XY 之外增加的避让余量。 | Avoidance margin for crewed aircraft (fixed wing, helicopter, eVTOL) over and above the Well Clear margin AVD_WCLR_XY |
| `DAA_MARGIN_CA_Z` | V12 | 对有人驾驶航空器，在垂直安全间隔 AVD_WCLR_Z 之外增加的余量。高度差小于两者之和时才满足相应的垂直探测条件，与水平方向的 DAA_MARGIN_CA 对应。 | Vertical avoidance margin for crewed aircraft, over and above the Well Clear vertical separation AVD_WCLR_Z. An aircraft is detected (and the loiter-to-altitude triggered) only while the altitude difference between it and the vehicle is less than AVD_WCLR_Z + this margin. This is the vertical mirror of the horizontal DAA_MARGIN_CA. |
| `DAA_MARGIN_FENCE` | V12 | 与围栏保持的避让余量，单位为米。默认值 0 表示根据 AIRSPEED_CRUISE 和 ROLL_LIMIT_DEG 估算可实现的转弯半径并计入安全系数。未配置巡航空速时才改用 WP_LOITER_RAD。 | Avoidance margin (m) kept clear of fences. 0 (default) uses the achievable turn radius (from AIRSPEED_CRUISE/ROLL_LIMIT_DEG) with a safety factor, falling back to WP_LOITER_RAD only if no cruise speed is configured yet. |
| `DAA_MARGIN_PRX` | V12 | 接近传感器探测到的障碍物的避让半径，通常用于近距离避障。 | Avoidance radius for obstacles detected by proximity sensors. Typically pretty close |
| `DAA_MARGIN_UAV` | V12 | 通过 MAVLink 获取信息的无人机的避让半径。 | Avoidance radius for UAV/drone (MAVLink sourced) |
| `DAA_NMAC_UAV_XY` | V12 | 无人机近失事件的水平距离阈值，与 DAA_NMAC_UAV_Z 共同用于受困保护判断。它表示危险接近的界限，与一般避让所用的 AVD_UAV_XY 和 DAA_MARGIN_UAV 不同。 | A drone/UAV (UNCREWED_AIRCRAFT, not a crewed aircraft) closer than this horizontally is a genuine near-miss and, together with DAA_NMAC_UAV_Z, is treated as a compromise by the trapped-failsafe (DAA_TRAP_ACT) the same way a crewed-aircraft near-miss is - regardless of whether ordinary avoidance or the aircraft loiter currently has control of the vehicle. This is the hard danger line, not the normal drone avoidance standoff (AVD_UAV_XY/DAA_MARGIN_UAV) that ordinary avoidance tries to stay outside of - it should be smaller than both. |
| `DAA_NMAC_UAV_Z` | V12 | 无人机近失事件的垂直距离阈值，与水平阈值 DAA_NMAC_UAV_XY 配合使用。 | The vertical companion to DAA_NMAC_UAV_XY. |
| `DAA_SIDE_HOLD` | V12 | 确定绕行方向后，BendyRuler 必须连续偏好另一侧达到这段时间，才允许改从另一侧绕行，以减少左右反复切换。0 表示不保持绕行方向。 | Once a left/right avoidance side is committed for an obstacle, the opposite side must be preferred by the bendy ruler for at least this long before the aircraft is allowed to switch sides. This stops the left/right flip-flop when avoiding a moving obstacle. 0 disables side commitment. |
| `DAA_SLEW_DPS` | V12 | 避让航向指令的最大变化率，单位为度每秒。用于减小移动障碍物或围栏附近的航向振荡。预计冲突时间短于 DAA_SLEW_URG 时不受该限制。0 表示不限制变化率。 | Maximum rate the commanded avoidance heading is allowed to change, in degrees per second. Rate-limiting the avoidance heading smooths the oscillation a per-cycle bendy ruler produces against moving obstacles and near fences. Bypassed when the estimated time-to-conflict is below DAA_SLEW_URG so an urgent manoeuvre keeps full authority. 0 disables the slew limit. |
| `DAA_SLEW_URG` | V12 | 紧急避让的预计冲突时间阈值。与移动障碍物的预计冲突时间短于此值时，DAA_SLEW_DPS 限制暂不生效。0 表示始终应用该限制。 | If the estimated time-to-conflict with a moving obstacle is below this, the DAA_SLEW_DPS heading slew limit is bypassed so the aircraft can turn at full authority. 0 always applies the slew limit. |
| `DAA_STALE_S` | V12 | 网络提供的移动障碍物位置超过此时间未更新时，地面站会收到交通信息过期告警。若该记录随后被移除，还会收到丢失告警。机载围栏不受此限制。0 表示禁用这些告警。 | When avoiding a network-sourced moving obstacle (ADS-B drone/aircraft) whose position has not been updated for longer than this, a "traffic stale" warning is sent to the GCS - the DAA is acting on lagged data, e.g. from an intermittent telemetry/ADS-B link. A "lost" warning is sent if such an obstacle then disappears (pruned). Fences are on-board and never go stale. Set to 0 to disable the warnings. |
| `DAA_TAU_S` | V12 | 有人驾驶航空器的冲突预测时限，单位为秒。脚本根据实测距离变化趋势，采用类似 RTCA DO-365C 的修正 τ 方法，估计到达 AVD_WCLR_XY 边界的时间，避免把附近盘旋时的瞬时朝向误判为持续接近。已进入该范围时始终判为冲突。 | A crewed aircraft (not a drone/UAV) is treated as a conflict when its MEASURED range is predicted to cross the AVD_WCLR_XY keep-out radius within this many seconds, using RTCA DO-365C style modified-tau (time to keep-out, not time to zero range). Unlike the drone/general moving-obstacle conflict test, this uses the aircraft's actual measured closing trend rather than its instantaneous velocity, so a contact that is genuinely loitering nearby - whose instantaneous heading sweeps toward you for part of every circle without it ever really closing - is not mistaken for an inbound conflict. An aircraft already inside AVD_WCLR_XY is always a conflict regardless of this setting. |
| `DAA_TRAP_CLR_S` | V12 | 因移动障碍物触发受困保护后，恢复原模式前的等待时间。若障碍物仍在，恢复飞行后可能再次触发。因围栏等固定障碍物受困时不会按此时间自动恢复。 | For a trap caused by a MOVING obstacle (a crewed aircraft), resume the previous mode this long after the failsafe fired, on the assumption the obstacle has passed (if it has not, forward flight simply re-triggers the failsafe). A trap caused by a fixed obstacle (fence) is not auto-recovered - it is held until the pilot changes mode. |
| `DAA_TRAP_S` | V12 | 触发 DAA_TRAP_ACT 前，越过围栏或与有人驾驶航空器的间隔进入 AVD_NMAC_XY/Z 所定义的危险范围等情况必须持续的时间。用于避免短暂干扰造成误触发。 | The vehicle must be compromised continuously for this long before the DAA_TRAP_ACT failsafe fires - a fence breach, or a crewed aircraft inside the AVD_NMAC_XY/Z near-miss volume. Prevents transient clutter from triggering it. |
| `DAA_UPDATE_RATE` | V12 | 探测与避让的处理频率。 | Avoidance processing rate |
| `DAA_WIND_MARG` | V12 | 风速超出 DAA_WIND_MIN 后，每增加 1 m/s 所增加的围栏避让余量，单位为米。附加余量为 DAA_WIND_MARG × max(0, 风速 − DAA_WIND_MIN)，用于缓冲侧向风漂。0 表示不按风速调整余量。 | Extra fence avoidance margin added per m/s of wind above DAA_WIND_MIN, in metres per m/s. This widens the commanded standoff from fences in wind so the controller has buffer to absorb cross-track drift and is less likely to be blown across the boundary. 0 disables wind scaling. The extra margin is DAA_WIND_MARG * max(0, wind_speed - DAA_WIND_MIN). |
| `DAA_WIND_MIN` | V12 | 开始按风速增大围栏避让余量的风速阈值，单位为 m/s。低于阈值时不增加余量，候选航迹仍考虑风的影响。 | Minimum wind speed (in m/s) above which DAA_WIND_MARG widens the fence avoidance margin. Below this threshold the margin is not widened. This threshold does not disable wind modelling in the candidate path. |

### drivers/mount-djirs2-driver.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `DJIR_DEBUG` | V01 | DJI RS 2 调试信息的输出级别。 | Enable DJIRS2 debug |

### drivers/mount-viewpro-driver.lua

| 原键 | 版本 | 中文说明 | 英文原文 |
|---|---|---|---|
| `VIEP_DEBUG` | V16 | ViewPro 调试信息的输出级别。 | ViewPro debug |

英文原文归 ArduPilot 及其贡献者所有。原文与本对照表按 GPL-3.0-or-later 提供。
