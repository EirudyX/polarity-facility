# 极性失控 Polarity Facility

《极性失控》前期策划案的 Unity 3D 双球物理解谜切片。场景、美术与程序在工程内可编辑。原切片使用 Unity 2022.3.58f1c1，无第三方运行时插件；当前关卡分支使用 Unity 6000.3.25f1。

前三关可在 Windows 三关联跑包内试玩。第三关已完成首次接应、交替值守、双端合闸和主接收台四个房间，回放及测量结果见[第三关验收记录](docs/归档/第三关互为开关验收.md)。

当前制作请先读[三关统一美术与跨关验收规范](docs/归档/三关统一美术与跨关验收规范.md)，再看[第三关三维场景重建指导](docs/归档/小关三-互为开关-制作与验收指导.md)。

## 第一、二关完整实机录像

| 01 · 断层滑行 | 02 · 双仓电磁车 |
|---|---|
| [![断层滑行实机截帧](docs/videos/collapse-full.jpg)](docs/videos/collapse-full.mp4) | [![引力井实机截帧](docs/videos/rover-full.jpg)](docs/videos/rover-full.mp4) |
| [完整录像 · 03:25](docs/videos/collapse-full.mp4) | [完整录像 · 02:03](docs/videos/rover-full.mp4) |

两段均为 Windows 自动输入实机录像，从实验室或车辆出发录到各自结算，含 HUD。视频为无声 H.264，1280×720，25 fps。若网页未直接播放，点击视频文件页的 Download raw file。游戏内保留机械、碰撞和操作音效。

第一关增补了收集粒子、破盾飞散、擦边光迹、坍塌尘雾和封分庆祝。第二关增补炮台随动与后坐、分区指示灯、推进光迹和不同障碍的碎件。下方短片记录旧版错弯坠落和重试，完整录像使用本轮精修版。

### 第二关 · 失误与重试短片

[![第二关双人高速驾驶回放](docs/videos/rover-preview.jpg)](docs/videos/rover-duo.mp4)

[观看或下载 MP4](docs/videos/rover-duo.mp4) · [操作说明](docs/第一二关同屏试玩说明.md) · [关卡方案](docs/三关精修/02_双仓电磁车.md)

视频取自 Windows 实机的固定步自动输入回放，保留 HUD，按原速剪辑，无音轨。包含错弯撞墙、路板坠落、弯前重试、异极充电、双锁、引力井和曲率冲撞。

历史策划、已执行的制作指导、旧交接与验收记录见[文档归档](docs/归档/README.md)。

## 三关试玩

- Windows 试玩包从 `Build/Windows-Campaign/PolarityFacility.exe` 启动。分发时保留整个 `Windows-Campaign` 文件夹。在 Unity 6000.3.25f1 中打开 `Assets/Scenes/LevelMenu.unity` 也可直接试玩。
- 选关页按 `1`、`2`、`3`，或点击关卡。前两关结算后按 Enter 进入下一关。`D` 打开原有功能演示。按 Esc 返回选关。
- 第三关「互为开关」采用本地双人合屏。A 用 `A/D`、`Q`、空格，B 用左右方向键、右 Shift、右 Ctrl 或小键盘 0。两球分别移动、切极和蓄力。站上台面自动压下开关。`R` 回最近的安全点，`M` 静音，`F3` 减弱闪光，`F4` 切换 HUD。
- 第三关路线依次为换手接应、交替供电、双端合闸和主接收台。同步值只影响灯带、转子和声音。完成合闸后可按 Enter 跳过演出。
- 编辑器菜单 **Tools → Polarity Facility → Build Three-Level Campaign for Windows** 运行规则检查并生成三关包。**Rebuild Mutual Switch Scene** 重建第三关；**Build Mutual Switch for Windows** 生成含选关页的第三关独立包。

第三关可用固定步回放复验。用 `-mutualProof` 走完四段，用 `-mutualG0` 单独复验首房及撤桥后的复位。截图、原始回放和日志写到 `Logs`。

```powershell
New-Item -ItemType Directory -Force Logs | Out-Null
$proof = Join-Path (Resolve-Path Logs) 'mutual-proof'
& .\Build\Windows-Campaign\PolarityFacility.exe -mutualProof $proof -logFile "$proof.log"
```

## 第一关 · 断层滑行

- 用 Unity 打开 `Assets/Scenes/LevelMenu.unity`，点击 Play 后选择「第 1 关 · 坍塌」或按 `1`。也可以直接打开 `Assets/Scenes/CollapseRun.unity`。
- 实验区采用本地双人透视分屏。A 球用 WASD 在房间内移动、Q 切极、空格蓄力，在发光的工位地垫上按 E 看说明。B 球用方向键移动、右 Shift 切极、右 Ctrl 或小键盘 0 蓄力，在地垫上按 / 看说明。两球都进到中间门口后，镜头平滑切到 23° 斜坡的侧视。闯关时球会自动下滑，用 A / D 或左右方向键调整节奏。
- 单球死亡时，幸存者可继续滑行。A 连按六次 `E`、B 连按六次 `/`，等待安全轨重组；双灭才自动退到检查点。两人也可在 2.5 秒内分别按 `R` 和 `P` 同意共同重开。Esc 返回选关页。
- 双球接力处两球保持负电，前球临近断口时松开蓄力键，后球靠近提供排斥助力。前球落在接收区后点亮电场，后球保持负电滑过。新版路线有六个机房和末段接力井，共 11 个检查位。带教学的固定步回放约 3 分 02 秒，不计实验区。
- **Tools → Polarity Facility → Build Collapse Prototype for Windows** 构建至 `Build/Windows-Collapse`。路线数据在 `Assets/Scripts/CollapseRoute.cs`，碰撞和生命状态分别由 `CollapseGuardContacts.cs` 和 `CollapseLife.cs` 维护。结果见[第一关第二版验收](docs/归档/第一关第二版验收.md)。
- 第一关样段现有独立的激光高度标记、按模拟行程更新的活塞状态表和电磁场边界。A/B 各自显示身份与途中提示。`F3` 切换减少晃动，`M` 静音。规则回归、复位结果和对照截图见[第一关样段验收记录](docs/归档/第一关样段验收记录.md)。

[第一、第二关交付复验](docs/归档/第一第二关交付复验.md)列出本版自动回归、跨关验证和真人验收步骤。

## 第二关驾驶与回放

从菜单按 2 进入，Enter 出发。F1 暂停看键位，F2 切换单人调试，Tab 换球，F3 弱动，F4 单独练习 814–1000 m 的双锁与落柱。F8 查看车辆、车轮和路面边界。

- 中槽持续转向，正左负右。脱槽制动，边缘停稳。240、752、1600 m 三个弯分别双正、双负、双负，保持到入口至少 0.30 秒。失误后撞墙坠落，即使满血也会重试。
- A 前槽用 Q/E 瞄准，空格发射。B 用 1/2 瞄准，/ 发射。904 和 2010 m 双锁在 1.5 秒内同步击中。每发 8 电。
- 车体与球按旧版 80% 装配。巡航 16 m/s，推进 24 m/s，曲率 32 m/s。左 Shift 或右 Ctrl 推进耗 18 电。贴边安全通过可加速 1 秒，不回电。
- 初始电量 80，不自然恢复。异极双后槽稳定 0.25 秒后每秒 +24，电池 +30。没电也能移球和切极。引力区双负进中槽保持 0.45 秒。
- 规则与回归用例见 `RoverCourse.cs`、`RoverTests.cs`。场景沿用 `Assets/Scenes/DetachPod.unity`，运行脚本为 `RoverRun.cs` 与同目录其他 Rover 分部类。

在项目根目录构建后，可用以下命令跑全程。若需录制完整录像，在窗口模式分别运行 `-fullFilm -collapseProof 输出前缀` 与 `-fullFilm -detachProof 输出前缀`。请给每次录制指定独立的已存在目录和新前缀，按 25 fps 编码 JPG 序列。改用 `-detachSectionProof` 可跑练习段。加 `-roverFilm` 时使用窗口模式并输出连续 JPG，按 25 fps 编码。

```powershell
New-Item -ItemType Directory -Force Logs | Out-Null
$prefix = Join-Path (Resolve-Path Logs) 'rover'
& .\Build\Windows-Campaign\PolarityFacility.exe -detachProof $prefix -logFile "$prefix.log"
```

## 配重试验场美术样板

- 运行 `Build/Windows-FoundryPreview/PolarityFacility.exe` 进入独立样板。按 Enter 开始，A 球用 WASD 和 Q，B 球用方向键和右 Shift，按 R 重试。
- 样板复用配重演示的路线与物理，展示废弃工厂的钢构、蓝色磁雾、荧光球壳和接收台升桥反馈。首轮云上版本保存在 `Build/Windows-ArtPreview`，可用于对照。
- Unity 中使用 **Tools → Polarity Facility → Rebuild Art Preview** 生成可编辑的样板。**Build Art Preview for Windows** 会重建独立包。生成场景和材质位于 `Assets/Art/FacilityPreviewGenerated`，可由场景生成器还原。

## 选关与功能演示

- 完整试玩包构建到 `Build/Windows-FoundryConsole/PolarityFacility.exe`。五项演示采用废弃磁力工厂的美术方案，各自保留原有路线和机关。启动页的「第 1 关」进入坍塌原型，「第 2 关」进入双仓电磁车。
- 点击「进入功能演示」或按 `D` 打开演示列表。点击项目或按上下键切换实机预览，按 Enter 或点击「进入演示」打开所选项目。数字 `1` 到 `5` 可直达双球磁力、配重转移、可翻转磁轨、泵涌和磁吸攀壁。进入房间后按 Enter 开始。
- 演示内按 Esc 返回演示列表，按 `R` 重开。完成后可点击「返回演示列表」或「重试」，也可以用相应快捷键。在列表按 Esc 或点击「返回选关」回到启动页。
- 在 Unity 中使用 **Tools → Polarity Facility → Rebuild Foundry Demos** 生成五个带美术的场景并打开选关页，再按 Play。通过 **Build Demo Menu for Windows** 可生成完整试玩包。
- 以下命令会对启动页和演示列表截图，分别打开五个场景，自动跑通每个演示并验证返回列表。`-facilityCampaign` 沿用旧版的自动验证参数名。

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

## 试玩

- Windows 包解压后运行 `PolarityFacility.exe`，Enter 开始。
- 前三项演示中，A 球用 WASD 移动、Q 切极，B 球用方向键移动、右 Shift 切极。Tab 交换两组键位的目标球，R 重开。泵涌与磁吸攀壁的操作见各自章节。
- 功能演示保留操作、目标与状态反馈。完整课堂演示路线见配套 Word。

## Unity 工程

1. 解压源码并在 Unity Hub 添加项目目录。
2. 使用 **Tools → Polarity Facility → Rebuild Foundry Demos** 生成工厂场景并打开选关页，随后点击 Play。在 `Assets/Scenes/` 中也可单独打开原型场景试玩。
3. 在 Tools → Polarity Facility → Physics Lab 运行 7 项检查。
4. `Assets/Scripts/MagnetRules.cs` 包含磁力与触发条件，`FacilityLevel.cs` 负责物理步进及视效。生成器位于 `Assets/Editor/FacilityBuilder.cs`。使用场景重建菜单前请另存自己的场景修改。
5. 可通过 Unity Build Settings 构建 Windows x64。程序会在纯本地运行。

## 实践范围

双球磁力演示实现接触锁定、凹槽锚定、排斥弹射、距离牵制、固定磁极、双球压盘与出场。配重转移演示增加动态质量，磁轨演示增加可翻转的环境磁极。泵涌演示使用弹性反弹墙积累速度并飞越断口，磁吸攀壁演示验证墙面与顶棚吸附、切极落台和双球协作。在线联机属于后续功能。

采用 unity-dod-architecture、ui-imgui、unity-ui-ux-checklist 的工作流，借鉴 unity-development 的本地验证顺序。相关原始文档见配套 Word。
