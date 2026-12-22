# 上游同步、验证与发布

[发布标题、原包名称及说明模板](RELEASING.repository.zh-CN.md) · [分支和版本索引](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/issues/345#分支索引)

默认分支 `zh-CN` 管理定时任务。常规开发线 `zh-CN-dev` 和主工作线 `integration/upstream-first` 分别验收、分别提升 Windows 开发预发布。各自使用本分支的原始构建和校验值。

[默认分支的自动化说明](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/blob/zh-CN/AUTOMATION.zh-CN.md)记录实际生效的计划。两个镜像各自从官方 `master` 快进并回读提交，均在 GitHub 托管运行器上执行。

| 北京时间 | 独立任务 | 目标 |
| --- | --- | --- |
| 11:07 | [TitanPlanner 镜像](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/actions/workflows/sync-titanplanner-mirror.yml) | `Titanmain` |
| 11:17 | [TitanPlanner 源码合并](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/actions/workflows/sync-source-only.yml) | `zh-CN-dev` |
| 11:37 | [Mission Planner 镜像](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/actions/workflows/sync-missionplanner-mirror.yml) | `missionmain` |

镜像更新不合并源码，也不发布。当前 `integration/upstream-first` 的汉化和界面改动在定向验收后单独合入。Windows 构建入口为 `main.yml`。

- 同步使用工作流提交中的脚本准备候选。工作流、发布策略、`scripts/ci` 和 `scripts/localization` 的变化均须人工审阅，复用候选同样检查。独立只读作业按候选 SHA 检出并执行轻量验证，检出不保留凭据。写入作业只取准备阶段记录的两个 SHA，复核保护路径及开发分支起点后普通快进。冲突、上游自动化策略改动或并发主分支更新均停止，不强推、不覆盖用户提交。冲突或策略改动只报告路径，绝不推送携带未审阅工作流的原始上游提交来创建候选。
- 手动选择 `check-releases` 时只识别新建且正式发布的 `TitanPlanner-<四段版本>` GitHub Release。`development-build`、draft、prerelease、单纯新 tag 或上游 HEAD 变化均不会启动自动重型构建。
- 2026-10-20 14:06:15 UTC 已存在的 Release ID 记为基线，包括当时最新的 `TitanPlanner-1.3.9789.1792`；不补建历史发布。每个后续 Release 固定其 ID、tag 的 peeled commit、下游补丁起点/提交/摘要与组合后的源码 SHA。源码在构建作业内组装，不推送生成的工作流改动，也不拿上游当前 HEAD 冒充已发布源码。
- 源码组装器取自本次工作流的固定提交，重试仍使用首次记录的 manifest、下游控制文件和源码 SHA。Git 对象输入固定为 UTF-8/LF 字节；Windows 与 Linux 均运行轻量源码身份回归，源码或补丁摘要不匹配仍立即停止。
- Windows 候选仍须通过两套中文资源、翻译运行、GUI/离线回归、Release/Debug 构建、依赖审计、ZIP 与 MSI 安装/修复/卸载及个人数据保留检查。Linux 候选仍执行原生构建与运行依赖测试。成功后保留原始工件及 SHA-256 证据，不在提升时重建。
- 当前正式上游候选的自动发布明确阻塞：组合源码尚无经过审阅的远端不可变提交锚点和发布版本/说明映射。通过构建不等于已经发布；不能以下载附件或重建代替该缺口。`verify-release-candidate.yml` 可核验原 run、源码与工件，但会明确失败退出以报告该阻塞。

## 开发线 PR：按改动选测

- 文档或译文：检查变更内容；资源改动执行相关资源校验。纯文字改动不额外等待本机构建、全量 GUI 或安装包。
- 局部显示或布局：运行相关专项测试；涉及可达性或显示效果时，只复查受影响页面和常用窗口尺寸。品牌链接专项检查按既有路径条件在 PR 上运行；普通功能分支 push 不重复跑，主线与手动入口保留。
- 行为、参数写入或飞控交互：做相关离线回归，保留已有安全断言；验证必要的无副作用和正常路径，不用文字/UI 检查替代。发布候选仍按下述原有 Windows、Linux、GUI 与打包流程完整验证。

## 三个独立的手动入口

1. 同步：手动运行 `sync-upstream.yml`，默认 `action=sync`，只同步。`check-releases` 才额外识别新正式发布；`retry_release_id` 仅重试已失败的新发布，不补建历史。只更新 `missionmain` 时，手动运行 `sync-missionplanner-mirror.yml`。
2. 构建：在目标提交所在分支运行 `main.yml` 或 `linux.yml`；不会同步或发布。Android/macOS 与地形打包仍是独立手动入口，不进入 Windows 发布链。
3. 稳定线发布：`promote-release.yml` 填写成功的手动 `main.yml` run ID 和精确 40 位 source SHA。只接受本仓 `zh-CN`（兼容旧 `master`）的成功手动构建、完整 Windows 检查及匹配 run/attempt/source/workflow 的原始工件与摘要，拒绝 PR、旧 push 或其他仓库工件。直接提升已验 ZIP/MSI，不编译、不重打包、不移动主分支、不覆盖既有 tag/附件。成功候选必须仍是对应稳定线的祖先；没有新版本时不创建重复发布。

开发预发布是独立手动入口。在 `zh-CN-dev` 或 `integration/upstream-first` 上验收一次成功的手动 `main.yml` Windows 原包后，在该分支运行 `promote-release.yml`，填写原 run ID、40 位源码 SHA 和实机验收的 `ZIP的SHA-256:MSI的SHA-256`。工作流核对开发线历史、同次 Windows 检查、归档摘要、逐文件证明和验收摘要，直接发布原 ZIP/MSI，不重打包。两条线只能提升各自的工件。`zh-CN-dev` 沿用 `v<程序版本>-zh2-dev-<源码前12位>`。上游优先线按[衍生版本映射](docs/releases/upstream-first.json)生成 `vX.Y.Z-zh2-dev-upstream.N`，晋级时核对已验提交与原包清单的 `distribution_version`。发布说明标明来源分支，仅作预发布且不设为 Latest。不移动任何分支，不修改原有稳定线及上游自动规则。

稳定线发布保留不可变 `v<程序版本>-zh2-<源码前12位>` tag 和现有预发布分类。构建作业只读，写入 ledger、同步或手动发布的作业独立授予所需权限。仅两个独立镜像工作流使用既有 `upstream-mirrors` 环境和专用密钥处理 API 权限不足的快进。回读不符或历史分叉会失败，回读一致后上游再次正常快进则留待下一次同步。

成功识别记录保存在独立 `release-policy-state` 分支，不移动产品分支。失败自动重试最多三次且沿用原固定来源；成功记录去重。移动/重命名/撤回或重复使用的上游 Release/tag 会停止。并发队列不取消正在运行的工作。GitHub 的定时运行可能延迟或因仓库长期不活跃被停用。

## 本地复现

在 Windows 的 VS Code 终端中，使用 .NET 8 SDK、Git 和 Python 3.12：

```powershell
python scripts/localization/verify_zh_hans.py
python -m unittest discover -s scripts/ci/tests -v
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/localization/build_windows.ps1 -OutputDirectory D:\TitanPlanner-test
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ci/test_windows.ps1 -BuildDirectory D:\TitanPlanner-test -ResultsDirectory D:\TitanPlanner-test-results
```

界面探针默认要求非交互会话，避免显示测试窗体干扰正在操作的桌面；GitHub 托管测试环境通过 `CI=true` 明确标识。需要插拔飞控并扫描串口的上游测试标记 `Hardware`，自动流程明确排除，实机验证时单独运行。网络相关上游测试标记 `Network`，可给 `test_windows.ps1` 加 `-IncludeNetwork` 单独运行，外部服务中断不会被误报为离线单元测试通过。

发布打包从干净构建目录生成，排除用户配置、航迹日志和地图缓存；包含两套中文卫星程序集及原生依赖。MSI 使用独立的 UpgradeCode，不替换上游 Mission Planner；产品版本随工作流运行编号递增，降级被阻止。ProductCode 由源码 SHA 和 MSI 版本共同确定，两者都相同的重试保留原标识。安装包不自动安装驱动或启动飞控软件。应用内更新入口指向本仓库 Releases，避免上游二进制覆盖中文改动。

## 发布版本命名

MSI 和 ZIP 沿用固定附件名 `TitanPlanner-zh-CN.msi/zip`，以不可变 tag 区分版本，发布标题和标签同步携带程序版本。版本自动读取 `MissionPlanner.csproj`，并与 `AssemblyFileVersion` 核对，不使用依赖包版本；不一致时停止打包。`BUILD-INFO.json` 和 `build-info.json` 同时记录版本与提交。MSI 内部用于升级排序的安装器版本仍随工作流编号递增，并单独记为 `msi_version`。历史发布名称保持不变。

稳定维护线仅生成测试预发布。两类晋级入口都读取已验源码提交的 `docs/releases/upstream-sync.md`，保留本仓变更和“上游发行说明”下的原文。晋级前核对实际基线和原文，不在本仓变更中重复添加自动生成的安装、校验和构建信息。标题按同版本已公开记录及已用最大 R 序号续排，只对刚创建的发行按北京时间校准。若撤下最高序号的发行，须先在 `scripts/ci/publish.py` 的 `RESERVED` 保留该版本的已用上限。两类预发布均不设为 Latest。重试须核对原标签和四个附件、正文中的来源分支、构建链接及工作流提交、按实际发布时间换算的标题与渠道，并回读 Latest。旧格式缺少必要信息、跨线同标签、校准失败或其他不一致均停止，交人工复核，不改历史。

## 规范入口

发布前读取 [RELEASING.md](RELEASING.md) 和 [RELEASING.repository.zh-CN.md](RELEASING.repository.zh-CN.md)。规范文件不改变上述同步、构建或发布行为，也不替代相关操作授权。
