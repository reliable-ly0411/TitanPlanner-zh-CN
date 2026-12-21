# 增强简体中文语音播报

## 回放时的中文播报

语音仍由原接收器依据语音开关、严重度、队列和就绪状态触发。能在消息列表看到中文的行不一定会触发播报。没有适用译文时保留原播报文字，收到版本信息后不补播先前的消息。

[11 份 PX4 实飞 TLog](firmware-message-display.zh-CN.md) 在 Windows 离线接收器中共向语音接口提交 255 次，其中 251 次为中文。新增三份的 154 次调用全部提交中文，前后次数一致。测试设置为语音开启、等级阈值 4，记录接口始终就绪。统计范围到语音接口为止，未评价实际音色、发声或人耳听感。

## 设置与音色

在 Windows 的「地面站设置 → 语音合成」可选实际后端枚举到的微软中文音色。列表在名称后标注语言区域（例如 zh-CN、zh-TW），设置仍按原音色名保存。切换音色会停止正在播放的试听，已提交的普通播报保留原音色。自动模式优先匹配简体中文语言，缺少可用音色时回退为系统默认。开启语音后可在空闲时试听。正式播报进入语音后端时会取消当前试听。已保存的音色随地面站设置读写。普通简中和英文沿用其原有声音。Linux/Mono 沿用 Festival。

### Windows 微软晓晓离线语音包

选择「微软晓晓（离线语音包）」后，地面站用语音包朗读匹配的试听和正式播报。将 WAV 存到地面站数据目录下的 `Speech/zh-CN-XiaoxiaoNeural/`。Windows 默认数据目录为「文档」下的 TitanPlanner，使用自定义数据目录时以其为准。语音包文件名为播报全文 NFC 规范化、UTF-8 编码后的 SHA-256 小写十六进制加 `.wav`。音频格式为标准 PCM RIFF/WAVE、24 kHz、16 位、单声道。

动态参数未命中录音、文件缺失或 WAV 无效时，沿用已安装的 Windows 音色。播报期间可以使用现有的正式告警、停止和试听控制。播放 WAV 只依赖本地语音包。

「中文(简体)2」的 {mode} 和 Home 航点使用已审核词汇。航点、模式、周期、电池、低高度、低空速、低地速和解锁／锁定首次编辑时提供中文模板。新建自定义告警提供中文默认正文，已有模板保留原文和变量展开顺序。链路超时的原始 HUD 文字与播报分开。罗盘校准采集完成提示和三档 ADS-B 交通告警使用中文，ADS-B 保留原有的钟点方位、相对高低和提示级别。

| 固件／机型 | 中文播报覆盖 | 验证入口 |
| --- | --- | --- |
| ArduPilot 4.7.3 Copter / Heli | VTOL QuickTune 脚本与原生 QuickTune、Heli IM_COL 调参 | Lua 参数短名、原生参数名、限幅／调整、中止、总距参数 |
| ArduPilot 4.7.3 Plane / QuadPlane | 日志芯片已满、两种 QuickTune、轨迹与速率特技、精准降落、地形避障 | 起飞／特技阶段、目标状态、地形高度和告警 |
| ArduPilot 4.7.3 Rover / Boat | Rover QuickTune 启动、进度、参数、错误与完成状态 | 百分比、负数、小数和单位夹具 |
| ArduPilot 4.7.3 已适用机型 | 航线选择、云台相机模式、RUNCAM 录像、电池估算、坠机动作 | 任务文件名、电池数量、继电器编号、飞控来源 |
| ArduPilot 4.x Copter / Heli / Plane / QuadPlane / Rover / Boat | 经对应正式构建源码确认的导航、传感器、失联保护、调参、任务和解锁检查消息 | 固定与动态模板、原始门槛和模式回退 |
| ArduPilot 4.x Sub / AntennaTracker | 深度、渗漏、推进器和测距，跟踪器位置及目标角度 | 有符号数、定点小数、长消息分片 |
| Blimp 4.8.0 开发构建 | 官方 SITL 发布标识 6034266b 的失联保护、EKF、机架布局与共用消息 | 独立机型、DEV 标志和哈希 |
| PX4 1.15.4、1.16.2、1.17.0、1.18.0 | 匹配正式构建的电池 STATUSTEXT。1.17.0 四旋翼另有 EKF2 磁力计参数、GNSS 融合启停、信号欺骗及 EKF2 数据缺失和估计器状态、GNSS 质量和传感器预检消息 | 报文来源证明、严重度门槛与播报去重回放 |
| PX4 1.17.0 Events | 同源目录匹配且有已审阅文案的实时事件，沿用现有告警门槛 | 原始 SIH 报文经 Windows UDP 输入，核对语音、语言回退和补传去重 |

实时 [PX4 Events](firmware-message-display.zh-CN.md#px4-结构化事件实时显示) 的已审阅告警按对外严重度和本机语音设置播报。简体中文 2 用已审阅译文，其他语言读解码原文。仅在实时路径完成序号过滤后提交。回放、编号回退及目录中尚未审阅的事件在消息页查看。

PX4 1.17.0 四旋翼复用[已核对的 GNSS 正文、严重度和构建证明](firmware-message-display.zh-CN.md#px4-1170-四旋翼-gnss-消息)。融合停止（WARNING）、信号欺骗（CRITICAL）和[预检时 EKF2 缺少数据](firmware-message-display.zh-CN.md#px4-1170-四旋翼-ekf2-预检消息)（CRITICAL）符合默认的播报门槛。[估计器状态预检的六条 CRITICAL](firmware-message-display.zh-CN.md#px4-1170-四旋翼估计器状态预检)沿用同样的来源和入队条件。融合开始（INFO）在既有门槛允许 INFO 时播报。GNSS 质量预检保留 CRIT 和 WARN 两个来源等级。实时接收和高优先级消息回读共用一次成功入队，来源、等级或正文不符时沿用原文。

ArduPilot 4.4 起，现有来源目录核对了地面站失效保护、遥控失效保护、Plane 油门失效保护和 Sub 地面站心跳丢失正文。语音只使用选定条目、匹配构建和原始等级。Sub 心跳告警保留实际编号。消息列表、HUD 和原始日志沿用各自的显示路径。

ArduPilot 脚本规则固定到 4.7.3 的八字节构建标识，并核对同一链路中的主飞控心跳、版本、机型、原始严重度和完整文本。飞控上的 Lua 文件可独立替换，译文以与官方源码匹配的正文为依据。Lua 的 “Tuning: RLL_D done” 与原生的 “Quicktune: Roll D done” 各用对应规则。重组按 MAVLink 上游语义处理，完整消息进入原来的 HUD 和播报门槛，日志保留原始报文。默认告警门槛为 WARNING。INFO／NOTICE 继续遵从门槛和上游的 Tuning、PreArm、Arm 前缀规则。缺片超时、无法证明来源的通用或自由文本、未列入规则的版本按原文处理。

### 为什么列表有中文，语音仍可能读英文

普通状态文本沿用 [Titan 的播报条件](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/blob/399939a98eaf9f31ee2ae1d003f918419838025b/ExtLibs/ArduPilot/Mavlink/MAVLinkInterface.cs#L5494-L5526)。语音和当前链路播报已开启、引擎就绪时，严重度数值不超过设置的阈值（默认 4）即可触发。`Tuning:` 和 `Arm:` 前缀也会进入提醒流程，`PreArm:` 只显示、静音。本仓会重组分片，避免把缺头的片段读出来，也避免主窗口重复提交已接受的同一条提醒。

播报使用触发那一刻已经核实的来源和完整正文。列表能在收到后续版本信息后补出中文，语音不会回头再播一次。即使两份日志里有相同英文，机型、构建、发送组件或等级不同也可能得到不同结果。实际听到的次数还受引擎忙闲和提醒抢占影响。

离线回放还会核对主组件完整启动行。部分旧版 Copter 和 Plane 可由已登记的启动行与心跳识别，已有版本报文时还须符合相应规则。Plane 4.3.4 和 PX4 1.10.1 的部分诊断可直接复用当时已核实的列表译文。这些回放规则不增加实时播报入口。

### ArduPilot 固件消息目录

目录覆盖六个固件家族，按同一连接主飞控的 HEARTBEAT 和 AUTOPILOT_VERSION 匹配机型、四段版本及八字节构建标识。记录包括已核对的 4.x 正式构建、保留源码 Beta 标志的 ArduSub 4.1.1 和 Blimp 4.8.0 的官方开发 SITL。版本号、构建标志和模板都从源码核对。[ArduPilot 官方标签](https://github.com/ArduPilot/ardupilot/tags) · [Blimp 官方构建记录](https://firmware.ardupilot.org/Blimp/latest/sitl/git-version.txt)

每条原始消息只登记一次经核对的附加译文。消息页在原文旁显示，复制和 TLog 保留原文。HUD 和语音沿用配置的严重度、前缀、来源及忙时覆盖，先组装分片再判断。PreArm 继续按上游规则显示并静音。来源身份发生冲突或接收代重置后，附加译文随之失效。

动态字段按源码 printf 格式编译，签号、小数位、单位和固定百分号都参与匹配。译文保留实际数值和字段。共享电池状态只接受核对过的状态词，机型模式及标识符有明确字符范围。缺片、格式不一致、未知构建和未审查文本沿用原文。目录每条规则列出源码路径与适用构建集合。可用 [生成脚本](../scripts/localization/build_ardupilot_status_catalog.py) 的 --check 参数校验目录与生产代码一致，用 --fixtures FILE 导出逐构建合成 MAVLink 样例用于离线回放。


**ArduPilot 4.7.3 气压计状态播报。** 已审阅两条 INFO：未检测到传感器而跳过校准、看门狗复位后跳过校准。只为准确匹配已核对显示目录的正式构建添中文播报；继续使用既有设置，默认不播 INFO。不改变消息列表、HUD、原始日志、等级或设备行为。未检测到传感器的报告只在原发送点的板级条件成立时产生，不扩展到其他构建。来源：[d9c5097c](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_Baro/AP_Baro.cpp#L296-L311)、[7881f752](https://github.com/ArduPilot/ardupilot/blob/7881f7523ec89641bd8b12da40573f7bf38ea9d1/libraries/AP_Baro/AP_Baro.cpp#L296-L311)。

原有 applet 规则的源码以 4.7.3 的同一提交为准。[VTOL QuickTune](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_Scripting/applets/VTOL-quicktune.lua) · [Rover QuickTune](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_Scripting/applets/rover-quicktune.lua) · [Plane 轨迹特技](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_Scripting/applets/Aerobatics/FixedWing/plane_aerobatics.lua) · [Plane 速率特技](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_Scripting/applets/Aerobatics/FixedWing/RateBased/sport_aerobatics.lua) · [原生 QuickTune](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_Quicktune/AP_Quicktune.cpp)

新增 applet 来源。[MissionSelector.lua](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_Scripting/applets/MissionSelector.lua) · [plane_precland.lua](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_Scripting/applets/plane_precland.lua) · [Heli_IM_COL_Tune.lua](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_Scripting/applets/Heli_IM_COL_Tune.lua) · [quadplane_terrain_avoid.lua](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_Scripting/applets/quadplane_terrain_avoid.lua) · [Gimbal_Camera_Mode.lua](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_Scripting/applets/Gimbal_Camera_Mode.lua) · [runcam_on_arm.lua](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_Scripting/applets/runcam_on_arm.lua) · [BattEstimate.lua](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_Scripting/applets/BattEstimate.lua) · [crash-actions.lua](https://github.com/ArduPilot/ardupilot/blob/d9c5097c3d8333435712ffed86bca8ce00c4bb46/libraries/AP_Scripting/applets/crash-actions.lua)

Windows 独立语音回归用 [WindowsSpeechProbe](../MissionPlannerTests/WindowsSpeechProbe/README.zh-CN.md)。完整应用的原生设置控件由 Windows 回归脚本加载。第二种中文音色、实际卸载音色包和操作员听感需要相应 Windows 环境。

### 语音队列离线回归

在仓库根目录运行 `dotnet build MissionPlannerTests/SpeechLifecycleProbe/SpeechLifecycleProbe.csproj -c Release`，再运行该项目 `bin/Release/net472/SpeechLifecycleProbe.exe`。Linux 可在 Xvfb 下用 Mono 运行。此项目只编入语音源码、音色设置分部、设置与翻译资源。它使用独立的 WinForms 容器、替身按钮和替身合成器，无需扬声器。检查音色名称保存、切换与试听、取消漏回调、迟到和同步回调、异常恢复及并发退出。故障用例会输出预期的测试异常，三组均输出 PASS 且退出码为零才算通过。Windows 原生音色、发声和完整设置页另行验收。

### 固定文案和有序模板

[语音文案清单](../localization/speech/firmware-wording.zh-CN.v1.json) 只处理已核实的中文附译。清单的 `schemaVersion` 表示数据格式，`importedFrom` 记录首次导入文案的仓库提交，两者均不参与固件识别。固定文案按 `caption` 精确查找，未命中时依次试用模板，取首个匹配的 `spoken`。都不匹配则原样返回。请保留数组顺序、标点和空格，模板中的字段从 `{0}` 开始连续编号，在两侧按相同顺序各出现一次。

修改清单后在仓库根目录执行以下命令。生成器只更新 [FirmwareSpeechWording.cs](../ExtLibs/ArduPilot/Mavlink/FirmwareSpeechWording.cs) 中原有的两个初始化列表。编译仍直接使用这份 C# 文件，运行时无需读取清单。

```sh
python3 scripts/localization/build_firmware_speech.py
python3 scripts/localization/build_firmware_speech.py --check
python3 -m unittest discover -s scripts/ci/tests -p test_firmware_speech_wording.py
```

仅检查时从第二条命令开始。回归测试固定了已审阅清单的条数和摘要。若文案或顺序确需变更，逐行复核清单与生成结果的差异后，再同步更新测试基准。文案清单不授予新固件或新消息播报资格。
