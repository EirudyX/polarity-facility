# 《极性失控》项目交接

第二关团队协作　[开发日志](Docs/Level02/开发日志.md) · [第二关优化计划](Docs/Level02/第二关优化计划.md) · [协作与任务认领](Docs/Level02/协作与任务认领.md)

## 当前开发基线 · 三关整合

[三关整合提交 24901c7](https://github.com/EirudyX/polarity-facility/commit/24901c7b6b66b45ee2a13d987fb34427d26c203c) · [阶段汇报与测试范围](Docs/阶段汇报.md) · [下载 PPT](Docs/Polarity-Facility.pptx?raw=true)

[试玩说明](Docs/三关试玩.md) · 工作树 polarity-platform，Unity 6000.3.25f1。以 e18ed13 为基础，移植 origin/main 的 54bf8d9 和 31b9d1a 所含 MagneticCoop 两个运行场景及依赖，保留原 GUID。第三关暂名《反向蓄力》。原工程采用 6000.6.7f1、URP 和 Input System，当前工程使用内置管线和旧输入。Assets/MagneticCoop/Flux/Builtin.cginc 适配光照，未复刻 URP 屏幕空间遮蔽和实时阴影。Ground 使用第 8 层。B 可用键盘或手柄。

执行 PolarityFacility.FacilityBuilder.BuildLocalCampaign 构建，运行时加 -campaignCapture 可截图并检查终点入槽、转场、单球重生、双球重试和返回。测试会将两球放在终点槽位置，未覆盖前段完整解谜。-chapterProof 和 -platformProof 已复验通过。待测第三关全程、实体手柄与新玩家双人盲玩。

## 界面与复验

主界面、磁带选关、分段和实验室共用 LevelNavigation.cs。Moon.png 和 Archive.png 对应月面主图与磁带桌面，导入选项 nPOTScale 保留原始比例。磁带和卷轴按 1120 × 630 的设计坐标从同一图集取样。更换背景时需要同时更新 Tapes 和 Pins。

TransitInk.cs 绘制引线、刻度和圆环。LastTrainPresentation.cs 将球心投影到屏幕再映射回设计坐标，CollapsePresentation.cs 分别处理两个视口，RoverRun.cs 绘制驾驶仪表。使用 -campaignCapture 截取主菜单、分段、实验室、驾驶与第三关各检查点。截图位于 Logs。验收时检查换极、交叉、镜头边界与动态遮挡。

## 第二关 · 通天电梯 v3 中期汇报版

仅第二关。Windows 包和视频在本机 `Build/` 下，源码分支不存放构建和录制文件。视频在 `Build/中期汇报_通天电梯`，逐关无界面截图见 `Build/Windows-SkyLift-v3/Review/index.html`。沿用原有独立试玩档，开场可按 Enter 跳过，H 可查看键位和当前提示。

- 井壁、吊架和下层管线由 `SkyFoundry`、`SkyFixtures`、`SkyGalleries` 生成。井壁支柱顶面需低于地面，避免与搪瓷砖重叠闪烁。新增场景装饰不参与碰撞。
- `SkyLens` 处理雾、光晕、接触阴影与日出。切极、排汽、桥锁火花和运动余光由 `SkyVapour` 绘制。镜头、界面、声音分别在 `SkyView`、`SkyInterface`、`SkyAudio`。仅第二关加载南站时调用 `LastTrainLift.PrepareLift`，移除挡住外环的旧布景，靠站后保留短驳线。
- 玩法、双人按键、六个练习入口和存档键沿用 v3。回放可加 `-liftShots -liftPlates` 导出 1920 × 1080 无界面实机帧，需要图形设备。录像采用完整输入回放和另录的近景机位剪辑，发布版没有演示模式。

分支 `work/platform-three-bridges`，Unity 6000.3.25f1，Windows x64。首页按 **2** 或 **B** 进入第二关。[逐关操作与回归说明](Docs/Level02/通天电梯_试玩与回归.md) · [独立试玩启动脚本](Docs/Level02/Playtest.cmd) · [最初策划案](Docs/Level02/第二关重构策划案_通天电梯_v1.md)。原稿中手动转桥和出电梯后的流程已取消，验收以本节为准。

### 接手后先看这三处

1. 按住 **V** 查六个地台。每个地台的横边沿所在圆的切线，纵边朝向圆心，铺装延伸至两侧护栏。内环三站位于 75°、45°、15°。关卡中心在 `SkyJourney.P`，`SkyTerraces` 由四角生成环边界，环面保留连续碰撞。改站位时一起核对桥口、闸门和相邻台角。
2. **F2 退信局**。两人分站 I、II，切成 NN 和 SS 各投递一封。两片等距磁力线由实际占位球驱动，N 红向上、S 蓝向下，离开后转为弱光。材质使用 `Assets/Resources/SkyFlux.shader`。**F10 弧轨井** 检查两端收件、车斗和井边。两关都直接保留 LastTrain 的装置、原有解算和动画，开放外围入口，OUT 显示完成，送完自动交接。
3. **F4 回油塔**。异极入槽，后球看准青色提示切极。三轮依次横移、升降和椭圆运动。每次命中充满一个蓄压罐，磁托从外轨返回。故意错过一次，确认短支路回送、轮次不变且可再发射。通关后从发射槽前方绕行去东桥。**F3** 钟摆房、**F11** 悬钟长桥、**F9** 逆流渠。练习中 Esc 回主线。

### 代码和存档

- `BackPlatform.Awake` 进入 `SkyJourney`。南站叠加 LastTrain，靠岸后 `LastTrainLift` 只保留退信局、弧轨井和所需特效。第一关存档与第二关隔离。关卡进度使用 `SkyLift.Save.1`，独立试玩沿用 `SkyLift.Trial.2`，程序回放使用 `SkyLift.Check`。旧三桥版仅用 `-legacyPlatform` 对照。
- 新机关用 `Assemble` 归组，在 `AlignMachines` 一次性旋转。动态位置以 `Site` 转世界坐标，判定用 `Offset` 转回局部。活动件不要并入 `b.fixtures` 的静态批次。近景裁切避开前方井架，调整镜头后重点检查 F10、F11 和 F9。
- `SkyMechanisms.Shoot` 控制闭锁、发射、过环和回收，`SkyHydraulics.Recycle` 同时定义轨道、磁托和球的回程。调整初速时同步校准 0.76 秒预测点、感应线圈中心和弧线。南、东、北桥由所在环最后一道机关自动驱动，升到井顶直接结算。地图隐藏收集物仍暂缓。

### 构建和复测

在 Unity 选择 **Tools → Polarity Facility → Build Sky Lift for Windows**，或调用 `PolarityFacility.FacilityBuilder.BuildSkyLift`。输出目录为 `Build/Windows-SkyLift-v3`。复制 `Docs/Level02/Playtest.cmd` 到 exe 旁，双击脚本，再按 B。构建、回放日志及本机截图不入库，试玩包中的 `Review/index.html` 可逐关浏览。

本机复测包括连续行走通关、局部失败恢复、铜票隔离、场景截图、第一关三段返回选关。命令及日志见上方回归说明。程序回放直接提供移动方向，尚需两人用同一键盘确认斜向进出地台时的镜头跟随、按键冲突及分屏切换。

## 第二关历史基线 · 三桥版

Unity 6000.3.25f1，分支 `feature/last-train-v0.3`。打开 `Assets/Scenes/LevelMenu.unity`。接手前运行 `git status -sb`，核对分支和未提交改动。以本分支的三桥版提交为起点。下方历史版本和旧版同学分享包不包含本轮更新。

[启动 Windows 版](Build/Windows-Campaign/PolarityFacility.exe) · [双人操作与路线](Docs/Level02/实机试玩.md) · [南厅实机](Logs/platform-start.png) · [吊秤坞](Logs/platform-west.png) · [全站](Logs/platform-map.png) · [原始策划与解法](Docs/Level02/背面的站台.md) · [验收目标](Docs/Level02/搭建与验收.md) · [浏览器推演](Docs/Level02/环站推演.html)

### 下次接手先做什么

2026-12-29 · `work/platform-three-bridges` 已完成下表四段的实现和自动回归。下一步是 QA-01 双人盲玩，详见[开发日志](Docs/Level02/开发日志.md)第 09–11 节。构建后双击 [Playtest.cmd](Docs/Level02/Playtest.cmd)，首页按 B，确认左上角显示「独立试玩档」。先关掉 H 提示，看两人能否从装置和短句判断下一步，再交换角色复查。不要清空玩家的正式存档。

| 顺序 | 代码入口（Assets/Scripts） | 实机验收 |
| --- | --- | --- |
| 1. 环形地图 | BackPlatformView.cs 的 MapCaptions、ReservePlayers，BackPlatformWorld.cs 和 BackPlatformStation.cs | 复查北桥与三个环名重叠的位置。两球分开和汇合时，检查镜头切换、标签遮挡、浅灰色带闪烁和坡面接缝。用普通速度及疾跑逐一撞测柱子、机台和桥边。 |
| 2. 转环 | BackPlatform.cs 的 Turned、Motion、Commit，BackPlatformPuzzles.cs 和 BackPlatformMachinery.cs | 操作前能辨认两人各自控制的环和方向。转动中能跟踪指针与桥口，停稳后检查灯光、通路、碰撞和存档是否一致。保留已修桥与当前环位相互独立的规则。 |
| 3. 南站翻面 | BackPlatform.cs、BackPlatformView.cs、BackPlatformStation.cs，机关编号 7 | 三桥完成、外环朝北后，检查返回南站的指引。让玩家看清翻动起点、机械运动和落位，检查双球与镜头是否突跳，翻面后读档复验。 |
| 4. 最终接车 | BackPlatformRelay.cs、BackPlatformPuzzles.cs、BackPlatformView.cs，机关编号 8 | 三环朝南后，三段检修轨应清楚显示谁领路、往哪走、何时换手。测试断磁、恢复、局部重试、列车靠站和结局后补收藏。 |

保留《末班车》的双球吸斥与碰撞、接地即压盘、独立疾跑和材质风格。每处先让机械动作连续、反馈与碰撞同步，再补文案。提示直接写场景里看得见的物件、哪一边操作、按什么和成功信号。检查按错、松手、重试和途中读档。原策划与浏览器推演只作参考。

交付时按下方构建与复验步骤重跑 Windows 版。逻辑搜索、局部物理回放、连续双人试玩分开记录。当前尚缺真人双人连续试玩，尤其是动态遮挡、穿模和不开提示时的可理解性。提交不含 Build、Logs 和本机试玩包，换机后需要重新构建。

### 首页与第一关

首页 Enter 或 1 从末班车出发，B 进入背面的站台，Tab 展开第一关分段与藏品，D 进入八个功能演示。分段页按 Esc 收起，C 后按 Y 仅重置第一关藏品。L 直达断层滑行，P 直达双仓电磁车。末班车 2–6 的已解锁重玩入口保留。

第一关正式路线为末班车 → 断层滑行 → 双仓电磁车。正式靠泊后按 Enter 返回选关。第四段废稿的场景、生成器、控制器、回放及构建入口已移除。后两段仍分别使用 CollapseRun 和 DetachPod，电磁车正式流程在 RoverRun.cs。旧版 DetachPodRun.cs 中的 Legacy 方法不负责主流程。

### 第二关 · 背面的站台

BackPlatformBridges.cs 负责逆流渠双闸排水、编组场换轨交票和北桥双配重调平。F9 / F10 / F11 对应三个独立试玩入口，F6 重试，Esc 读回正式进度。编组场按 Backspace 撤回最近一步。回放覆盖单闸卡停、压泵次序、提前制动、松开道岔、交接换手、横梁力矩、六段侧桥碰撞及三种模拟旧编组场存档。仍需双人连续实玩确认节奏和镜头。

BackPlatformWorkshops.cs 负责吊斗双轴控制、摆钟节拍和回邮圆环对准。Engage 进入操作，Operate 接收两位玩家各自的方向键，CompleteControl 衔接 Motion 和 Commit。吊斗的升降和横移可以分别操作，摆锤使用 clockPhase，邮筒直穿环心后飞向弹簧。工坊解锁仍使用原始步数，兼容旧存档。第二关 F2 / F3 / F4 分别进入独立试玩，F6 重新试玩，Esc 读回正式存档。试玩时 Save 直接返回。回放验证过分轴操作、错拍重试、交换位置、环心位置和试玩存档隔离。后续重点是环形地图、转环、南站翻面和终局接车。

上一轮增加 BackPlatformContacts.cs。压盘共用带斜边的 MeshCollider，运行中按位置与颜色复用。压盘升降由 AnimatePlates 管理。七件收藏的成功演出由 Bank 驱动。F6 加 Y 只重试当前未完成机关，F8 加 Y 重置全关。地图使用 MapCaptions 与 ReservePlayers 避让标签。新增测试覆盖地图初始朝向、票盘碰撞与下沉、升降中间帧、局部重试和摆钟手动敲击。地图测试基于投影矩形，仍需双人在不同分辨率下检查动态标签、分屏以及机关过渡。详见 Docs/Level02/实机试玩.md。

按住左 Shift（A）或 /、小键盘 1（B）独立疾跑。圆轨改为 RingDeck 扇区网格，四处控制坡面和工坊按区间分配地砖。压盘和球心采样 DeckNormal。开场后的回放额外检查疾跑速度差及松键制动，输出 Logs/platform-arc.png 和 Logs/platform-slope.png。

独立场景 `Assets/Scenes/BackPlatform.unity` 在运行时生成地图。控制器放在 Assets/Scripts，按职责拆成 BackPlatform（输入、进度）、Physics（刚体、地表、压盘）、Departure（候车厅分闸）、Puzzles（机关与路线搜索）、World / Detail / Station（场景、材质、灯光）、View（双视口与界面）、Machinery（机械传动）、Relay（双面牵引）、Keepsakes（收藏）、Sound（机械音与环境声）、Proof（自动回放）。场景直接引用 Assets/Art/LastTrain 的材质。不要删除或移动这些材质的 meta。FacilityFoundryAtmosphere 沿用第一关后处理，第二关使用随焦点移动的雾层。存档键 `BackPlatform.Save.1` 依赖 Unity 内置 JSON 模块。F8 后按 Y 重开第二关。

本版覆盖候车厅、三工坊、三座工程、翻站和接车。环位和永久落桥独立存储。先写稳定态，演出完毕再提交。第二关回放使用 BackPlatform.Proof，开场通过方向输入、切极和 Physics.Simulate 验证吸合、分闸、玻璃挡球、滑梭与两侧出口。后续以网格搜索检查路径，在各踏座附近放置刚体，验证局部交互与提交逻辑。跳过等待机械动画，按测试值控制节拍，不等于人工连续操作。

**范围与待验收项**　地图采用径向坡道和环形步道，球使用 Rigidbody 和 SphereCollider，地面采用连续 MeshCollider，机组用独立碰撞箱。接地入盘触发，空格和右 Ctrl 用于跳跃。玻璃板两侧使用各自的轨道坐标、速度和弹簧阻尼，依靠异极牵引过缝。开场改为双球分闸、交替守盘和隔窗引梭。接车保留三段检修轨，西渠改为双闸排水。七件收藏按双印启动各自的协作实验。换重、制动等用双人站位、极性和节拍表达，回邮筒沿受控曲线运动。原案中的自由三维板底运动、井底独立捷径和完整叙事过场仍有差距。优先找双人实测镜头、提示和交接节奏。原策划与 HTML 用于对照设计。

### 构建与复验

使用 Unity 菜单 Tools → Polarity Facility → Build Local Campaign for Windows，或批处理 `PolarityFacility.FacilityBuilder.BuildLocalCampaign`。生成目录为 Build/Windows-Campaign。打包整个目录。Build 和 Logs 不由 Git 跟踪。

在项目根目录运行，每次等上一次退出后再启动。

```powershell
$game = Join-Path $PWD 'Build/Windows-Campaign/PolarityFacility.exe'
& $game -chapterProof "$PWD/Logs/chapter3" -logFile "$PWD/Logs/chapter3.log"
& $game -platformProof -logFile "$PWD/Logs/platform-play.log"
```

Windows x64 构建通过。第一关三个区段联跑后返回选关。第二关自动路线先走西北、修西桥，再开东塔、修北桥和东桥，翻站后读档，零收藏接车，随后补齐七件收藏读档并再次接车。另用 Open 与 Turned 逻辑搜索，验证了 48 种工坊与工程顺序均能到达接车条件，包括 022 直达。仅其中一条顺序验证了全关局部双球交互。翻面请查 BackPlatformFlip，检修轨和接车请查 BackPlatformRelay 与 BackPlatformTrain。新增的 `-journeyReview` 连续输入从南站开始。菜单鼠标和真人双人试玩仍待验。

[构建日志](Logs/platform-build.log) · [第一关三段联跑](Logs/chapter3.log) · [第二关回放](Logs/platform-play.log)。第一关原有的 `-lastTrainProof`、`-collapseProof`、`-detachProof` 和 `-facilityCampaign -facilityProof` 仍可用。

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
