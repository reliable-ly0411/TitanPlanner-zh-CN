# 顶栏品牌标志

在「地面站设置 → 顶栏品牌标志」选择预设。顶栏品牌和窗口 ICO、启动图互相独立。全新配置和恢复默认均显示现有的「可靠的 ly0411」标志。所选预设即时刷新，随应用配置保存。恢复默认会保留已导入文件。

可为每个品牌导入自己的浅色、深色 PNG，最多 4 MiB、每边最多 1024 px。程序根据实际工具栏背景依次查找对应浅／深色的本地 PNG、不分色的本地 PNG（如 `px4.png`）和内置预设图。都无有效图像时，使用默认图和其左侧链接。图像按原比例放入固定预留区。

| 预设 | 内置图 | 预设图或本地图的左侧跳转 |
| --- | --- | --- |
| 可靠的 ly0411 | 原有本地化标志 | ArduPilot |
| ArduPilot | 官方普通标志，浅／深共用 | ArduPilot |
| TitanPlanner | 原版浅／深顶栏 PNG | Titan Dynamics |
| PX4 | PX4 Flight Review 随附的透明底标志 | PX4 |
| 奋斗者 MFE | 厂商 2021 年公开源码中的浅／深标志 | V4.4.4 中保留的 ArduPilot 跳转 |

右侧始终跳到 `https://github.com/reliable-ly0411`。品牌选择与设备连接互相独立。

- ArduPilot 使用 [官方文档库的原图](https://github.com/ArduPilot/ardupilot_wiki/blob/master/images/ardupilot_logo_large.png)，按该仓库的 [CC BY-SA 3.0](https://github.com/ArduPilot/ardupilot_wiki/blob/master/LICENSE) 著录。此可选跳转指向 ArduPilot 项目。商标使用条件见 [ArduPilot 商标说明](https://ardupilot.org/dev/docs/trademark.html)。
- TitanPlanner 复用仓库已有的 `TD_MP.png` 与 `TD_MP_light.png`。对应 [Titan Dynamics 原版顶栏取图](https://github.com/Titan-Dynamics/TitanPlanner/blob/399939a98eaf9f31ee2ae1d003f918419838025b/MainV2.cs#L1162) 和 [GPL-3.0](https://github.com/Titan-Dynamics/TitanPlanner/blob/399939a98eaf9f31ee2ae1d003f918419838025b/COPYING.txt)。
- MFE 标志来自 [厂商 2021-08-25 公开源码的 Resources 目录](https://github.com/makeflyeasy/Mission_Planner_VTOL_Survey/tree/0778602583a7993ca531a85eff8c1135dec68ae6/Resources)，按该项目的 [GPL-3.0](https://github.com/makeflyeasy/Mission_Planner_VTOL_Survey/blob/0778602583a7993ca531a85eff8c1135dec68ae6/COPYING.txt) 著录。浅色工具栏用较深的 `MFE1_暗.png`，深色工具栏用较亮的 `MFE1_亮.png`。两张 PNG 内容均与公开源码一致。浅色工具栏仅在内置图的白色「技术支持」字样下方绘制深色背景，以便阅读。
- PX4 预设采用 [PX4 Flight Review 原版透明 PNG](https://github.com/PX4/flight_review/blob/c1538037a51550d931fc00e57b0a845cf24c579b/app/plot_app/static/images/logo.png)，浅色和深色共用，按[同一提交的 BSD 三条款许可](https://github.com/PX4/flight_review/blob/c1538037a51550d931fc00e57b0a845cf24c579b/LICENSE.md)附带声明。内置图只用于识别项目。图下方的“PX4”和“GitHub”分别打开项目官网和维护者主页，可用键盘切换。自导入图片仍优先，沿用原有左右点击区。

MFE 链接来自另行核对的 [厂商 VTOL Survey V4.4.4 原包](https://fw.makeflyeasy.com/Mission_Planner_VTOL_Survey/)。安装包 SHA-256 为 `7b165c4965633e82785122afdfba7951d21bb43a85fd986e0eaeff2e59690c9e`，主程序 SHA-256 为 `9ba4db652ef9fc2058010310f7159412e809c69bd871f94a6ea94c4bf2b96ab0`。静态查证 `MainV2.MenuArduPilot_Click` 跳转为 `https://ardupilot.org/?utm_source=Menu&utm_campaign=MP`。V4.4.4 的主菜单另有「技术支持」按钮，简体中文资源是 80×80 的独立图标，按钮打开 `https://doc.makeflyeasy.com`。本仓内置预设继续使用著录的 2021 年品牌图。逐图来源和许可见随包附带的 `ToolbarBrand-NOTICE.txt`。
