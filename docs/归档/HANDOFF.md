# 《极性失控》团队工程交接

工程目录为 `polarity-facility-team`，Unity 版本为 `6000.3.25f1`。

## 当前进度

- 五项独立机制演示已经实现。提交 `9876be0` 是这五项演示的玩法和美术基线，包含废弃磁力工厂美术、选关页、演示列表与实机预览图、试玩 HUD 和完成界面。
- 「第 1 关 · 坍塌」接入了双人分屏实验室和小关一的短路线。主题、机制和后续路段的规划见[坍塌关卡策划案](坍塌关卡策划案.md)。小关一的 7–10 分钟正式路线、小关二和小关三仍待开发。选关页的「第 2 关」保留为待制作入口。
- 小关二《脱轨舱》原型已完成 v0.3 全要素实现，选关页「第 2 关 · 脱轨舱（原型）」（`Assets/Scenes/DetachPod.unity`）：6 段 1260m、3 槽位、电量/电池、单/双色墙 + 终点双色门、裂纹障碍 + 过载冲刺、贴边奖励、9 检查点、急转脱出与落地结算、程序化美术/6 段环境包/合成音效、默认单人可测（Tab 切球，F2 双人）。规则 `DetachPodCourse.cs`，检查与自动试玩 `DetachPodProof.cs`（T2-01～10 全 PASS + 自动通关），构建包 `Build/Windows-DetachPod`。设计见 `docs/归档/小关二-脱轨舱-细化设计稿.md`。
- 玩法原型强调发现机制后的可见回报。泵涌用「单次弹射滚回」和「积累速度后飞越断口」区分成败。磁吸攀壁用墙面、顶棚和切极落台打开另一颗球的路线。

| 键 | 演示与原始场景 | 试玩目标 |
| --- | --- | --- |
| 1 | 双球磁力 · `PolarityFacility.unity` | 利用吸引、接触锁定、凹槽锚定与排斥弹射，解开双球机关并到达出口。 |
| 2 | 配重转移 · `MassTransfer.unity` | 两球同时踩盘，将 B 的配重转给 A，弹射轻球跨隙触发升桥。 |
| 3 | 可翻转磁轨 · `RailRelay.unity` | A 踩盘翻转环境磁轨，B 保持极性通过转角，再为 A 开路。 |
| 4 | 泵涌 · `PumpSurge.unity` | A 固定。用空格或右 Shift 切换 B 极性，往返积速，越过断口并落在接收台。 |
| 5 | 磁吸攀壁 · `MagneticClimb.unity` | B 沿墙、圆角与顶棚移动，切极落台升桥。A 从前侧地面通路过桥，双球到达出口。 |

攀壁目前由 B 使用预设的墙面、圆角和顶棚路径。吸附通过弹簧约束、沿面驱动与重力补偿实现，切极时施加法线速度增量。通用磁面组件和两球均可攀壁是后续扩展点。

## 试玩与构建

1. 在 Unity Hub 添加团队工程，使用 `6000.3.25f1` 打开。
2. 选择 **Tools → Polarity Facility → Rebuild Foundry Demos**。它从 `Assets/Scenes/` 复制五个原型场景到 `Assets/Art/FacilityPreviewGenerated/`，应用工厂美术并打开 [LevelMenu.unity](../../Assets/Scenes/LevelMenu.unity)。点击 Play。直接从选关页运行时，编辑器优先加载工厂场景，生成前会加载原型场景。
3. 选关页按 `D` 或点击「进入功能演示」。列表里用上下键切换预览，按 Enter 进入，也可用数字 `1` 至 `5` 直达。场景内 Enter 开始，`R` 重试，Esc 返回演示列表。完成后也可用完成界面的按钮返回或重试。
4. 选择 **Tools → Polarity Facility → Build Demo Menu for Windows** 构建。脚本入口为 `PolarityFacility.FacilityBuilder.BuildDemoMenuWindows`，会先生成工厂场景，再运行物理规则检查并打包至 `Build/Windows-FoundryConsole/PolarityFacility.exe`。分发试玩时交付整个 `Windows-FoundryConsole` 目录。

从选关页选「第 1 关 · 坍塌」或直接打开 [CollapseRun.unity](../../Assets/Scenes/CollapseRun.unity) 可试玩坍塌关卡。**Tools → Polarity Facility → Build Collapse Prototype for Windows** 会单独生成 `Build/Windows-Collapse`。双球操作和工位说明见 [README.md](../../README.md)。

前三项中 A 球用 WASD 移动、Q 切极，B 球用方向键移动、右 Shift 切极，Tab 交换两组键位的目标球。攀壁中 A 用 A / D 移动，B 用方向键移动、右 Shift 或空格切极。蓝色 B 往左靠墙后，按上或右沿磁面前进，按下或左后退。

工厂生成目录、`Build/`、`Logs/`、`Library/` 均由 Git 忽略。工厂美术改动应落在生成器或对应源资产中，重建会覆盖生成目录。原型场景各自的 **Rebuild … Scene** 菜单也会重写对应场景，手改后运行前先保存一份副本。

## 接着改哪里

| 位置 | 职责 |
| --- | --- |
| [LevelNavigation.cs](../../Assets/Scripts/LevelNavigation.cs) | 正式关卡入口、五项演示登记、预览、场景切换、返回列表和自动巡回。预览图按场景名从 `Resources/FoundryInterface` 加载。 |
| [CollapseCourse.cs](../../Assets/Scripts/CollapseCourse.cs)、[CollapseContacts.cs](../../Assets/Scripts/CollapseContacts.cs) | 坍塌关卡的路线、双球物理、场区和实体碰撞。 |
| [CollapseRun.cs](../../Assets/Scripts/CollapseRun.cs)、[CollapseLaboratory.cs](../../Assets/Scripts/CollapseLaboratory.cs)、[CollapseShaftArt.cs](../../Assets/Scripts/CollapseShaftArt.cs) | 实验室到斜坡的过渡、途中指引及按路段布置的美术场景。 |
| [FacilityConsole.cs](../../Assets/Scripts/FacilityConsole.cs)、[FacilityHud.cs](../../Assets/Scripts/FacilityHud.cs)、[FacilityCompletionMenu.cs](../../Assets/Scripts/FacilityCompletionMenu.cs) | 共用 IMGUI 绘制、试玩 HUD 与通关操作。 |
| [MagnetRules.cs](../../Assets/Scripts/MagnetRules.cs)、[FacilityLevel.cs](../../Assets/Scripts/FacilityLevel.cs) | 磁力、锁定和牵制规则，以及前三项演示的物理、输入、出口与自动试玩。配重和磁轨各有独立机关组件。 |
| [PumpSurgeDemo.cs](../../Assets/Scripts/PumpSurgeDemo.cs)、[MagneticClimbDemo.cs](../../Assets/Scripts/MagneticClimbDemo.cs) | 泵涌与攀壁各自的玩法控制器和自动验证。轨道、落台或路径尺寸在相应文件的顶部定义。 |
| [DetachPodCourse.cs](../../Assets/Scripts/DetachPodCourse.cs)、`DetachPodFoundry.cs`（旧文件，现见 [DetachPodArtCore.cs](../../Assets/Scripts/DetachPodArtCore.cs)） | 小关二规则模拟（6 段路线/参数常量/槽位/电量/电池/冲刺/裂纹/墙/急转/终点门/检查点）与程序化美术场景（船体/槽位/闸墙/道具/背景/6 段环境包）。 |
| [DetachPodRun.cs](../../Assets/Scripts/DetachPodRun.cs)、[DetachPodAudio.cs](../../Assets/Scripts/DetachPodAudio.cs)、[DetachPodProof.cs](../../Assets/Scripts/DetachPodProof.cs)、[DetachPodBuilder.cs](../../Assets/Editor/DetachPodBuilder.cs) | 控制器 + HUD/结算（单人 Tab 切球）、程序合成音效与分层氛围、T2 检查 + 自动试玩截图、场景重建与 Windows 构建菜单。 |
| [FacilityArtBuilder.cs](../../Assets/Editor/FacilityArtBuilder.cs)、[FacilityFoundryDemos.cs](../../Assets/Editor/FacilityFoundryDemos.cs) | 工厂场景生成。前者负责入口、配重场景和共用美术，后者布置其余四个演示。 |
| [FacilityBuilder.cs](../../Assets/Editor/FacilityBuilder.cs)、[EditorBuildSettings.asset](../../ProjectSettings/EditorBuildSettings.asset) | Windows 构建与编辑器场景登记。Windows 完整包使用生成后的工厂场景数组，编辑器构建设置登记菜单和原型场景。 |

新增演示时，同步维护 `LevelNavigation.Demos`、工厂生成场景数组及编辑器的原型场景登记，并准备同名预览图与自动试玩路线。做正式关卡时，先定两关各自的机制组合及成功后的去向，再把场景接入占位入口。

## 回归验证

坍塌关卡的 Windows 包已构建成功。构建前检查通过双球立体移动、静电力、限位梁、实体碰撞和整条路线。Windows 包使用 `-collapseProof` 跑通实验室出口、坍塌路线、场区转向、双球接力及共同出口。

五项独立演示的 Windows 巡回待复验。完整 Windows 包构建后，从工程根目录执行以下 PowerShell。保持游戏窗口可以正常渲染，以便检查截图。

```powershell
$proofDir = Join-Path $env:TEMP ('polarity-proof-' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $proofDir | Out-Null
$prefix = Join-Path $proofDir 'proof'
$log = Join-Path $proofDir 'player.log'
$player = (Resolve-Path '.\Build\Windows-FoundryConsole\PolarityFacility.exe').Path
$playerArgs = '-facilityCampaign -facilityProof "{0}" -logFile "{1}"' -f $prefix, $log
$proof = Start-Process -FilePath $player -ArgumentList $playerArgs -Wait -PassThru
Get-Content -LiteralPath $log -Tail 30
if ($proof.ExitCode -ne 0) { throw "Automatic playthrough failed with exit code $($proof.ExitCode)" }
```

巡回成功的末尾日志为 `PASS demo navigation: all demos opened independently and returned to demo list`。编辑器内可从 **Tools → Polarity Facility → Physics Lab** 单独运行 7 项物理规则检查。

11 月 19 日的交接记录了工厂美术改造前的完整巡回通过，包含攀壁前侧通路修正版。泵涌旧版对照中，最佳单次弹射以 2.12 m/s 过线，在 x=4.52 滚回，坡顶为 x=5.22。另一条路线以 1.72 m/s 首次过线、积速后达 2.69 m/s，并在 x=6.08 落台。首次过线速度随切极时机变化。旧记录见提交 `1e0c10a` 的 `HANDOFF.md`。

## Git 和资料

- 远端为 [EirudyX/polarity-facility](https://github.com/EirudyX/polarity-facility)。坍塌关卡和五项演示的整合使用 `feature/mass-transfer-demo` 分支。核对本地进度可运行 `git status --short --branch` 和 `git log -5 --oneline`。
- 交接前已存在 5 个预览 JPEG 的 `.meta` 空格差异，以及 2 个未跟踪的 Unity 项目设置文件 `MultiplayerManager.asset` 和 `PackageManagerSettings.asset`。提交前可用 `git diff -w -- '*.meta'` 确认预览导入设置。
- 试玩细节见 [README.md](../../README.md)。前期策划案和美术参考图位于团队工程的上一级目录。
