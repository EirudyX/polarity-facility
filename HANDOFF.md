# 《极性失控》项目交接

## 接手先读

**第一关可在 Windows 上完整试玩。第二关《背面的站台》已完成 v0.1 策划和浏览器推演，Unity 灰盒尚未开工。** 当前协作基线是 [feature/last-train-v0.3](https://github.com/EirudyX/polarity-facility/tree/feature/last-train-v0.3)，Unity 版本为 `6000.3.25f1`。第一关整合提交为 `4a23985`，第二关策划提交为 `243c582`。本文后半段的旧版构建与记录仅供回查。

接手时先运行 `git status -sb`，确认分支与本地改动。首次拿工程可在空目录中运行以下命令，再用 Unity Hub 打开工程根目录，进入 `Assets/Scenes/LevelMenu.unity`。

```powershell
git clone --branch feature/last-train-v0.3 https://github.com/EirudyX/polarity-facility.git
```

### 给同学发什么

| 需求 | 发给对方 | 打开方法 |
| --- | --- | --- |
| 只讨论第二关 | [单文件阅读版](Docs/Level02/极性失控_第二关_背面的站台.html) | 下载后用浏览器打开，点「演示下一步」看完整路线。已内嵌策划、地图、翻站剖面与搭建说明，含解法 |
| 还想试玩第一关 | [第一关与第二关同学分享包](Build/极性失控_同学分享包.zip) | 完整解压后看「先读我.txt」。运行 Windows-FirstLevel 目录内的游戏，第二关单独打开 HTML |
| 要一起改工程 | 上方 GitHub 分支链接 | 先看本文件，再读 [搭建与验收](Docs/Level02/搭建与验收.md)。修改文案和地图时保留整个 Docs/Level02 目录的相对路径 |

`Build/` 与 `Logs/` 仅在出包电脑上存在，Git 不跟踪。分享包包含试玩和策划，工程源码从 GitHub 获取。后续改过策划或地图，重新导出单文件阅读版并更新分享包，避免同学拿到旧快照。

## 下一步 · 第二关《背面的站台》v0.1

[完整策划与解法](Docs/Level02/背面的站台.md) · [搭建与验收](Docs/Level02/搭建与验收.md) · [交互推演](Docs/Level02/环站推演.html) · [总图](Docs/Level02/环站总图.png) · [翻站剖面](Docs/Level02/翻站剖面.svg)

两球从 01 候车厅出发，在一张无缝大地图上自由选择工坊、转动三环、拼接三座桥，再回到起点。两人分别进入站台正反面，翻出脚下的 02 站台，接回列车。沿用《末班车》的钢蓝结构、青色导光、红蓝极性球和暖灯列车。七件藏品均可回头补拿，主线不依赖收集进度。初见 70–100 分钟是设计目标，尚未实测。

### 下一轮先搭 10–15 分钟的双人灰盒

1. 新建一张独立场景，建议名为 `BackPlatform`。用最终地图坐标搭南厅、外廊、三只简环和西侧吊秤坞、逆流渠。保留东塔与北钟的轮廓，用仅编辑器可见的开关模拟其余工程已完成。第一关继续用原来的场景、存档与输入规则。
2. 先关文字提示，做出“上球隔板牵下球过断轨，下球绕到侧槽反牵上球”的换手。两人交换角色再试。分开探索时避免沿用现有全局牵绳，跨层磁力仅在同一块透磁板两侧启用。
3. 两球异极分别入座，预览两环反向各转 90°，两人确认才执行。桥一旦落墩就由固定支承接管。转走两只环后，两人仍须能走回西桥。
4. 回南厅，从两面入笼，翻板绕水平轴转 180°，外环单独转半周。验证两球换层后都能回固定环廊。测试中途退出、单球坠落和读档，防止重复翻转或困住同伴。

### 建议三人分工

| 方向 | 首次交付 | 合作边界 |
| --- | --- | --- |
| 世界与镜头 | 根场景、三环预览、站台翻面、合屏与分屏 | 统一锚点、碰撞交接和美术基准，集中维护根场景 |
| 双球与机关 | 移动、换重、双面牵引、西坞与西渠 | 各机关用独立 Prefab，提供入座、离座、完成和复位事件 |
| 进度与内容 | 世界状态、临时调试入口、提示、存读档与回放 | 地图、演出和存档共用一份稳定状态，完成后再接东塔、编组和接车 |

**验收边界。** 环站推演已检查 174 个可达状态，均有通关路径。三工坊和三桥共有 48 种完成顺序。推演把局部谜题视作一次完成操作，未验证 Unity 物理、实际可达性、镜头遮挡和双人节奏。首轮录屏要能看到两次主动权交接、一次永久改路、两球重回起点并完成翻面。优先修复单人包办、长期等待和卡死。

## 当前版本 · 第一关四段联跑

工程位于 `D:/Codex/Projects02/polarity-facility`，Unity `6000.3.25f1`，分支 `feature/last-train-v0.3`。先运行 `git status -sb`。构建产物和验证日志留在本机，Git 忽略 Build 与 Logs。

[启动游戏](Build/Windows-FirstLevel/PolarityFacility.exe) · [Windows x64 完整包](Build/PolarityFacility-FirstLevel-Windows-x64.zip) · [末班车解法](Docs/末班车_退回的两封信_v0.3.md)

| 分段 | 首页入口 | 如何继续 |
| --- | --- | --- |
| 01 末班车 | Enter 或 1，2–6 重玩已解锁区段 | 信号楼送达两封退信，结算按 Enter 或点击「断层滑行」 |
| 02 断层滑行 | L | 实验区与下滑路线保留分屏双人操作。共同抵达出口后按 Enter |
| 03 双仓电磁车 | P | 准备页 Enter 发车，F2 切换单双人，正式路线靠泊后按 Enter。F4 练习路线保留原返回逻辑 |
| 04 互为开关 | M | 合屏双人通过四个房间。Enter 可跳过复电演出，结算按 Enter 或 Esc 返回首页 |

各段均可按 Esc 返回首页。D 打开八项独立演示。C、Y 只重置《末班车》的三件藏品。原有玩家存档键不变，信号楼通关仅表示第一段完成。后三段允许直接选取，没有新增解锁限制或跨场景自动存档。

![四段实机回放。上排为末班车、信号楼、断层滑行，下排为双仓电磁车、首次接应、主接收台](Docs/FirstLevel.jpg)

### 代码边界

- 本地提交 `5606fe2` 保存了交接时的《末班车》《坍塌》《脱轨舱》独立入口和全部依赖。当前采用同学分支 `origin/feature/mass-transfer-demo` 的 `6cafc39`，其中原 CollapseRun 和 DetachPod 场景分别承载《断层滑行》和《双仓电磁车》，MutualSwitch 为新增场景。保留本地主菜单和演示生成器。
- 以《末班车》的深蓝钢构、青色边灯、红蓝发光核心为基准。后续三段共用 CollapseCameraFinish，电磁车保留 RoverLens，互为开关保留首房透视和后续合屏侧视。未调整路线、判定、计时或谜题。电磁车实际入口在 RoverRun.cs，旧版 DetachPodRun.cs 中的 Legacy 方法不负责主流程。
- 正式构建使用 Unity 菜单 **Tools → Polarity Facility → Build Local Campaign for Windows** 或批处理入口 `PolarityFacility.FacilityBuilder.BuildLocalCampaign`。构建包含四个正式场景与八个演示。打包时压缩整个 Windows-FirstLevel 目录。

### 复验

在工程目录中运行下列 PowerShell 命令。回放会覆盖相同前缀的测试输出。

```powershell
$prefix = Join-Path (Resolve-Path Logs) 'chapter'
& .\Build\Windows-FirstLevel\PolarityFacility.exe -chapterProof $prefix -logFile "$prefix.log"
```

`-chapterProof` 通过实际通关条件和切场函数跑完四段，检查最终返回首页。测试使用 LastTrain.ChapterTest 键。完整的藏品和重玩回归使用 `-lastTrainProof` 与独立的 LastTrain.Test 键。分项回放可换用 `-collapseProof`、`-detachProof`、`-mutualProof` 或 `-facilityCampaign -facilityProof`。后台隐藏窗口的菜单和 HUD 截图可能为黑屏，场景相机可正常出图。自动回放未模拟真实鼠标点击。

本机记录可查 [构建日志](Logs/combined4.log)、[四段联跑](Logs/ChapterFinal/play.log)、[藏品与重玩](Logs/TrainFinal/play.log) 和 [八项演示](Logs/DemosA/play.log)。联跑通过信号楼、断层共同出口、电磁车靠泊和四室复电，并返回首页。复电路线完成时重试 0 次，同步 3 次。

## 历史基线 · 末班车 v0.3.1　退回的两封信

本次补丁新增首页「重置藏品」。按 C 查看确认框，Y 确认，Esc 取消。仅删除 Ticket、Plate、Seal 三个物品键，保留横移车间通关记录和邮运线进度。重试不会清空收藏。批处理入口 `PolarityFacility.FacilityBuilder.BuildTrainPatchWindows` 使用已保存的场景，输出到独立目录。

[启动本地游戏](Build/Windows-LastTrain-v0.3.1/PolarityFacility.exe) · [Windows 完整包](Build/PolarityFacility-LastTrain-v0.3.1-Windows-x64.zip) · [续篇策划、截图与解法](Docs/末班车_退回的两封信_v0.3.md)

原版玩家反馈约三分钟通关。v0.3 将车间重逢和双孔压印后的新纸带作为进入邮运线的转场。新增四个玩法空间，仍在第一关同一 Unity 场景内。首页 Enter 或 1 从起点开始。2 横移车间，3 称重桥，4 退信局，5 弧轨井，6 信号楼。旧通关档能直接从 3 开始。新房间松开方向键即可让球在踏盘上停稳，按住 H 查看提示。信号楼另有退格撤销和 F 单步提示。

![信号楼](Docs/LastTrain-v0.3/dispatch.png)

- `LastTrain.Completed.1` 兼容 v0.2，表示通过横移车间。新键 `LastTrain.Depot.1` 的 1–4 记录邮运线到达的房间，5 表示最终通关。邮戳单独写在 `LastTrain.Seal.1`，与车票、座牌合计三件。
- `LastTrainDepot.cs` 管分段、称重、磁场和调车。`LastTrainIncline.cs` 管弧轨运动。`LastTrainDispatch.cs` 让玩家指令与路线搜索共用同一条移动规则。`LastTrainDepotView.cs` 管镜头、信号和提示。新增场景由 `FacilityDepotBuilder.cs` 与 `FacilityInclineBuilder.cs` 生成。
- 从批处理运行 `PolarityFacility.FacilityBuilder.BuildTrainWindows` 会校验调车图、覆盖重建第一关并打包。只想用保存的场景时使用原菜单 Build Demo Menu for Windows。启动测试参数见 README。
- [Unity 构建与调车穷举](Logs/train3-build.log) · [关卡回放](Logs/TrainV3/player.log) · [演示回归](Logs/DepotDemos/player.log)。回放加速运行，无法用于估算初见时长。交付包和日志在 Git 忽略目录。

### v0.3 验证

正式包回放包含 566 条 PASS（含重复移动和状态检查），分别走通空手、仅座牌、仅车票、三件齐全四条路线。后两段验证弧轨固定极性无法到站、左右接信、调车撤销、联动与制动两条解法。七项基础规则通过，调车图 272 个可达状态均有解。八项独立演示全部通过并返回列表。未计时真人首玩。压缩包 160 个文件与构建目录逐一比对 SHA-256 一致。

## 以下为历史记录，仅适用于 v0.2

更新于 2026-12-15。《末班车》已经接入正式第 1 关。现有八项功能演示全部保留，第 2 关待定。原始设计见[三页策划案](<Docs/极性失控_第一关_末班车_v0.1.docx>)。下方 v0.1 提案保留作设计参考，当前行为以这里的实现记录为准。

## 第一关扩充版 v0.2

[可编辑策划案](<Docs/极性失控_第一关_末班车_扩充策划案_v0.2.docx>) · [阅读版](<Docs/极性失控_第一关_末班车_扩充策划案_v0.2.pdf>)。已保留起点站，接入横移车间，双孔压印移至最终出站。文档记录立项时的计划，其中 8–12 分钟是初见目标，尚无真人计时。第 8 页是静态站位的一维估算。当前运行行为见下方。

## 直接试玩

[运行游戏](Build/Windows-FoundryConsole/PolarityFacility.exe) 或解压 [Windows x64 完整包](Build/PolarityFacility-LastTrain-v0.2-Windows-x64.zip)。首页按 Enter 或 1 进入第一关，通关后按 2 可单独重玩横移车间，D 进入演示列表。球 A 用 WASD、Q、空格，球 B 用方向键、右 Shift、右 Ctrl。Tab 交换整套控制，按住 H 查看键位。R 重试，Esc 返回选关。

![横移车间实机画面](Docs/LastTrain-v0.2.png)

## 横移车间

第一次发车后两球随原车横置。车轴受两球的相对位置、极性和阻尼驱动。车上球松键停稳，另一球在南岸操作。首次北岸下车后空车亮出方形 N 极，可由两岸合力接回。车回到接车口后，等南岸同伴上车。两球重逢后再次分别坐稳才触发结尾。

- `LastTrainTransfer.cs` 管轨道、乘客、联锁、藏品和检查点。R 在初次下车前回车间入口，下车后恢复两岸分离，重逢后回北岸。起点和结算页 R 从起点开始。未通关时 Esc 返回选关后从起点进入。
- `FacilityTransferBuilder.cs` 生成两岸、三道平台门、随车护栏、绕组和座牌柜。`LastTrainWorkshopView.cs` 管磁弧、棘爪、车灯、座牌与终场镜头。批处理方法 `PolarityFacility.FacilityBuilder.BuildTrainWindows` 先覆盖生成关卡，再重建演示和完整 Windows 包。
- `LastTrain.Ticket.1` 继承旧档。`LastTrain.Plate.1` 存旧座牌，`LastTrain.Completed.1` 解锁分段重玩。测试用 `LastTrain.Test.*`。R 保留已收物品，分离检查点还会保留已打开的座牌柜。

<details><summary>解法与补收</summary>

南岸球异极向右牵引，到尽头后改同极向左退，让车越过最后一段。先到者从北门离开，站在北岸右侧磨痕，用 N 极推空车，南岸在接车口左边用 S 极接应。两岸均为 N 极时，可以让空车停在铜线附近，等柜门打开后去北岸取牌。空车已锁在南岸时，踩下独立退车踏板可再试。南岸同伴登车后，用北岸球异极牵引到站。

</details>

## 本轮验证

Unity 6000.3.25f1，Windows x64。正式包下通过七项磁力规则、八个演示的独立进入和通关返回。第一关的自动试玩覆盖以下情况。

| 路线 | 检查内容 |
| --- | --- |
| 空手 | 全程单球依次操作，不跳跃。首次发车不允许双孔或结算，终点两座需同时停稳。 |
| 只拿座牌 | 两球先后离开，换人载客。中途跳离座位刹停，反拉至棘爪。北岸单独推车停在约 4 米，南岸接力到站。再次退车、平衡开柜、重试保留柜门状态。 |
| 只拿车票 | 供电前取票，通关后回首页。另测先供电再反向取票、侧坡取票、重试及防重复领取。 |
| 两件齐全 | 首页从横移车间重玩，继承车票。在车轴 4.5 ± 0.35 米、速度绝对值低于 0.3 米/秒的窗口内，连续停稳 0.6 秒开柜。触碰取牌并在结算后再次读取存档。 |

本轮关卡日志共 258 条 PASS，含重复路线里的移动和状态检查。压缩包内的 160 个文件逐个比对 SHA-256，与构建目录一致。压缩包 SHA-256 为 `E6A69AE161C48955C4F1848C44B16297444E0FDE2A512D655E6E56F5E5A69C89`。

自动测试经过加速，日志中的用时仅用于排查物理过程。未开展陌生玩家首轮计时。上一版在正常窗口验证过 Enter、Tab、Q、R、Esc，本轮使用 Windows 包内的输入回放。

## 关卡实现与后续维护

- 正式场景在 `Assets/Scenes/LastTrain.unity`，保留 `Assets/Art/LastTrain` 下的材质和网格以及各项 .meta。生成器为 `Assets/Editor/FacilityLastTrainBuilder.cs`。改生成器后运行 **Tools → Polarity Facility → Rebuild Last Train**，会覆盖该场景。现有 **Build Demo Menu for Windows** 直接使用已保存的正式场景，重建八个演示的美术副本，输出到 `Build/Windows-FoundryConsole`。
- `LastTrain.cs` 管双球刚体、贴合、跳跃、踏盘、滑块、车票存档和双座发车。台面实做 11.6 × 8.75 米，滑块两端 ±2.2 米，作用半径 2.4 米，踏盘距中点 3.6 米。轻跳净高约 0.8 米，检修台高 0.25 米。车到站前屏蔽上车通路，双球分别停稳 0.35 秒才发车。
- `LastTrainPresentation.cs` 管灯带、机械动画、纸带印记、镜头、音效和界面。拾取后本机 PlayerPrefs 键 `LastTrain.Ticket.1` 立即保存。重试保留藏品，未拾取的铜票可以重新取得。测试使用独立键 `LastTrain.Test.Ticket`。
- `LastTrainProof.cs` 用方向、跳跃和切极输入驱动真实刚体。完整流程覆盖不跳通关、推拉互换、离盘续解、单球上下车、两种取票顺序、侧坡和跳跃取票、贴合脱离、弹射撞罩、重复进入和重试。命令见 [README](README.md)。[Unity 构建与七项规则](Logs/train2-build.log) · [关卡试玩](Logs/TrainV2/player.log) · [演示回归](Logs/TransferDemos/player.log)。
- 2026-12-15 复查 `git ls-remote origin`，main 仍为 `65af6d1`，功能分支为 `9876be0`，未见同学新版第一关。继续基于本地工作树开发。第 6–8 个演示和策划案原先未跟踪，拷贝工程或提交时注意带全。试玩包与日志在 Git 忽略目录。
- 后续建议在不解释解法的情况下观察初见者，记录能否看懂连杆、是否发现纸带可以倒转，以及先到者是否会尝试把空车送回去。初见时长尚无正式统计。

## 用户明确提出的设计要求

- 第一关简单易入门。可以只显示基础键位，让玩家自己观察、试错和发现规律。
- 两颗球都能自由前进、后退、横移和探索。重心是物理解谜，避免精确落点、限时操作和连续跳台成为通关门槛。
- 灵活复用已有机制，加入需要特殊方法才能取得的收集物。暂定给两颗球增加简单跳跃，优先采用本轮要求，早期策划中的「无跳跃」已过时。
- 关卡要讲一个简短、含蓄的故事。动作和环境变化应当互相解释，避免把几个独立谜题串在一起。

## 第一关提案《末班车》v0.1

以下为本轮设计建议，关名、剧情细节、数值、键位及存档方式均可调整。预计初见 3–5 分钟。沿用早期策划的「依赖」主题。生产已经停止，磁场仍在运转。

**开场。** 两球在检修槽醒来，磨亮的轮痕通向空站台，一道痕迹在铜色刮痕前中断。远方运输车上有两个球形凹座。玻璃罩内的供电滑块撞上制动爪，车灯随之闪动。镜头同时交代球、空座和故障。

**主线。** 任意一球停在踏盘上松闸，另一球隔着玻璃操纵固定为 N 极的滑块。切成 S 极从右侧吸引，或保持 N 极从左侧排斥，均可把它送至右端白色通电座。中途离盘时制动爪夹住滑块，重新压盘即可继续。通电后继电器保持供电，车辆靠站，滑块回中。单球入座只亮一盏灯，仍能下车。两球各占一座并停稳约 0.35 秒后出发。

**可选收集物「半张车票」。** 仍用同一踏盘和滑块，改向最左端铜色回卷座送，纸带倒转并吐票。任一球跳过低挡边或从侧坡绕上检修台拾取。先通电也能回头取票，直到双球入座发车。票在玻璃内时无法直接拾取。建议拾取即保存，重试或重进不重复计数，未拾取就重试应能重新取得。

**收尾。** 票上一个圆孔压穿，另一个只有浅痕。发车时计数器压出两个完整的圆，旁边旧纸带上一次只有一个圆。镜头停一拍，下一段轨道亮起。保留上一趟发生了什么的悬念，跳过藏品也能看见结尾。

## 当前工程与试玩

- 本地工程位于 `D:/Codex/Projects02/polarity-facility`，使用 Unity `6000.3.25f1`。在 Unity 打开 `Assets/Scenes/LevelMenu.unity` 可进入选关页。 [本机 Unity](<D:/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe>)
- 完整试玩包含深蓝工业金属与霓虹控制台 UI。按 `D` 打开功能演示，方向键上下切换预览，`Enter` 进入所选演示，`1`–`8` 可直达。进房后按 `Enter` 开始，`R` 重试，`Esc` 返回列表。 [Windows 试玩包](<D:/Codex/Projects02/polarity-facility/Build/Windows-FoundryConsole/PolarityFacility.exe>)
- Unity 中用 **Tools → Polarity Facility → Rebuild Foundry Demos** 生成美术版场景并打开选关页。**Build Demo Menu for Windows** 会重建完整试玩，也可在批处理中调用 `PolarityFacility.FacilityBuilder.BuildDemoMenuWindows`。构建产物和日志保存在本机。 [工程说明](<D:/Codex/Projects02/polarity-facility/README.md>)

| 快捷键 | 演示 | 当前状态 |
| --- | --- | --- |
| `1` | 双球磁力 | 吸引、接触锁定、凹槽锚定、排斥弹射与双压盘门。门前停住一球后松开方向键，球会稳在压盘上，便于再移动另一球。 |
| `2` | 配重转移 | 两球各压一个圆盘后，B 的配重转给 A。同样的弹射冲量下，减重后的 B 能飞过断口触发升桥。 |
| `3` | 可翻转磁轨 | A 压盘翻转环境磁轨，B 保持自身极性过转角，随后触发接收盘给 A 开路。 |
| `4` | 泵涌 | 固定 A，B 借反弹墙和切极时机积速。继续作为独立演示保留。 |
| `5` | 磁吸攀壁 | B 贴墙，经圆角上顶棚，切极脱离并落到接收台。桥升起后 A 沿前侧地面通路过桥，两球抵达出口。 |
| `6` | 弹性装置 | B 滚入斜置发射座，长按空格压缩弹簧，松开后弹上对岸接收台。支持普通滚动与浅压缩对照。 |
| `7` | 磁力爬坡弹射 | A 在异极吸引下助跑上坡，经过灯带时切为同极，借排斥提速并飞向接收台。 |
| `8` | 磁场偏转 | 六种场向、四个发射口，可连续调入射方位、俯仰和速率。探测环记录命中面。 |

八项演示共用废弃磁力工厂视觉风格，包含磨损钢构、蓝色磁雾、红蓝荧光球、机关灯带及控制台 HUD。玩法上重视操作后的明显反馈，例如切极时机改变落点，翻转场向改变偏转方向。

### 弹性装置验证

- `→` 或 `D` 让 B 球入座。按住空格压缩弹簧，行程灯亮满后松手。发射座以阻尼弹簧模型回到待机，球离座后受重力飞行。入座后再按一次 `→` 或 `D` 可测试普通滚动。
- 自动试玩校验普通滚动和浅压缩落空、重试复位、行程灯亮满时落台和满行程落台。控制器为 `ElasticLauncherDemo.cs`，基础场景和美术生成器在 `FacilityElasticBuilder.cs`。
- 普通滚动以 1.95 m/s 离座后落空，浅压缩 0.16 m 时以 2.01 m/s 弹出后落空。行程灯亮满时测得 0.55 m、6.82 m/s，满行程测得 0.64 m、8.00 m/s，两次均成功落台。

## 磁场偏转

- 有限均匀场用洛伦兹力 `q(v × B)` 的解析解演算。每次发射用当前角度和速率计算入场点，再在物理步内求轨迹与场区边界的交点。场内与磁场平行的速度分量保持，垂直分量旋转，出场后沿切线直行。探测环记录命中面，瞄偏的球会从场旁直行掠过。
- 滑杆连续调整方位角 ±80°、俯仰角 ±65°、速率 1–16 m/s。方向键可瞄准，`−` / `+` 调速，`Tab` 切换发射口，`Enter` 发射。
- `1 / 2` 选择 +Y / −Y，`3 / 4` 选择 +Z / −Z，`5 / 6` 选择 +X / −X。`Q` 切换电荷，`F` 开关磁场，`V` 切换视角。箭身有沿场向移动的亮脉冲，⊙ 和 ⊗ 则分别扩张和收缩。
- 控制器、方向标记动画和场景生成分别在 `MagneticFieldDemo.cs`、`MagneticFieldGlyphFlow.cs` 与 `FacilityMagneticFieldBuilder.cs`。
- 自动试玩覆盖 192 个不同入射、速率、场向和电荷组合，检查速率守恒与出场切线，并验证关场直行和瞄偏掠过。同场垂直入射时，2.23 m/s 的轨迹半径为 1.890 m，11.17 m/s 为 9.466 m。

## 磁力驱动爬坡加速弹射

![用户手绘草图](<D:/Codex/Projects02/polarity-facility/Docs/References/magnetic-ramp-sketch.png>)

原图已保存在工程的 `Docs/References/magnetic-ramp-sketch.png`，可随交接一起打开。图中左边是 A，右侧坡板下面是 B，坡面上的虚线球是 **A 的切极位置**。

动作顺序是 **A 与 B 先异极相吸 → A 上坡到灯带附近 → 玩家切换 A 的磁极 → 两球同极相斥，使 A 明显提速并从坡顶弹出**。B 固定在坡下支架，A 用 WASD 或方向键自由移动，按 Q 或空格随时切极。

- 磁力沿 A、B 球心的完整空间差向量施加。灯带设在排斥力已有沿坡向上分量的位置，用于提示切极时机。A 的移动、起飞和落台由刚体、重力和场景碰撞决定。方向输入随滚速增加而减弱，磁力仍能继续加速，空中保留轻微转向。
- `MagneticRampDemo.cs` 包含可调的吸引和排斥强度，以及切极前、测速线和坡缘速度记录。`FacilityMagneticRampBuilder.cs` 生成平滑坡道、支架、测速灯带和接收台。
- 自动试玩验证横向和向后移动、重试复位与同起点对照。始终相吸以 2.26 m/s 过测速线，随后落空。提前切极于 x = 0.05 m 回滚。灯带附近切极从 2.95 m/s 提升至测速线处的 5.65 m/s，为对照的 2.50 倍，离坡速度为 6.14 m/s 并成功落台。
- 切极同时松开方向键时，A 仍靠排斥加速至 5.98 m/s 离坡并成功落台。

## 新演示接入与回归

- 场景和控制器可参照 `FacilityPumpBuilder.cs` 与 `PumpSurgeDemo.cs`，每个演示独立处理开始、重试、完成和自动验证。正式美术沿用深蓝钢构、红蓝荧光球、蓝雾与现有 HUD 组件。
- 菜单登记在 `Assets/Scripts/LevelNavigation.cs` 的 `Demos`。左栏按演示数量调整行距，菜单图片保存在 `Assets/Art/Resources/FoundryInterface`。
- 完整构建的场景来自 `Assets/Editor/FacilityArtBuilder.cs` 的 `RebuildFoundryDemos` 和 `GenerateFoundryScene`。为新场景接入构建清单与生成逻辑，同时核对 `ProjectSettings/EditorBuildSettings.asset` 的编辑器入口。持续维护的改动放进基础场景或生成器。编辑器中的演示入口优先加载 `Assets/Art/FacilityPreviewGenerated` 下的美术副本，重建时会覆盖这些副本，改动基础场景后要重新生成再从菜单试玩。
- 前三项的玩法控制在 `FacilityLevel.cs`，共用磁力规则在 `MagnetRules.cs`，HUD 和通关菜单分别在 `FacilityHud.cs` 与 `FacilityCompletionMenu.cs`。保留 `-facilityProof` 和 `-facilityCampaign` 下逐项完成并返回列表的流程，新增机制后一起跑回归。

### 验证基线

11 月 29 日的完整 Windows 试玩包通过 Unity 构建、七项物理规则检查和八项自动试玩。每项都独立打开、完成并返回演示列表。泵涌在同一测速线上记录到一轮从 1.72 m/s 提升到 2.69 m/s 并成功落台，单次弹射对照以 2.12 m/s 过线后在坡中滚回。12 月 2 日为课堂录制另做了三个独立构建。 [完整构建日志](<D:/Codex/Projects02/polarity-facility/Logs/field-free-aim-build.log>) · [八项自动试玩日志](<D:/Codex/Projects02/polarity-facility/Logs/FieldFreeAim/player.log>) · [课堂录制构建日志](<D:/Codex/Projects02/polarity-facility/Logs/class-video-build.log>)

修改玩法后，先重建完整包，再从工程目录运行以下命令。自动路线跑完后检查日志中的 `PASS demo navigation`，同时用正常键位手试玩改动的场景，尤其留意重试复位、返回列表、自由操控和画面提示。

```powershell
$proof = Join-Path $env:TEMP 'polarity-demo-menu'
& .\Build\Windows-FoundryConsole\PolarityFacility.exe -facilityCampaign -facilityProof $proof -logFile "$proof.log"
```

`Build/`、`Logs/` 和生成的美术副本由 Git 忽略。完整试玩需要保留整个 `Windows-FoundryConsole` 目录。拿到源码后，可用上面的 Unity 菜单重建。
