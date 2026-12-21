# TitanPlanner-zh-CN

面向 Windows 的开源地面站，支持原版简中和增强简中。

**上游优先分支**　先跟进 TitanPlanner 的界面更新，再适配中文参数搜索、飞控消息和语音播报。

## 双上游差异

| 汉化线 | 相对 TitanPlanner 镜像 | 相对 MissionPlanner 镜像 |
| --- | :---: | :---: |
| 稳定 [`zh-CN`](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/tree/zh-CN) | [![ahead](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/zh-CN-Titanmain-ahead.svg?source=official-master)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/Titan-Dynamics:master...zh-CN) [![behind](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/zh-CN-Titanmain-behind.svg?source=official-master)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/zh-CN...Titan-Dynamics:master) | [![ahead](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/zh-CN-missionmain-ahead.svg?source=official-master)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/ArduPilot:master...zh-CN) [![behind](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/zh-CN-missionmain-behind.svg?source=official-master)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/zh-CN...ArduPilot:master) |
| 开发 [`zh-CN-dev`](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/tree/zh-CN-dev) | [![ahead](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/zh-CN-dev-Titanmain-ahead.svg?source=official-master)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/Titan-Dynamics:master...zh-CN-dev) [![behind](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/zh-CN-dev-Titanmain-behind.svg?source=official-master)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/zh-CN-dev...Titan-Dynamics:master) | [![ahead](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/zh-CN-dev-missionmain-ahead.svg?source=official-master)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/ArduPilot:master...zh-CN-dev) [![behind](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/zh-CN-dev-missionmain-behind.svg?source=official-master)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/zh-CN-dev...ArduPilot:master) |
| 本分支 [`integration/upstream-first`](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/tree/integration/upstream-first) | [![ahead](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/compact-Titanmain-ahead.svg?source=official-master)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/Titan-Dynamics:master...integration/upstream-first) [![behind](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/compact-Titanmain-behind.svg?source=official-master)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/integration/upstream-first...Titan-Dynamics:master) | [![ahead](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/compact-missionmain-ahead.svg?source=official-master)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/ArduPilot:master...integration/upstream-first) [![behind](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/compact-missionmain-behind.svg?source=official-master)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/integration/upstream-first...ArduPilot:master) |

按镜像对应的官方 `master` 定时统计。`ahead` 为本线独有提交数，`behind` 为上游独有提交数。

<details>
<summary>本分支更新</summary>

- 模拟页把机型卡片下方的多余空间留给地图，起飞点图钉旁显示航向箭头。[#740](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/issues/740) · [#741](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/issues/741)
- 打开地面站设置时，快捷键说明和复选框减少了重复排版。增强简中的快捷键帮助同时显示中文和英文。使用 Mono 时，紧凑窗口也能滚到最后一行。
- 消息列表按来源显示附译，复制时保留原文。右键可查询离线译文。
- Windows 中文音色标出语言区域，切换音色会停止当前试听。
- 离线参数说明改用紧凑目录，按需建立查找索引，保留原始参数键和说明来源。

[查看提交](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/commits/integration/upstream-first/) · [分支说明](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/issues/345#分支索引)

</details>

<details>
<summary>下载</summary>

[下载 TitanPlanner 中文版](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/releases) · [安装与使用说明](README.zh-CN.md)

</details>

<details>
<summary>双上游来源与许可</summary>

本仓基于 [Titan Dynamics 的 TitanPlanner](https://github.com/Titan-Dynamics/TitanPlanner)，其上游为 [ArduPilot Mission Planner](https://github.com/ArduPilot/MissionPlanner)。

[软件许可（GNU GPL v3）](COPYING.txt) · [TitanPlanner 原始说明](https://github.com/Titan-Dynamics/TitanPlanner/blob/77adcfd54ff309d42f6acf8c66ccc6d20751811f/README.md)

</details>

---

# Mission Planner - Titan Dynamics Edition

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

This fork implements every feature we've always yearned for with considerable UI/UX upgrades, a reworked HUD, a real-time 3D map with vehicle rendering (and ADSB), an overhauled parameter editor and tab layout, a Betaflight-style motor setup, USB auto-connect, offline map packs for air-gapped planning, a one-click fixed wing autoland sequence, several aircraft flown from one ground station with a stacked orbit command, and dozens of large improvements throughout the app.

**See [CHANGES.md](CHANGES.md) for the full list of features and fixes added in this fork.**

---

## Installation

### Windows (Recommended)

Grab the latest installer from [Releases](https://github.com/Titan-Dynamics/TitanPlanner/releases/latest). The app will notify you on updates from then on.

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
