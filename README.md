# TitanPlanner-zh-CN

**参数说明** · `l10n/21-parameters`　长期维护参数说明、中文搜索、版本匹配与英文回退。进度见 [#21](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/issues/21)。 本轮参数搜索与资料匹配的验收结果见[上游优先分支](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/tree/integration/upstream-first)。

在 [Windows 发布页](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/releases)选择 MSI 安装，或完整解压 ZIP 后运行 `MissionPlanner.exe`。在设置中选择「中文(简体)2」启用增强汉化，选择「中文(简体)」使用原版简中，保存后重启。

[使用与构建](README.zh-CN.md) · [分支与标签](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/issues/345) · [发布说明](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/releases)

TitanPlanner [![TitanPlanner 本线前进](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/21-parameters-Titanmain-ahead.svg?source=official-master)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/Titan-Dynamics:master...l10n/21-parameters) [![TitanPlanner 本线落后](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/21-parameters-Titanmain-behind.svg?source=official-master)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/l10n/21-parameters...Titan-Dynamics:master)　Mission Planner [![Mission Planner 本线前进](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/21-parameters-missionmain-ahead.svg?source=official-master)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/ArduPilot:master...l10n/21-parameters) [![Mission Planner 本线落后](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/21-parameters-missionmain-behind.svg?source=official-master)](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/compare/l10n/21-parameters...ArduPilot:master)

前进与落后按本分支和各自官方 `master` 的独有提交数计算，包含合并提交。点击数字查看差异。[各线统计与更新时间](https://raw.githubusercontent.com/reliable-ly0411/TitanPlanner-zh-CN/readme-upstream-status/dual-upstream.svg?source=official-master)

---

以下为 [Titan Dynamics 上游 README（`399939a98`）](https://github.com/Titan-Dynamics/TitanPlanner/blob/399939a98eaf9f31ee2ae1d003f918419838025b/README.md) 原文，平台和安装说明适用于上游。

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

This fork implements every feature we've always yearned for with considerable UI/UX upgrades, a reworked HUD, a real-time 3D map with vehicle rendering (and ADSB), an overhauled parameter editor and tab layout, a Betaflight-style motor setup, USB auto-connect, offline map packs for air-gapped planning, and dozens of large improvements throughout the app.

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
