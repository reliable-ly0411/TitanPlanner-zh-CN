# TitanPlanner-zh-CN

基于 [Titan Dynamics 的 TitanPlanner](https://github.com/Titan-Dynamics/TitanPlanner)，保留「中文(简体)」，另提供「中文(简体)2」。

- [Windows 安装版和便携版](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/releases)：下载前看对应版本的发布说明和已知问题。
- [中文使用和构建说明](README.zh-CN.md)：涵盖语言选择、安装、校验和 Windows 源码构建。
- [参数说明覆盖范围](docs/parameter-descriptions.zh-CN.md) · [飞行消息覆盖范围](docs/firmware-message-display.zh-CN.md)
- [同步、构建和发布流程](AUTOMATION.zh-CN.md)

## 分支与发布

- `zh-CN`：汉化稳定维护线。正式包以 Releases 为准。
- `zh-CN-dev`：汉化开发线。开发预发布和稳定发布分开，不会自动晋级。
- `Titanmain`、`missionmain`：分别跟踪 TitanPlanner 和 Mission Planner 的上游 `master`，不放本仓改动。

## 双上游差异

`ahead` / `behind` 是相对镜像分支领先 / 落后的提交数。与 Mission Planner 比较时，也会算上 TitanPlanner 自身的提交。点击徽章可看具体差异。

| 汉化线 | 相对 TitanPlanner 镜像 | 相对 MissionPlanner 镜像 |
| --- | --- | --- |
| 稳定 `zh-CN` | [![zh-CN 相对 Titanmain 领先](https://img.shields.io/github/commits-difference/reliable-ly0411/TitanPlanner-zh-CN?base=Titanmain&head=zh-CN&label=ahead&color=blue)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/Titanmain...zh-CN) [![zh-CN 相对 Titanmain 落后](https://img.shields.io/github/commits-difference/reliable-ly0411/TitanPlanner-zh-CN?base=zh-CN&head=Titanmain&label=behind&color=orange)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/zh-CN...Titanmain) | [![zh-CN 相对 missionmain 领先](https://img.shields.io/github/commits-difference/reliable-ly0411/TitanPlanner-zh-CN?base=missionmain&head=zh-CN&label=ahead&color=blue)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/missionmain...zh-CN) [![zh-CN 相对 missionmain 落后](https://img.shields.io/github/commits-difference/reliable-ly0411/TitanPlanner-zh-CN?base=zh-CN&head=missionmain&label=behind&color=orange)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/zh-CN...missionmain) |
| 开发 `zh-CN-dev` | [![zh-CN-dev 相对 Titanmain 领先](https://img.shields.io/github/commits-difference/reliable-ly0411/TitanPlanner-zh-CN?base=Titanmain&head=zh-CN-dev&label=ahead&color=blue)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/Titanmain...zh-CN-dev) [![zh-CN-dev 相对 Titanmain 落后](https://img.shields.io/github/commits-difference/reliable-ly0411/TitanPlanner-zh-CN?base=zh-CN-dev&head=Titanmain&label=behind&color=orange)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/zh-CN-dev...Titanmain) | [![zh-CN-dev 相对 missionmain 领先](https://img.shields.io/github/commits-difference/reliable-ly0411/TitanPlanner-zh-CN?base=missionmain&head=zh-CN-dev&label=ahead&color=blue)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/missionmain...zh-CN-dev) [![zh-CN-dev 相对 missionmain 落后](https://img.shields.io/github/commits-difference/reliable-ly0411/TitanPlanner-zh-CN?base=zh-CN-dev&head=missionmain&label=behind&color=orange)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/zh-CN-dev...missionmain) |

## 上游与许可

[TitanPlanner](https://github.com/Titan-Dynamics/TitanPlanner) 源自 [ArduPilot Mission Planner](https://github.com/ArduPilot/MissionPlanner)。上游功能及其他平台的支持情况见 [TitanPlanner 官方说明](https://github.com/Titan-Dynamics/TitanPlanner#readme)。本仓库提供 Windows 发布包。许可见 [COPYING.txt](COPYING.txt)。
