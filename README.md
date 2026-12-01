字段选择弹窗在深浅主题下保持分组标题与数值可读，字段名称、数值和布局不变。

增强简体中文在 HUD 和调参曲线的字段选择器中显示「搜索」，飞行数据的「调参」开关带有中文提示。

飞行数据状态页恢复上游的横向浏览：每列从上往下排，横向空间足够时显示更多列，其余列可左右滚动查看。

飞行数据状态页相邻列靠拢，普通数值刷新时列位置保持稳定；较长参数名可悬停查看全文。

飞行数据状态页按实际显示的参数名和值计算列宽，进一步缩小相邻列间距。

飞行数据状态页按可用宽度排列多列，参数值紧跟名称；窗口过窄时仍可单列滚动。

Windows 紧凑窗口中的飞行数据操作页可使用内部滚动条查看下方控件。

规划航点表按显示缩放和换行文字调整表头高度。

Enhanced Chinese includes bilingual Copter and Plane/QuadPlane parameter descriptions, including OSD, telemetry and diagnostic descriptions in 4.7.2 and 4.7.3, version-scoped offline metadata, and Chinese search. Copter, Plane/QuadPlane, Rover, Sub and Tracker 4.7.2 include reviewed serial protocol and baud-rate descriptions. Rover and Tracker 4.7.2 also include bilingual log backend and read-only sensor diagnostics. Tracker 4.7.1 includes reviewed MAVLink message-rate and option descriptions across 32 channels. Selected Rover and Tracker releases include bilingual explanations for link identifiers, global options, battery monitoring, servo output, inertial sensors, attitude reference, EKF3 input sources, compasses, GPS receivers, CAN bus and backend configuration, and RC input and signal-quality settings. See [scope, sources and validation](docs/parameter-descriptions.zh-CN.md); unsupported or changed descriptions retain English.

# TitanPlanner-zh-CN

> **中文双版本：** 保留“中文(简体)”并提供增强“中文(简体)2”。本仓库使用独立 .NET SDK 构建 Windows 程序，普通同步只运行轻量检查，新上游正式发布才自动构建候选，发布另受不可变源码与工件门禁约束；参见 [中文使用说明](README.zh-CN.md) 与 [上游同步及发布流程](AUTOMATION.zh-CN.md)。增强版在飞行数据的辅助功能下拉中为已核对的固件选项提供中英双语。下文保留上游项目介绍。

增强简体中文支持飞行数据地图右键「修改图标说明」及其输入提示。地形色条在缩放滑条左侧显示，在紧凑窗口也能查看两端刻度。

增强简体中文的频谱图以 X、Y、Z 标注三个轴的图表。

## 双上游差异

`ahead` / `behind`：汉化分支相对上游镜像领先 / 落后的提交数。

由 GitHub Actions 更新，状态文件保存在独立分支，不计入比较。徽章由 Shields.io 渲染；大数可能缩写，点击可查看 GitHub 精确比较。若徽章加载失败，可查看[备用状态图](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/dual-upstream.svg)。

| 汉化线 | 相对 TitanPlanner 镜像 | 相对 MissionPlanner 镜像 |
| --- | --- | --- |
| 稳定 `zh-CN` | [![zh-CN 相对 Titanmain 领先](https://img.shields.io/github/commits-difference/reliable-ly0411/TitanPlanner-zh-CN?base=Titanmain&head=zh-CN&label=ahead&color=blue)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/Titanmain...zh-CN) [![zh-CN 相对 Titanmain 落后](https://img.shields.io/github/commits-difference/reliable-ly0411/TitanPlanner-zh-CN?base=zh-CN&head=Titanmain&label=behind&color=orange)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/zh-CN...Titanmain) | [![zh-CN 相对 missionmain 领先](https://img.shields.io/github/commits-difference/reliable-ly0411/TitanPlanner-zh-CN?base=missionmain&head=zh-CN&label=ahead&color=blue)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/missionmain...zh-CN) [![zh-CN 相对 missionmain 落后](https://img.shields.io/github/commits-difference/reliable-ly0411/TitanPlanner-zh-CN?base=zh-CN&head=missionmain&label=behind&color=orange)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/zh-CN...missionmain) |
| 开发 `zh-CN-dev` | [![zh-CN-dev 相对 Titanmain 领先](https://img.shields.io/github/commits-difference/reliable-ly0411/TitanPlanner-zh-CN?base=Titanmain&head=zh-CN-dev&label=ahead&color=blue)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/Titanmain...zh-CN-dev) [![zh-CN-dev 相对 Titanmain 落后](https://img.shields.io/github/commits-difference/reliable-ly0411/TitanPlanner-zh-CN?base=zh-CN-dev&head=Titanmain&label=behind&color=orange)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/zh-CN-dev...Titanmain) | [![zh-CN-dev 相对 missionmain 领先](https://img.shields.io/github/commits-difference/reliable-ly0411/TitanPlanner-zh-CN?base=missionmain&head=zh-CN-dev&label=ahead&color=blue)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/missionmain...zh-CN-dev) [![zh-CN-dev 相对 missionmain 落后](https://img.shields.io/github/commits-difference/reliable-ly0411/TitanPlanner-zh-CN?base=zh-CN-dev&head=missionmain&label=behind&color=orange)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/zh-CN-dev...missionmain) |

- “本线新增”与“镜像侧新增”分别查看双方独有提交；文件差异以共同祖先为起点。
- 统计包含功能、汉化和维护提交；MissionPlanner 对比还包含 TitanPlanner 自身改动。
- 镜像按[同步流程](AUTOMATION.zh-CN.md)定时或手动更新，进度见 [Actions](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/actions)。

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

In PLAN, Ctrl+M opens paired, read-only 2D and 3D views of the current plan. See the [offline elevation setup](docs/local-plan-preview.zh-CN.md).

This fork implements every feature we've always yearned for with considerable UI/UX upgrades, a reworked HUD, a real-time 3D map with vehicle rendering (and ADSB), an overhauled parameter editor and tab layout, a Betaflight-style motor setup, USB auto-connect, offline map packs for air-gapped planning, and dozens of large improvements throughout the app.

**See [CHANGES.md](CHANGES.md) for the full list of features and fixes added in this fork.**

Ground Station Settings provides independent window icon and startup image controls. On supported Windows MSI installations, the Start menu shortcut follows the selected window icon.

On compact Windows screens, the default flight-data HUD leaves room for Actions, Messages and Status without moving the HUD/map divider. In enhanced Simplified Chinese, the HUD shows 模式未知 above Unknown before a flight mode is available.

Enhanced Simplified Chinese localizes the API sharing prompts and the CAN and BIN log file pickers opened from the Flight Data map menu.

The Map & Display section in Ground Station Settings has a GDI+ option for the flight-data HUD. Restart the application after changing the option.

---

Flight Data Messages shows live PX4 structured events and can replay them with [matching local firmware metadata](docs/firmware-message-display.zh-CN.md#px4-结构化事件离线回放). An event without verified metadata appears by ID and original severity.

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


## 分支导航 / Branches

- `Titanmain`：TitanPlanner 上游 `master` 精确镜像。
- `missionmain`：MissionPlanner 上游 `master` 精确镜像。
- `zh-CN`：汉化稳定维护线；分支存在不代表其中每个提交均已发包。
- `zh-CN-dev`：汉化开发与上游合并候选；验收后推进稳定线。
- `master`：迁移兼容历史；`release-policy-state`：发布状态记录，非产品分支。

镜像不含本仓改动。定时同步先刷新镜像，再检查开发线；不自动将开发候选升级为稳定版。详见 [分支和发布规范](RELEASING.repository.zh-CN.md)。
