# TitanPlanner-zh-CN 发布规范补充

与 [通用发布规范](RELEASING.md) 和 [本仓自动化说明](AUTOMATION.zh-CN.md) 一起使用。本页约定 Windows 发行页的写法和原包名称。实际发布仍须另获授权，使用对应分支已验收的原包。

## 1. 标题与修订顺序

`TitanPlanner 中文版 v{程序版本} · {YYYY-MM-DD HH:mm} · {渠道} · R{序号}`

- 时间取 GitHub `published_at`，统一换算成北京时间（UTC+8）。预填预计时间，发布时按实际时间校准。提交、构建和编辑时间不参与排序。
- 渠道取“稳定版”“开发预发布（常规开发线）”或“开发预发布（上游优先）”。按实际来源和发布状态填写，提交 SHA 放在正文。
- 同一程序版本的公开 Windows 软件发布共用一条序列。按首次公开时间从早到晚计为 `R1`、`R2`……，同秒按 Release ID 升序。首次采用时计入历史发布，之后取同版本已用最大序号加一。新程序版本从 `R1` 开始。撤下的序号不复用。
- 一个 Release 的 MSI 和 ZIP 合计一次。草稿、地形包、单独的 Git 标签、重试构建和文案修订不占号。序号只用于标题，不改变程序版本、SemVer、Git 标签、安装器升级顺序或附件名。

以下示例按历史发布时间换算，仅演示格式，旧标题原样保留。

```text
TitanPlanner 中文版 v1.3.83 · 2026-10-07 17:29 · 稳定版 · R1
TitanPlanner 中文版 v1.3.83 · 2026-12-16 11:56 · 开发预发布（常规开发线） · R8
TitanPlanner 中文版 v1.3.83 · 2026-12-20 12:43 · 开发预发布（上游优先） · R9
```

## 2. 分支、版本与标签

| 来源 | 发布范围 |
| --- | --- |
| `zh-CN` | 稳定维护。正式版须符合正式验收要求并核对实际发布标记。稳定线生成的测试包仍标为“测试预发布（稳定维护线）”。 |
| `zh-CN-dev`、`integration/upstream-first` | 常规开发线和上游优先线分别构建、验收及手动晋级。开发预发布设置 `prerelease=true`、`Latest=false`。 |
| `integration/compact-first`、`l10n/*` | 整合对照与专项维护。成果进入相应发布线后，按该线实际原包写说明。 |
| `Titanmain`、`missionmain` | 分别精确镜像 TitanPlanner、Mission Planner 的官方 `master`。仅快进，不写汉化、流程或文档。上游改写历史时停止并报告。 |

直接上游是 [Titan Dynamics 的 TitanPlanner](https://github.com/Titan-Dynamics/TitanPlanner)，保留两套简中资源及其归属。`zh-CN-dev` 接收 Titan 源码更新，不直接混入 Mission Planner 主线。经验证的稳定晋级使用普通合并。稳定维护后由现有流程把稳定历史同步到开发线，冲突按普通合并处理。`release-policy-state` 保存发布状态，旧 `master` 仅按现有兼容入口处理。其他专项使用 `docs/`、`fix/` 等分支。

- 程序版本读取 `MissionPlanner.csproj` 的 `Version`，核对 `AssemblyFileVersion` 和 `build-info.json`。保留原编号。上游四段版本、Windows 文件版本、依赖版本及 MSI 升级版本分别记录。
- 稳定线原包标识为 `v{程序版本}-zh2-{commit12}`，常规开发线及历史上游优先预发布为 `v{程序版本}-zh2-dev-{commit12}`。`commit12` 为已验完整源码 SHA 的前 12 位。前一种形式曾用于正式版及测试版，渠道以发布记录为准。
- 这些带连字符的标识按 SemVer 属于先行版本，提交前缀没有时间顺序。上游优先线按[衍生版本映射](docs/releases/upstream-first.json)在外层 `build-info.json` 单列 `distribution_version=X.Y.Z-zh2-dev-upstream.N`。标签加 `v`，正文在程序版本旁并列衍生预发布版本。标题仍按程序版本计数。
- 衍生核心版本按兼容性分级。离线查询和目录展开命令属于兼容新增能力，按次版本递增。同核心、同渠道的候选内容改变时递增正整数 N，不复用已发编号。仅复核同批原件或修订文案时保留原号。晋级前核对已验提交中的映射、原件清单及既有标签。
- `v1.4.0-zh2-dev-upstream.1` 是已替代的历史误编号，永久保留该先行号，按其实际程序版本单列，不并入 1.3.83 序列。公开标签、旧附件和旧下载地址原样保留。

## 3. 正文模板

复制下列 Markdown，替换全部占位内容。首段写用户能感知的变化。保留真实限制，删除空项和重复说明。

````markdown
{本版适合谁，解决了什么问题。}

- 程序版本 {版本} · {渠道} · Windows {架构}
- 来源 `{分支}` · 标签 `{完整标签}` · [源码 `{完整提交 SHA}`]({提交链接})
- [原始构建]({运行链接}) · 工作流提交 `{工作流 SHA}`

## 本版变化
与 [上一对应版本]({发布链接}) 对比
- {本仓改进、影响的界面或行为、兼容性变化}
- {上游发布后实际纳入的差异及对应提交范围}

## 安装与兼容
- MSI 安装版适用于{系统及运行库要求}。{安装或升级步骤、签名情况}
- 将 ZIP 便携版完整解压到新目录，运行 MissionPlanner.exe。
- {语言选择、旧配置、插件及文件格式的适用范围或迁移办法}

## 已知问题
- {受影响的条件、表现、可用的临时处理方法和问题链接}

## 验证范围
{实际系统、包格式、入口及结果。列明通过、失败、跳过和未测项，区分离线、仿真和实体设备。}

## 下载校验
用同一发布的 SHA256SUMS 核对所下载的文件。构建信息见 build-info.json。
- TitanPlanner-zh-CN.msi · {字节数} 字节 · SHA-256 `{完整摘要}`
- TitanPlanner-zh-CN.zip · {字节数} 字节 · SHA-256 `{完整摘要}`

## 上游发行说明
[{上游项目及版本}]({原发布页}) · 标签提交 `{完整 SHA}` · 实际基线 `{完整 SHA}`

{对应上游 Release 正文全文，保留标题、贡献者、归属、许可、警告和链接含义。}
````

### 上游正文选取

从实际源码基线查找对应的 Titan 正式发布，核对标签解引用后的提交。恰好落在发行提交时直接用该版。基线在发行之后时保留最近可确认的对应发行全文，将后续实际纳入的变更单列。选择性同步要列出实际采用的范围。

例如 Titan 提交 [`77adcfd54`](https://github.com/Titan-Dynamics/TitanPlanner/commit/77adcfd54ff309d42f6acf8c66ccc6d20751811f) 对应 [TitanPlanner 1.3.9846.2148](https://github.com/Titan-Dynamics/TitanPlanner/releases/tag/TitanPlanner-1.3.9846.2148)，其正文含 Mission Planner 更新。[`399939a98` 对应的 1.3.9810.11050](https://github.com/Titan-Dynamics/TitanPlanner/releases/tag/TitanPlanner-1.3.9810.11050) 适用于另一基线。不能仅凭程序均显示 1.3.83 就复用上次正文。

Titan 正文中的 Mission Planner 部分原样保留。若另有独立采用的 Mission Planner 发布，再按实际来源附该版全文。仅有共同程序版本时不重复拼接。上游没有对应发布时，说明实际提交并查找相应公告或变更记录。转载依据不足时注明限制并提供来源和摘要。仅作背景的上游 Issue、PR 使用 `https://redirect.github.com/…` 单向链接。

## 4. Windows 原包

同一次发布固定四个附件。名称区分大小写，版本、日期、修订号和提交前缀均不拼入文件名。

| 文件名 | 内容 |
| --- | --- |
| `TitanPlanner-zh-CN.msi` | Windows 安装版 |
| `TitanPlanner-zh-CN.zip` | Windows 便携版 |
| `SHA256SUMS` | ZIP 和 MSI 各一行，格式为完整 SHA-256、两个空格、实际下载名 |
| `build-info.json` | 本仓原包溯源记录，含源码提交、程序版本、文件名、大小和 SHA-256 |

[TitanPlanner](https://github.com/Titan-Dynamics/TitanPlanner/releases/tag/TitanPlanner-1.3.9846.2148) 使用固定的 `TitanPlanner-Installer.msi`、`TitanPlanner.zip` 和 `checksums.txt` 等文件。[Mission Planner 1.3.83](https://github.com/ArduPilot/MissionPlanner/releases/tag/MissionPlanner1.3.83) 使用 `MissionPlanner-1.3.83.msi` 和 `MissionPlanner-1.3.83.zip`。本仓沿用上表的汉化包名。历史下载按原清单校验，GitHub 自动生成的源码压缩包不计入四个附件。

## 5. 发布前后核对

1. 核对相应分支的 [发布工作流](.github/workflows/promote-release.yml)、[原包清单](scripts/ci/release_artifacts.py) 和 [上游说明来源](docs/releases/upstream-sync.md)。稳定线与两条开发线共用[标题和正文生成脚本](scripts/ci/publish.py)。脚本从已验提交的说明文件提取本版变化和完整上游正文，补入构建信息、安装说明和校验值。核对实际附件和验证结论，避免重复写入。
2. 只提升同一构建、同一源码的已验原包。开发预发布按 `ZIP摘要:MSI摘要` 提交验收值。当前三条线的脚本都设置 `--prerelease` 和 `--latest=false`。核对渠道和标题中的北京时间。只有本次新建的发行可按首次公开时间校准标题，已有标签重试时只读核验。
3. 在获准的发布流程内核对最终标题、公开时间、标签指向、预发布及 Latest 状态，重新下载四个附件，比对大小、摘要和来源。保留旧版本，不覆盖已公开的制品。
