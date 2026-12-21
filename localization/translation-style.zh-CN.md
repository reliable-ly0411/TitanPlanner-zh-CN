# 中文界面用语

增强简体中文（界面语言“中文(简体)2”）按用途选择显示形式，不统一追加英文。

| 用途 | 形式 | 示例 |
| --- | --- | --- |
| 常用操作、菜单、状态和完整提示句 | 直接中文 | 下载、保存布局、未连接 |
| 用户需要与飞控文档、日志或参数表逐字对应的标识 | 原文（中文） | `ARSPD_TYPE（空速计类型）`、`DO_SET_SERVO（设置舵机输出）` |
| 普通用户任务中的专业概念，需要兼顾理解和检索 | 中文（原文） | 软件在环仿真（SITL）、返航（RTL） |
| 型号、协议名称、单位、数值、轴名、文件路径 | 保留原文 | Pixhawk 6C、MAVLink、mAh、X/Y/Z |

双语只用于显示层。实际参数键、枚举值、命令号、文件名及持久化配置键不能翻译。
同一个英文词在不同场景可能含义不同，应使用上下文词条。例如高度基准中的 Frame 不等同于机架。

## 空间与一致性

- 按钮优先使用短中文；双语解释放在宽标签、下拉列表或工具提示中，不能为凑字数删掉警告含义。
- PID 的 P/I/D、FLTT/FLTE/FLTD 等窄列保留符号，在工具提示解释；不把长中文强塞进原有窄列。
- 组合句使用带占位符的完整模板，保留数值格式及变量，不对用户输入或协议数据做字符串替换。
- 原版 `zh-Hans` 不改；词典和生成器维护增强 `zh-CN` 资源。
- 验收需覆盖语言切换、最小窗口、常用缩放比例及动态创建界面。静态资源检查不能证明全部界面已经翻译。

## 快捷键帮助

设置页用 `localization/zh-Hans/code-translations.json` 中的 `Shortcut heading: ` 查标题和适用页面，用 `Shortcut help: ` 查说明。前缀后接英文原文，包括原有大小写和标点。中文2在标题中用斜线分隔中英文，在说明中分行显示。其他语言或缺少词条时显示原文。按键组合沿用 `KeysText`，显示文本不参与快捷键匹配。

改词条后运行 `python3 scripts/localization/build_ui_catalog.py` 生成资源，再运行 `python3 scripts/localization/verify_zh_hans.py` 和 `dotnet run --project MissionPlannerTests/Localization/Localization.csproj`。隔离布局测试见 [重复打开设置页](../MissionPlannerTests/ShortcutLayout/README.md) 和 [窄窗口](../MissionPlannerTests/ShortcutStockWidth/README.md)。两个测试用 Mono 的 System.Web.Extensions 从词库读取样例，实际卫星资源由本地化测试逐条核对。
