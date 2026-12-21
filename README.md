# TitanPlanner-zh-CN

基于 Titan Dynamics 维护的 Mission Planner，提供 Windows 地面站的增强简中界面，并保留上游简中和英文。

**上游优先 · 主工作分支**　`integration/upstream-first`<br>
以 Titan 的 221 笔原始更新为基础，合入首轮 20 笔汉化提交和后续兼容修复。日常集成和 Windows 整包回归在本线进行。

| Windows 64 位 | 版本与说明 | MSI | ZIP |
| --- | --- | --- | --- |
| 正式版 | [`v1.3.83-zh2-332bb8ac9356`](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/releases/tag/v1.3.83-zh2-332bb8ac9356) | [安装包](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/releases/download/v1.3.83-zh2-332bb8ac9356/TitanPlanner-zh-CN.msi) | [便携包](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/releases/download/v1.3.83-zh2-332bb8ac9356/TitanPlanner-zh-CN.zip) |
| 上游优先预发布 | [`v1.3.83-zh2-dev-d1497f649331`](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/releases/tag/v1.3.83-zh2-dev-d1497f649331) | [安装包](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/releases/download/v1.3.83-zh2-dev-d1497f649331/TitanPlanner-zh-CN.msi) | [便携包](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/releases/download/v1.3.83-zh2-dev-d1497f649331/TitanPlanner-zh-CN.zip) |

运行 MSI 安装，或完整解压 ZIP 后启动 `MissionPlanner.exe`。在设置中选择 **中文(简体)2** 启用增强汉化，或选择 **中文(简体)** 使用上游简中。保存后重启。

上表预发布对应 [d1497f649331](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/commit/d1497f6493312b33729fb826a45679b0b5e66682)，包含 DroneCAN、MAVLink 镜像、警报管理器和日志工具的中文改进。详见[界面跟踪 #11](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/issues/11)。

[模拟页](docs/sitl-location-presets.zh-CN.md) · [参数搜索](docs/parameter-descriptions.zh-CN.md) · [消息回放](docs/firmware-message-display.zh-CN.md) · [中文语音](docs/firmware-speech.zh-CN.md) · [本线更新](docs/releases/upstream-sync.md)

[使用与构建](README.zh-CN.md) · [全部版本](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/releases) · [分支索引](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/issues/345) · [许可](COPYING.txt)

**TitanPlanner** [![TitanPlanner 前进](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/compact-Titanmain-ahead.svg?source=official-master)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/Titan-Dynamics:master...integration/upstream-first) [![TitanPlanner 落后](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/compact-Titanmain-behind.svg?source=official-master)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/integration/upstream-first...Titan-Dynamics:master)　**Mission Planner** [![Mission Planner 前进](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/compact-missionmain-ahead.svg?source=official-master)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/ArduPilot:master...integration/upstream-first) [![Mission Planner 落后](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/compact-missionmain-behind.svg?source=official-master)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/integration/upstream-first...ArduPilot:master)

分别与两项目官方 `master` 比较独有提交数，含合并提交。点击数字查看差异，或查看[统计时间](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/dual-upstream.svg?source=official-master)。

---

下文完整保留 [Titan Dynamics 上游 README · `77adcfd54`](https://github.com/Titan-Dynamics/TitanPlanner/blob/77adcfd54ff309d42f6acf8c66ccc6d20751811f/README.md)，其中的平台、安装和下载说明适用于上游项目。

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
