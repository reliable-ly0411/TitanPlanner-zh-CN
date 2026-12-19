# TitanPlanner-zh-CN

> **中文双版本：** 保留“中文(简体)”并提供增强“中文(简体)2”。本仓库使用独立 .NET SDK 构建 Windows 程序，普通同步只运行轻量检查，新上游正式发布才自动构建候选，发布另受不可变源码与工件门禁约束；参见 [中文使用说明](README.zh-CN.md) 与 [上游同步及发布流程](AUTOMATION.zh-CN.md)。下文保留上游项目介绍。

## 分支与标签

**本页是默认分支 `zh-CN` 的说明。** 下载 Windows 安装版或便携版，请看 [Releases](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/releases) 中的版本说明和附件。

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

## Mission Planner - Titan Dynamics Edition

<p align="center">
   <img width="300" height="300" alt="icon" src=".github/icon.png"/><br><br>
   A customized fork of <a href="https://github.com/ArduPilot/MissionPlanner">Mission Planner</a> with enhanced UI/UX and ease-of-use improvements
   <br><br>
   <img width="2560" height="1540" alt="image" src="https://github.com/user-attachments/assets/48d6ee95-7541-4f7f-8d8f-737ff875b205" /><br><br>
   <img width="1299" height="1056" alt="image" src="https://github.com/user-attachments/assets/ef922968-cc05-4402-bb51-fa37d8a365df" /><br><br>
   <img width="1278" height="809" alt="image" src="https://github.com/user-attachments/assets/d82c06ba-66a9-4a49-998e-9ab056a240e0" /><br><br>
   <img width="1718" height="1093" alt="image" src="https://github.com/user-attachments/assets/0afb4ca6-5123-49fb-bb2a-0c4430df698f" /><br><br>
   <img width="2560" height="1540" alt="image" src="https://github.com/user-attachments/assets/cdd2846e-2a46-4963-8d83-7ad75d65931f" /><br><br>
   <img width="2560" height="1540" alt="image" src="https://github.com/user-attachments/assets/6e3d361a-c47b-4b39-bf4b-3a560809b787" /><br>
</p>

---

## Enhancements

This fork implements every feature we've always yearned for with considerable UI/UX upgrades, a reworked HUD, a real-time 3D map with vehicle rendering (and ADSB), an overhauled parameter editor and tab layout, a Betaflight-style motor setup, USB auto-connect, offline map packs for air-gapped planning, and dozens of large improvements throughout the app.

**See [CHANGES.md](CHANGES.md) for the full list of features and fixes added in this fork.**

---

## Installation

### Windows (Recommended)

For this Chinese-localized fork, use [TitanPlanner-zh-CN releases](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/releases) and read the [Chinese installation and verification notes](README.zh-CN.md). Source updates on `zh-CN` or `zh-CN-dev` are not automatically published binaries.

The original Titan Dynamics packages remain available from [upstream releases](https://github.com/Titan-Dynamics/TitanPlanner/releases/latest); they do not include this fork's enhanced Chinese resources.

### Building from Source

Requires Visual Studio 2022.

```bash
git clone https://github.com/Titan-Dynamics/TitanPlanner.git
cd TitanPlanner
git submodule update --init
```

Open `MissionPlanner.sln` in Visual Studio 2022 and Build.

### Linux (Mono)

```bash
sudo apt install mono-complete mono-runtime libmono-system-windows-forms4.0-cil \
    libmono-system-core4.0-cil libmono-winforms4.0-cil libmono-corlib4.0-cil \
    libmono-system-management4.0-cil libmono-system-xml-linq4.0-cil

mono MissionPlanner.exe
```

See [Linux/README.md](Linux/README.md) for the upstream build (`./Linux/build.sh`) and launch (`./Linux/run.sh`) scripts. The prebuilt Linux and macOS downloads that document links to are published by upstream only; this fork ships Windows releases.

---

## Platform Support

| Platform | Status |
|----------|--------|
| Windows | ✅ Full Support |
| Linux (Mono) | ⚠️ WIP |
| macOS | ⚠️ WIP |
| Android | ⚠️ WIP |
| iOS | ⚠️ WIP |

---

## Data Sources

- Live ADS-B traffic: [adsb.fi](https://adsb.fi) open data (personal, non-commercial use)
- Motor frame diagrams: [ArduPilot documentation](https://ardupilot.org/copter/docs/connect-escs-and-motors.html) (CC BY-SA 3.0), shipped in `MotorFrames/`

## Upstream

- Upstream repository: https://github.com/ArduPilot/MissionPlanner
- ArduPilot website: http://ardupilot.org/planner/
- Forum: http://discuss.ardupilot.org/c/ground-control-software/mission-planner

## License

See [COPYING.txt](COPYING.txt).
