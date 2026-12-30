# 极性失控 Polarity Facility

三关整合版　[阶段汇报 PPT（32 页）](Docs/Polarity-Facility.pptx?raw=true) · [成员分工与实测记录](Docs/阶段汇报.md) · [三关操作说明](Docs/三关试玩.md)

第二关团队协作　[开发日志](Docs/Level02/开发日志.md) · [第二关优化计划](Docs/Level02/第二关优化计划.md) · [协作与任务认领](Docs/Level02/协作与任务认领.md)

《极性失控》前期策划案的 Unity 3D 双球物理解谜切片。场景、美术与程序在工程内可编辑。原切片使用 Unity 2022.3.58f1c1，无第三方运行时插件。

当前机制演示使用 Unity 6000.3.25f1。项目进度、验证记录和接续位置见 [HANDOFF.md](HANDOFF.md)。

## 三关 Windows 试玩

[启动本机游戏](Build/Windows-Campaign/PolarityFacility.exe) · [第二关双人操作与路线](Docs/Level02/实机试玩.md)

首页按 Enter 打开选关。数字键 1、2、3 分别直达三关。按 1 进入第一关，依次游玩《末班车》《断层滑行》《双仓电磁车》。正式路线靠泊后按 Enter 返回选关。Tab 展开分段和藏品，L、P 可直达后两段，在分段页用 2–6 重玩已解锁区段，D 进入功能演示。

按 3 进入高耀制作的双人磁力关卡《反向蓄力》。终点双球入槽后自动切换到下落过场和后半段。

按 B 进入《背面的站台》。F2、F3、F4 可单独试玩吊秤坞、摆钟房、回邮塔，F9、F10、F11 分别试玩逆流渠、无字编组场和悬钟长桥，Esc 读回正式进度。正式游玩时 H 显示提示，F6 后按 Y 重试当前未完成的机关。A 按住左 Shift 疾跑，B 按住 / 或小键盘 1 疾跑。本版沿用《末班车》的材质、辉光和雾层，双球使用刚体碰撞和《末班车》的磁力规则。开场先吸合再切极弹向两端，轮流守盘和引梭。压盘接触即生效，跳跃键只负责跳跃。两人沿同一座环站自由探索三座工坊，转环接桥，翻出站台背面并把车接回南站。本地双人共用键盘，Esc 返回首页。原设计和当前可玩版本的差异见交接文档。

[关卡策划及解法](Docs/Level02/背面的站台.md) · [搭建与验收](Docs/Level02/搭建与验收.md) · [离线阅读版与交互地图](Docs/Level02/极性失控_第二关_背面的站台.html)

下载单文件 HTML 后用浏览器打开，按「演示下一步」看一条完整路线。也可以点击地名，自选工坊和修桥顺序。

## 历史版本 · 《末班车》v0.3.1

[直接运行](Build/Windows-LastTrain-v0.3.1/PolarityFacility.exe) 或解压 [v0.3.1 Windows x64 完整包](Build/PolarityFacility-LastTrain-v0.3.1-Windows-x64.zip)，首页按 Enter 或点击第 1 关。第一次发车后会进入横移车间。两球重逢后，列车上还留着两封退信。续篇有称重桥、退信局、弧轨井和信号楼四处可操作的场景。选关界面按 D 仍可进入八项功能演示。

**重置藏品**　按 Esc 返回选关首页，点击预览图左下角的「重置藏品」或按 C。核对当前收藏后，点击「确认重置」或按 Y，按 Esc 可取消。重置会清除半张车票、旧座牌和邮戳，通关记录与分段入口会保留。没有藏品时按钮不可用。游戏内 R 仍只重试当前段落。

![末班车续篇实机画面](Docs/LastTrain-v0.3/pump.png)

| 控制 | 移动 | 切换磁极 | 跳跃 |
| --- | --- | --- | --- |
| A | WASD | Q | 空格 |
| B | 方向键 | 右 Shift | 右 Ctrl |

按 Tab 交换整套控制，按住 H 重新显示提示。R 回到当前检查点，结算页按 R 从起点重玩。Esc 返回选关。两球均可独立操控，主线无需跳跃。半张车票、旧座牌和邮戳独立保存。沿用旧版进度，完成横移车间后开放分段入口。

| 首页按键 | 入口 |
| --- | --- |
| Enter 或 1 | 起点站 |
| 2 | 横移车间 |
| 3 | 称重桥，旧版通关玩家可直接从这里继续 |
| 4 | 退信局 |
| 5 | 弧轨井 |
| 6 | 信号楼 |

后续入口随到达进度开放。按住 H 查看操作提示。信号楼按退格撤回一步，按 F 获取一步提示。详见[续篇设计与解法](Docs/末班车_退回的两封信_v0.3.md)。

车间保留原来的键位。松开方向键让球在座圈内停稳。车在途中离座会刹停，再次入座可以继续。车门在靠站后打开，门口的灯带会转为青色。

关卡在 `Assets/Scenes/LastTrain.unity`，可直接运行或由 LevelMenu 进入。**Tools → Polarity Facility → Rebuild Last Train** 会从 `FacilityLastTrainBuilder.cs`、`FacilityTransferBuilder.cs`、`FacilityDepotBuilder.cs` 和 `FacilityInclineBuilder.cs` 重新生成场景及 `Assets/Art/LastTrain` 的独立材质和网格。修改过场景时请先保存副本。常规完整构建保留已有正式场景。

自动试玩用单独的存档键，不改变正常存档里的三件藏品和通关状态。下面的命令将过程画面和日志保存至本机临时目录。

```powershell
$prefix = Join-Path $env:TEMP 'last-train'
& .\Build\Windows-LastTrain-v0.3.1\PolarityFacility.exe -lastTrainProof $prefix -logFile "$prefix.log"
```

## 配重试验场美术样板

- 运行 `Build/Windows-FoundryPreview/PolarityFacility.exe` 进入独立样板。按 Enter 开始，A 球用 WASD 和 Q，B 球用方向键和右 Shift，按 R 重试。
- 样板复用配重演示的路线与物理，展示废弃工厂的钢构、蓝色磁雾、荧光球壳和接收台升桥反馈。首轮云上版本保存在 `Build/Windows-ArtPreview`，可用于对照。
- Unity 中使用 **Tools → Polarity Facility → Rebuild Art Preview** 生成可编辑的样板。**Build Art Preview for Windows** 会重建独立包。生成场景和材质位于 `Assets/Art/FacilityPreviewGenerated`，可由场景生成器还原。

## 选关与功能演示

- 本机最新试玩为 `Build/Windows-LastTrain-v0.3.1/PolarityFacility.exe`。八项演示采用废弃磁力工厂的美术方案。首页已开放第 1 关，第 2 关待制作。
- 点击「进入功能演示」或按 `D` 打开演示列表。点击项目或按上下键切换实机预览，按 Enter 或点击「进入演示」打开所选项目。数字 `1` 到 `8` 可直达对应演示。进入房间后按 Enter 开始。
- 演示内按 Esc 返回演示列表，按 `R` 重开。完成后可点击「返回演示列表」或「重试」，也可以用相应快捷键。在列表按 Esc 或点击「返回选关」回到启动页。
- 在 Unity 中使用 **Tools → Polarity Facility → Rebuild Foundry Demos** 生成八个带美术的场景并打开选关页，再按 Play。**Build Demo Menu for Windows** 将完整试玩包输出到 `Build/Windows-FoundryConsole`。
- 以下命令分别打开八个场景，自动跑通每个演示并验证返回列表。`-facilityCampaign` 沿用旧版的自动验证参数名。

```powershell
$prefix = Join-Path $env:TEMP 'polarity-demo-menu'
$player = '.\Build\Windows-FoundryConsole\PolarityFacility.exe'
& $player -facilityCampaign -facilityProof $prefix -logFile "$prefix.log"
```

## 配重转移与跨隙弹射

- 从 `Build/Windows-MassTransfer/PolarityFacility.exe` 开始独立试玩。Unity 中打开 `Assets/Scenes/MassTransfer.unity` 并点击 Play。
- 两球开场都带配重。分别在配重台的两个圆盘上停留片刻，可把 B 球的金色配重转移给 A 球。A 球固定在凹槽后，切极弹射减轻的 B 球，它能飞到对岸触发升桥。最后两球一起抵达出口。
- 用 **Tools → Polarity Facility → Build Mass Transfer for Windows** 构建 Windows 试玩包。**Rebuild Mass Transfer Scene** 会重新生成演示场景，手动编辑前可先另存场景。
- 构建后可以用 PowerShell 运行自动试玩。它会验证重球落下、双盘转移、轻球落到感应盘、双球抵达出口及重开还原配重。

```powershell
$prefix = Join-Path $env:TEMP 'polarity-mass'
& .\Build\Windows-MassTransfer\PolarityFacility.exe -facilityProof $prefix -logFile "$prefix.log"
```

## 可翻转磁轨

- 从 `Build/Windows-RailRelay/PolarityFacility.exe` 试玩。Unity 中打开 `Assets/Scenes/RailRelay.unity` 并点击 Play。
- B 球保持蓝色，沿上方平台往右走到转角。A 球停在下方平台的圆盘上，短磁轨会从红变蓝，并把 B 球推向上方窄道。B 球继续向右触发感应盘，A 球便可以离开原地，沿升起的桥前往出口。最后两球一起进入大蓝圈。
- 用 **Tools → Polarity Facility → Build Rail Relay for Windows** 构建试玩包。**Rebuild Rail Relay Scene** 可重新生成场景。
- Windows 自动试玩会验证转角受阻、磁轨反向、B 球不切极通过、A 球过桥、双球出场和重开复位。

```powershell
$prefix = Join-Path $env:TEMP 'polarity-rail'
& .\Build\Windows-RailRelay\PolarityFacility.exe -facilityProof $prefix -logFile "$prefix.log"
```

## 泵涌

- 在功能演示列表按 `4`，再按 Enter。A 球固定在凹槽，按空格或右 Shift 切换 B 球磁极。
- 让 B 球越过上坡后的断口，落到接收台。顶部显示首次和最快过线速度，以及撞墙前后的带符号速度。按 `R` 立即重试。
- 试验道沿用现有磁力公式、理想弹性反弹和较低的滚动阻力。自动试玩比较单次弹射在坡中滚回与泵涌一轮后越过断口的结果。
- 在 Unity 可直接打开 `Assets/Scenes/PumpSurge.unity`。**Tools → Polarity Facility → Rebuild Pump Surge Scene** 可重新生成场景。

## 磁吸攀壁

- 在功能演示列表按 `5`，再按 Enter。A / D 移动 A 球，方向键移动 B 球，右 Shift 或空格切换 B 球极性。R 重试，Esc 返回列表。
- 墙与顶棚为 N 极。蓝色 B 球向左靠近墙后会吸附，按上或右沿磁面前进，下或左后退。在顶棚上切成红色会脱离并受到排斥，保持向右移动落到对岸接收台，升起下方桥梁。两球沿右侧路线抵达出口后完成演示。
- 本原型使用磁面吸附约束、沿面驱动与真实重力下落。自动试玩验证同极排斥、异极吸附、墙角过渡、顶棚停留、切极落台、双球出场与重试复位。
- Unity 场景为 `Assets/Scenes/MagneticClimb.unity`，**Tools → Polarity Facility → Rebuild Magnetic Climb Scene** 可重新生成。

## 弹性装置

- 在功能演示列表按 `6`，再按 Enter。按住 `→` 或 `D` 让 B 球进入发射座。
- 按住空格压缩弹簧，装置上的行程灯亮满后松开，把球弹上对岸接收台。到座后再按一次 `→` 或 `D` 可观察普通滚动的结果。HUD 显示当前压缩、最大压缩和出射速度。
- 自动试玩验证普通滚动和浅压缩无法抵达高台、重试复位、蓄足后成功落台。Unity 中可用 **Rebuild Elastic Launcher Scene** 生成可编辑的基础场景。

## 磁力爬坡弹射

- 在功能演示列表按 `7`，再按 Enter。用 WASD 或方向键操控 A 球，按 `Q` 或空格随时切换 A 的极性。B 球固定于坡下支架。
- 先保持异极相吸，按住 `D` 或 `→` 助跑上坡。到坡面灯带附近切为同极，借 B 的排斥继续加速，从坡顶飞向接收台。灯带提示时机，接收台检测真实落点。
- A 球沿坡滚动、离坡和落台均由刚体与场景碰撞决定。自动试玩比较始终相吸、提前切极和在灯带附近切极，并验证横向操控。Unity 中用 **Rebuild Magnetic Ramp Scene** 生成基础场景。

## 磁场偏转

- 在功能演示列表按 `8`。用底部滑杆连续调整方位角、俯仰角和 1–16 m/s 的发射速率。也可按住方向键瞄准，按住 `−` / `+` 调速，按 `Tab` 切换四个发射口。点击「发射」或按 `Enter`。
- 数字 `1 / 2` 设为 +Y / −Y，`3 / 4` 设为 +Z / −Z，`5 / 6` 设为 +X / −X。`V` 在斜视、俯视与两个侧面视图间切换。
- `Q` 切换电荷符号，`F` 开关磁场。场向箭头沿箭身流动，⊙ 和 ⊗ 分别表现为扩张与收缩的脉冲。
- 白线、蓝线和金线分别标记入场直线、场内轨迹和出场切线。虚线预览无磁场路线，可瞄准穿过场区或从旁边掠过。HUD 显示入场与出场速率及偏转角。
- 每次发射使用当前速率和入射角。球在场内按 `q(v × B)` 的解析解推进，实际越过场区边界后沿切线直行。Unity 中用 **Rebuild Magnetic Field Scene** 生成基础场景。

## 试玩

- Windows 包解压后运行 `PolarityFacility.exe`，Enter 开始。
- 前三项演示中，A 球用 WASD 移动、Q 切极，B 球用方向键移动、右 Shift 切极。Tab 交换两组键位的目标球，R 重开。其他演示的操作见各自章节。
- 功能演示保留操作、目标与状态反馈。完整课堂演示路线见配套 Word。

## Unity 工程

1. 解压源码并在 Unity Hub 添加项目目录。
2. 打开 `Assets/Scenes/PolarityFacility.unity`，点击 Play 后选择 Game 视图。
3. 在 Tools → Polarity Facility → Physics Lab 运行 7 项检查。
4. `Assets/Scripts/MagnetRules.cs` 包含磁力与触发条件，`FacilityLevel.cs` 负责物理步进及视效。生成器位于 `Assets/Editor/FacilityBuilder.cs`。使用场景重建菜单前请另存自己的场景修改。
5. 可通过 Unity Build Settings 构建 Windows x64。程序会在纯本地运行。

## 实践范围

双球磁力演示实现接触锁定、凹槽锚定、排斥弹射、距离牵制、固定磁极、双球压盘与出场。配重转移演示增加动态质量，磁轨演示增加可翻转的环境磁极。泵涌演示使用弹性反弹墙积累速度并飞越断口，磁吸攀壁演示验证墙面与顶棚吸附、切极落台和双球协作。在线联机属于后续功能。

采用 unity-dod-architecture、ui-imgui、unity-ui-ux-checklist 的工作流，借鉴 unity-development 的本地验证顺序。相关原始文档见配套 Word。
