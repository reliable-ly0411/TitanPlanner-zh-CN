# TitanPlanner-zh-CN

基于 [Titan Dynamics 的 TitanPlanner](https://github.com/Titan-Dynamics/TitanPlanner)，保留「中文(简体)」，另提供「中文(简体)2」。

- [Windows 安装版和便携版](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/releases)：下载前看对应版本的发布说明和已知问题。
- [中文使用和构建说明](README.zh-CN.md)：涵盖语言选择、安装、校验和 Windows 源码构建。
- [参数说明覆盖范围](docs/parameter-descriptions.zh-CN.md) · [飞行消息覆盖范围](docs/firmware-message-display.zh-CN.md)
- [同步、构建和发布流程](AUTOMATION.zh-CN.md)

在「中文(简体)2」中，可右键单击全部参数表的说明列标题查找离线参数文档。选中说明单元格后按 F1 或双击，若有同名文档，可从详情页查看来源和版本差异。离线文档与当前设备的参数说明分开显示。

在「飞行数据 → 消息」中，右键列表可选择「查询离线消息译文…」。回放 ArduPilot 日志时，程序收到固件版本后会为能匹配的启动消息补上中文。中文口播沿用原有提醒条件和用户保存的语句。

## 分支与标签

**本页对应压缩整合分支 `compact/zh-CN-dev-90accffd-titan`。** 下载 Windows 安装版或便携版，请看 [Releases](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/releases) 中的版本说明和附件。

- [`zh-CN`](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/tree/zh-CN) 维护稳定线，[`zh-CN-dev`](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/tree/zh-CN-dev) 接收汉化与上游更新。开发提交验收后再晋级。
- [`compact/zh-CN-dev-90accffd-titan`](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/tree/compact/zh-CN-dev-90accffd-titan) 将 [`90accffd`](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/commit/90accffdcb6b4c4c40aaa4c1c467538f1fee147a) 的汉化改动按主题整理为 20 笔，再与 [Titan 上游历史](https://github.com/Titan-Dynamics/TitanPlanner/commit/77adcfd54ff309d42f6acf8c66ccc6d20751811f) 整合。分支名中的短 SHA 标识整理起点。
- [`Titanmain`](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/tree/Titanmain) 和 [`missionmain`](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/tree/missionmain) 分别镜像 TitanPlanner 和 Mission Planner 的 `master`，只保留上游提交。
- [`readme-upstream-status`](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/tree/readme-upstream-status) 存放比较图，[`release-policy-state`](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/tree/release-policy-state) 存放发布状态。其余[专题、检查和备份分支](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/branches)用于独立工作或保留历史。

[标签](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/tags) 中，`v…-zh2-dev-<SHA前12位>` 标识开发预发布，`v…-zh2-<SHA前12位>` 是历史发布标签。正式或预发布状态以各次 Release 为准。`dev-checkpoint/*` 固定开发节点，`archive/*` 保留历史样例，`terrain-*` 对应地形数据。详见[分支和发布规范](RELEASING.repository.zh-CN.md)。

## 双上游差异

`ahead` 是本线独有提交数，`behind` 是镜像独有提交数。点击对应数字可看该侧新增的提交。统计按 Git 历史计算，包含合并与文档提交。相对 Mission Planner 的新增还包含 TitanPlanner 的改动。

| 汉化线 | 相对 TitanPlanner 镜像 | 相对 Mission Planner 镜像 |
| --- | --- | --- |
| [稳定 `zh-CN`](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/tree/zh-CN) | [![zh-CN 对 Titanmain · 本线新增](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/zh-CN-Titanmain-ahead.svg)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/Titanmain...zh-CN) [![zh-CN 对 Titanmain · 镜像新增](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/zh-CN-Titanmain-behind.svg)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/zh-CN...Titanmain) | [![zh-CN 对 missionmain · 本线新增](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/zh-CN-missionmain-ahead.svg)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/missionmain...zh-CN) [![zh-CN 对 missionmain · 镜像新增](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/zh-CN-missionmain-behind.svg)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/zh-CN...missionmain) |
| [开发 `zh-CN-dev`](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/tree/zh-CN-dev) | [![zh-CN-dev 对 Titanmain · 本线新增](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/zh-CN-dev-Titanmain-ahead.svg)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/Titanmain...zh-CN-dev) [![zh-CN-dev 对 Titanmain · 镜像新增](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/zh-CN-dev-Titanmain-behind.svg)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/zh-CN-dev...Titanmain) | [![zh-CN-dev 对 missionmain · 本线新增](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/zh-CN-dev-missionmain-ahead.svg)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/missionmain...zh-CN-dev) [![zh-CN-dev 对 missionmain · 镜像新增](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/zh-CN-dev-missionmain-behind.svg)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/zh-CN-dev...missionmain) |
| [压缩 `compact`](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/tree/compact/zh-CN-dev-90accffd-titan) | [![compact 对 Titanmain · 本线新增](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/compact-Titanmain-ahead.svg)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/Titanmain...compact/zh-CN-dev-90accffd-titan) [![compact 对 Titanmain · 镜像新增](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/compact-Titanmain-behind.svg)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/compact/zh-CN-dev-90accffd-titan...Titanmain) | [![compact 对 missionmain · 本线新增](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/compact-missionmain-ahead.svg)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/missionmain...compact/zh-CN-dev-90accffd-titan) [![compact 对 missionmain · 镜像新增](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/compact-missionmain-behind.svg)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/compact/zh-CN-dev-90accffd-titan...missionmain) |

[统计任务](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/actions/workflows/readme-upstream-status.yml)每 3 小时安排一次。[汇总图](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/dual-upstream.svg)与徽章取自同一次成功统计。镜像同步、调度和图片缓存可能有延迟，最新差异请打开表内的比较链接。

## 上游项目：Mission Planner — Titan Dynamics Edition

[TitanPlanner](https://github.com/Titan-Dynamics/TitanPlanner) 是 [ArduPilot Mission Planner](https://github.com/ArduPilot/MissionPlanner) 的衍生项目，主要改进桌面界面、交互和易用性。本仓在这条开源链上维护增强简体中文，并保留原版简体中文。

以下上游介绍整理自 Titan Dynamics 的固定提交 [`77adcfd54ff309d42f6acf8c66ccc6d20751811f`](https://github.com/Titan-Dynamics/TitanPlanner/tree/77adcfd54ff309d42f6acf8c66ccc6d20751811f)。[该版原始 README 和界面截图](https://github.com/Titan-Dynamics/TitanPlanner/blob/77adcfd54ff309d42f6acf8c66ccc6d20751811f/README.md) 保留了原厂说明；下述平台状态也以该版上游声明为准。

### TitanPlanner 的增强项

- 重整 HUD、参数编辑器和选项卡布局，改善常用界面的操作体验。
- 提供实时三维地图、飞行器模型和 ADS-B 显示。
- 提供借鉴 Betaflight 布局的电机设置界面、USB 自动连接和离线地图包。
- 上游还提供固定翼自动着陆序列和多机分层盘旋功能。

完整上游功能与修复列表见 [固定版本的 CHANGES.md](https://github.com/Titan-Dynamics/TitanPlanner/blob/77adcfd54ff309d42f6acf8c66ccc6d20751811f/CHANGES.md)。这些是上游功能介绍；本仓的汉化覆盖与实测范围分别见前面的参数说明、消息说明及各版本发布说明。

### 安装与平台范围

**本仓汉化包仅提供 Windows 版本。** 从 [TitanPlanner-zh-CN Releases](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/releases) 下载 MSI 或完整 ZIP；安装、校验及使用 .NET 8 SDK 构建源码的方法见 [中文使用与构建说明](README.zh-CN.md)。

Titan Dynamics 原厂 Windows 包见 [原厂 Releases](https://github.com/Titan-Dynamics/TitanPlanner/releases)。它们与本仓汉化包分别发布；原厂源码使用 Visual Studio 2022 的构建入口见 [固定版本原厂安装说明](https://github.com/Titan-Dynamics/TitanPlanner/blob/77adcfd54ff309d42f6acf8c66ccc6d20751811f/README.md#installation)。

| 平台 | 该固定版本的上游声明 | 本仓发布范围 |
| --- | --- | --- |
| Windows | 完整支持，推荐平台 | 提供 MSI 安装版和 ZIP 便携版 |
| Linux（Mono） | 开发中 | 不提供 Linux 发布包 |
| macOS | 开发中 | 不提供 macOS 发布包 |
| Android | 开发中 | 不提供 Android 发布包 |
| iOS | 开发中 | 不提供 iOS 发布包 |

Linux/Mono 的原厂构建和运行说明见 [固定版本 Linux/README.md](https://github.com/Titan-Dynamics/TitanPlanner/blob/77adcfd54ff309d42f6acf8c66ccc6d20751811f/Linux/README.md)。其中其他上游的预编译下载不属于本仓汉化发行。

### 数据来源与许可

- 实时 ADS-B 数据来自 [adsb.fi](https://adsb.fi)，上游 README 标注用途为个人、非商业使用。
- 电机机架示意图来自 [ArduPilot 文档](https://ardupilot.org/copter/docs/connect-escs-and-motors.html)，上游注明 CC BY-SA 3.0，素材位于 [MotorFrames](MotorFrames/)。
- 软件许可见 [COPYING.txt](COPYING.txt)（GNU GPL v3）。依赖、数据及素材随附的来源和许可说明继续适用。

### Mission Planner 上游归属

- 原始项目：[ArduPilot/MissionPlanner](https://github.com/ArduPilot/MissionPlanner)。
- 使用文档：[ArduPilot Mission Planner](https://ardupilot.org/planner/)。
- 社区支持：[Mission Planner 讨论区](https://discuss.ardupilot.org/c/ground-control-software/mission-planner)。

本仓保留 Titan Dynamics、Mission Planner 及各贡献者的原有归属；原版与增强版的差异可从上方双上游比较入口查看。
