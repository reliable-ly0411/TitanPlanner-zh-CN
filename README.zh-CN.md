# TitanPlanner-zh-CN 使用与构建

`zh-CN-dev` 保留常规开发历史及独立的上游合并流程。[上游优先线](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/tree/integration/upstream-first)的 Windows 预发布单独构建。 [分支和版本索引](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/issues/345#分支索引) · [Windows 发布规范](RELEASING.repository.zh-CN.md)

本仓库基于 [TitanPlanner](https://github.com/Titan-Dynamics/TitanPlanner)，提供原版简体中文和增强简体中文。项目来源、许可和双上游比较见 [README](README.md)。

## 安装与更新

到 [Releases](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/releases) 选择 Windows 版本。正式版和开发预发布分开；对应版本的改动、验证范围和已知问题见该次发布说明。

- **MSI 安装版**：适用于 64 位 Windows，需要 .NET Framework 4.7.2 或更新版本。安装到当前用户的 `%LOCALAPPDATA%\Programs\TitanPlanner-zh-CN`，并添加开始菜单入口。通过 Windows 设置卸载时保留个人配置和日志。
- **ZIP 便携版**：将整个 ZIP 解压到新目录，再运行 `MissionPlanner.exe`。不要只复制 EXE。
- 两种包都包含两套中文资源。要验证下载完整性，请对照该次发布提供的 `SHA256SUMS`。

## 使用中文

在「中文(简体)2」下，打开「地面站设置 → 键盘快捷键」可对照中英文说明。在「地面站设置 → 语音合成」中，可按名称和语言区域区分已安装的 Windows 中文音色。开启语音后，可在空闲时点「试听」。

增强简中里，通过「初始设置 → 可选硬件 → DroneCAN/UAVCAN」选择连接方式。按 `Ctrl+F`，在「输出与链路 → MAVLink 镜像」里查看类型、方向和输出日志。中文名称仅用于显示，协议字段、端口和已保存的连接设置保持原值。

增强简中下，PX4 参数表可以按中文名称搜索。悬停可区分固件说明、文档参考和键名释义。回放 TLog 时，消息列表保留原文，语音沿用原有等级和播报设置。

在「飞行数据 → 消息」里，右键选择「查询离线消息译文…」，可用英文原句或中文关键词查找参考译文。复制消息时保留时间、级别和原文。[查看附译和离线查询说明](docs/firmware-message-display.zh-CN.md)

在地面站设置中选择语言，保存后重启。首次启动且没有语言偏好时默认使用「中文(简体)2」；已有偏好不变。

- **中文(简体)**：保留上游原版简体中文。
- **中文(简体)2**：补充界面、设置、日志和提示的中文显示。参数键、协议字段及原始日志保持原样。

| 想了解 | 说明 |
| --- | --- |
| 参数说明、中文搜索与版本覆盖 | [参数说明](docs/parameter-descriptions.zh-CN.md) |
| 消息、离线回放和语音 | [消息显示](docs/firmware-message-display.zh-CN.md) · [语音播报](docs/firmware-speech.zh-CN.md) |
| 窗口图标、启动图及 Windows 快捷方式 | [外观设置](docs/desktop-appearance.zh-CN.md) |
| 规划页 `Ctrl+M`、二维和三维只读预览 | [本地计划预览](docs/local-plan-preview.zh-CN.md) |
| 仿真地点预设 | [地点与坐标来源](docs/sitl-location-presets.zh-CN.md) |
| 离线地形 | [独立中国区 30 米高程包](data/terrain/README.zh-CN.md) |

## 在 Windows 上从源码构建

需要 Git 和 .NET 8 SDK；维护翻译或运行 Python 检查时还需 Python 3.12。可以在 VS Code 的 PowerShell 终端运行，不需要安装 Visual Studio IDE。下例检出常规开发线。复现发布包请使用它对应的源码提交。

```powershell
git clone --branch zh-CN-dev https://github.com/reliable-ly0411/TitanPlanner-zh-CN.git
cd TitanPlanner-zh-CN
git submodule update --init --recursive
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/localization/build_windows.ps1
```

使用 `-OutputDirectory` 可把构建结果放到独立目录，`-DotNet` 可指定本地 SDK 路径。默认输出目录名沿用上游；主程序目标仍是 .NET Framework 4.7.2。

## 维护翻译

增强简中词典位于 `localization/zh-Hans/`，目录名沿用历史，实际生成目标是 `zh-CN`。不要修改上游原版 `zh-Hans` 资源。编辑词典后运行：

```powershell
python scripts/localization/update_zh_hans.py
python scripts/localization/build_ui_catalog.py
python scripts/localization/verify_zh_hans.py
```

同步和发布见 [自动化说明](AUTOMATION.zh-CN.md) 与 [分支和发布规范](RELEASING.repository.zh-CN.md)。问题和建议请提交到 [Issues](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/issues)；报告问题时附版本、复现步骤和相关截图。
