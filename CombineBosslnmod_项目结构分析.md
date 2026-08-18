# CombineBosslnmod — 项目结构分析（记忆档案）

> 分析日期：本会话。作者 loonai 的杀戮尖塔 2（Slay the Spire 2, StS2）Boss 模组。
> 作用：本文件用于在后续会话中快速恢复对该项目的完整认知。

---

## 1. 项目概览

- **项目名**: `STS2-CombineBossln-mod`（文件夹名 / 工程显示名 / README 标题；由 CombineBosslnmod 改名而来）
- **Mod ID**: `CombineBosslnmod`（`CombineBosslnmod.json` 中的 `id`；**内部 ID 与 DLL 名保持不变**——已安装模组与 Steam 工坊条目绑定该 ID，改名会破坏加载与上传）
- **内容**: 在第三层（Act 3，游戏内称 Glory）添加一个原创 Boss
  - 旧版（v1.0.0 简单版）：**究级混合怪**，200 HP，10 伤害单一攻击（工作目录里的构建产物即此版）
  - 现行版（已装进游戏/发布）：**实验体门扉型女王沙漏**（英文名 "Test Subject Door Queen Hourglass"，代码名 `CombineBossln`）
- **框架**: 依赖 RitsuLib（`STS2-RitsuLib` ≥ 0.5.11），Harmony 补丁，Godot 4.5.1 (.NET 9, C#)
- **玩法机制**: 三阶段 Boss（188/388/588 HP，进阶难度加成），每阶段死亡后复活（共 3 条命），携带爪牙**火炬头聚合体**（TorchHeadAmalgam）一同出战；机制参考原版 Boss 实验体（TEST_SUBJECT）、永世沙漏（AEONGLASS）、门扉缔造者（DOORMAKER）、女王（QUEEN）。
- **发布状态**: Steam Workshop（ModUpload 目录，当前 visibility=private）；已安装到游戏 `mods/` 目录。

---

## 2. 开发资源速查（★ 作者指定，开发时可自由调用）

> 以下资源由作者明确指定：**开发过程中（写代码、查原版实现、改配置、找素材）可自由调用，无需再询问**。

| 资源 | 路径 | 用途 |
|---|---|---|
| 开发引用 DLL | `D:\Desktop\project\sts2mod\dll` | 编译引用目录：`sts2.dll`、`0Harmony.dll`、`GodotSharp.dll`（含 `mods\` 子目录，STS2-RitsuLib.dll 在那里） |
| 开发文档 | `D:\Desktop\project\sts2mod\ModKaiFaWenDang` | RitsuLib 中文教程合集：`具体开发模板.doc/txt`、`杀戮尖塔模组开发档案.doc/txt`（卡牌/遗物/Boss/本地化/配置/动态变量/计算变量等章节）+ Boss 参考图（Door_maker / Aeonglass / Test_subject / Queen） |
| 游戏根目录 | `D:\SteamLibrary\steamapps\common\Slay the Spire 2` | 可运行游戏验证；`mods\` 安装/替换模组；`data_sts2_windows_x86_64\` 含游戏程序集（sts2.dll）、.NET 9 运行时、GodotSharp.dll |
| 游戏反编译工程 | `D:\Desktop\project\sts2mod\symod\ceshi1` | 用 GDRE 工具解包出的**原版游戏 Godot 工程**：`project.godot`、`scenes\game.tscn / run.tscn`、`shaders\*.gdshader`、`themes\`、`fonts\`、`images\`、`debug_audio\`、`localization\`、`_mono_referenced_assemblies\`（游戏 .NET 程序集）等，可作原版实现/资源的直接参考 |

---

## 3. 目录布局（重要路径）

```
D:\Desktop\project\sts2mod\                          ← 模组工作区（mod 开发中枢）
├── STS2-CombineBossln-mod\                         ← 当前工作目录：构建产物输出（dll/json/pck + README×2）
│   ├── CombineBosslnmod.dll   (17,920 B)            ← 旧版 v1.0.0 简单版 DLL（200HP/10伤）
│   ├── CombineBosslnmod.json  (414 B)               ← 旧版元数据（描述：究级混合怪）
│   └── CombineBosslnmod.pck   (747,036 B)           ← 旧版资源包（hourglass 纹理等）
├── symod\STS2-CombineBossln-mod\                   ← ★ 真正的 Godot C# 源码工程（git 仓库）
│   ├── CombineBosslnmod.csproj / .sln / project.godot / export_presets.cfg
│   ├── CombineBosslnmod.json   (453 B, 现行版元数据)
│   ├── CombineBosslnmod.pck   (2,994,116 B)         ← 现行版资源包（构建于源码旁）
│   ├── icon.svg / ws.png                            ← 图标 / 工坊图
│   ├── Scripts\                                     ← C# 源码（8 个文件，见 §6）
│   ├── Localization\eng.json / zhs.json             ← 嵌入 DLL 的本地化（RitsuLib I18N）
│   ├── CombineBosslnmod\                            ← modid 资源文件夹（Godot 资源）
│   │   ├── images\        combine_boss*.png、hourglass.png、grasp/hunger/scrutiny_power.png
│   │   ├── localization\  eng/zhs × {afflictions, encounters, monsters, powers}.json
│   │   └── visuals\       combine_bossln_encounter.tscn
│   ├── images\atlases\...  power_atlas.sprites\*.tres + doormaker_power_atlas.png
│   ├── images\powers\...   combine_bosslnmod_power_*.png
│   ├── scenes\cards\overlays\afflictions\devoured.tscn / weighted.tscn
│   └── shaders\afflictions\devoured.gdshader
├── symod\ceshi1\                                    ← ★ 原版游戏反编译 Godot 工程（GDRE 解包，见 §2）
├── dll\                                             ← ★ 开发引用 DLL（sts2.dll / 0Harmony.dll / GodotSharp.dll，见 §2）
├── ModKaiFaWenDang\                                 ← ★ RitsuLib 中文开发文档（见 §2）
├── ModUpload\CombineBosslnmod\                      ← Steam 工坊上传包（workshop.json + content\）
├── reflection_dump\                                 ← 游戏反编译资料（doormaker_full.cs 等）
├── pck_check\ / pckcheck2\                         ← PCK 检查工具
└── combine_bossln_diag.txt                          ← 运行时诊断日志（BossContent.WriteDiag 写入）

游戏安装（用于运行/验证）:
D:\SteamLibrary\steamapps\common\Slay the Spire 2\   ← ★ 游戏根目录（见 §2）
├── mods\CombineBosslnmod\   ← 已安装的现行版（dll 70,656 B / json / pck 2,994,116 B）
├── mods\STS2-RitsuLib\      ← RitsuLib 0.5.11（STS2-RitsuLib.dll 8.35MB + pdb）
└── data_sts2_windows_x86_64\  ← .NET 9 运行时 + sts2.dll 等游戏程序集
```

> **改名记录（本次会话）**：项目名/文件夹名已统一改为 `STS2-CombineBossln-mod`——
> ① 当前工作目录：`D:\Desktop\project\sts2mod\STS2-CombineBossln-mod`（旧文件夹 `...\sts2mod\CombineBosslnmod` 因被本会话进程占用而无法删除，残留为空壳，**会话结束后可手动删除**）；
> ② 桌面副本：`D:\Desktop\STS2-CombineBossln-mod`（完整可构建副本：源码 + dll/json/pck + README，已剔除 .git/.godot 缓存）；
> ③ 源码工程：`D:\Desktop\project\sts2mod\symod\STS2-CombineBossln-mod`；
> ④ `project.godot` 的 `config/name` 已改为 `STS2-CombineBossln-mod`；README 标题同步更新。
> 注意：源码工程内的 **modid 资源文件夹仍叫 `CombineBosslnmod\`**（res://CombineBosslnmod/... 路径被代码硬编码，不能改）；游戏 `mods\CombineBosslnmod`、`ModUpload\CombineBosslnmod` 目录名保持原样。

---

## 4. 构建产物与打包格式

### 4.1 三个文件（旧版工作目录 / 现行版同理）
| 文件 | 作用 |
|---|---|
| `*.dll` | 编译后的 C# 模组代码（Godot .NET 程序集，net9.0，引用 GodotSharp 4.5.1 / sts2 / STS2-RitsuLib / 0Harmony） |
| `*.json` | 模组元数据：`id`、`version`、`author`、`description`、`has_pck`、`has_dll`、`dependencies`（STS2-RitsuLib）、`affects_gameplay` |
| `*.pck` | RitsuLib 自定义 Godot 资源包（GST2 格式） |

### 4.2 PCK 内部结构（RitsuLib "GST2" 自定义格式）
- 头部为 Godot 标准 PCK 头（`GDPC`, format 3, Godot 4.5.1, ver_string="p\0"）
- 之后是多个 **GST2 区块**（自定义 magic），每个区块 ≈ 一个 `.ctex` 纹理：
  `"GST2" + version(1) + width + height + 若干标志 + size + RIFF/WEBP(VP8L) 图像数据 + Godot .ctex 文本元数据`
- 文本资源直接内嵌：`Localization/*.json`（eng/zhs 本地化）、mod 自身 `*.json` 元数据副本、`.import` 文件、`project.binary`（Godot 工程配置：app 名 CombineBosslnmod、features "4.5/C#/Forward Plus"）、`.godot/global_script_class_cache.cfg`、`.godot/uid_cache.bin`
- 末尾是**文件索引表**：源路径清单（`res://...`）+ 每个内嵌文件的 path/offset/size/MD5；C# 脚本在 pck 里是 1 字节占位（真实代码在 DLL）
- 注意：模组可引用**游戏自带的资源路径**（如 `res://images/atlases/doormaker_power_atlas.png`、`res://images/powers/*.png`），这些也被打进 pck

---

## 5. 构建方式（csproj 要点）

`symod\STS2-CombineBossln-mod\CombineBosslnmod.csproj`:
- `Sdk="Godot.NET.Sdk/4.5.1"`，`TargetFramework=net9.0`，`LangVersion=13.0`，`Nullable=enable`，`AllowUnsafeBlocks=true`
- 引用：`sts2.dll`、`0Harmony.dll`（`$(DllDir)` = `D:\Desktop\dll`）、`STS2-RitsuLib.dll`（`$(DllDir)\mods\`）
- `Localization\*.json` 作为 **EmbeddedResource** 嵌入 DLL（RitsuLib I18N 读取）
- 自定义 Target "Copy Mod"：编译后把 dll+json 复制到 `$(DllDir)\mods\CombineBosslnmod\`
- 资源包（pck）由 Godot 编辑器按 `export_presets.cfg` 导出（主场景空、仅打包资源；场景 = 原版游戏场景）

---

## 6. C# 源码结构（`Scripts\`，现行版 8 个文件）

| 文件 | 类 | 职责 |
|---|---|---|
| `Entry.cs` | `Entry` `[ModInitializer("Init")]` | 模组入口：注册 Godot 脚本、`ModTypeDiscoveryHub.RegisterModAssembly`、I18N 本地化、`Harmony("sts2.loonai.CombineBosslnmod").PatchAll()`、`CreateContentPack(...).Monster<CombineBossln>().Power×4().Affliction×2().ActEncounter<Glory, CombineBosslnEncounter>().Apply()`、注册模组设置页；含资源/怪兽诊断代码 |
| `BossContent.cs` | `BossContent` | 常量 `ModId`、`LocTableId`（RitsuLib I18N 表 ID）、`WriteDiag()` 诊断日志（写 user:// 与 `D:\Desktop\combine_bossln_diag.txt`） |
| `CombineBossln.cs` | `CombineBossln : ModMonsterTemplate` | **Boss 本体**（见 §7） |
| `CombineBosslnEncounter.cs` | `CombineBosslnEncounter : ModEncounterTemplate` | Boss 遭遇：`RoomType.Boss`，Slots `["amalgam","combine_boss_ln"]`，携带 TorchHeadAmalgam；地图图标/战斗场景/相机参数（参照女王） |
| `CombineBosslnPowers.cs` | `CombineBossAdaptablePower`（阶段复活，防战斗结束）、`ScrutinyPower`（细看：阻止玩家回合内抽牌）、`HungerPower`（饥饿：攻击/技能牌附吞噬+消耗）、`GraspPower`（紧握：出牌耗能） | 自定义 Power（全部 `PowerStackType.Single`） |
| `CombineBosslnAfflictions.cs` | `Devoured`（吞噬：附加消耗）、`Weighted`（沉重：打出失去能量） | 自定义卡牌 Affliction |
| `CombineBosslnPatches.cs` | `CombineBosslnCreateVisualsPatch`（Harmony Prefix 拦截 `MonsterModel.CreateVisuals` 提供沙漏立绘）；空类 `CombineBosslnPatches`（曾放"进阶10固定第二个 Boss"补丁，因黑屏已删） | 立绘补丁 |
| `EncounterTitlePatch.cs` | `EncounterTitlePatch` | Harmony Prefix 拦截 `EncounterModel.Title` getter（非虚属性），返回本地化遭遇名 |

### 命名/ID 规则（RitsuLib）
- 内容 ID 前缀：`{MODID}_{类别}_{类名大写snake}`，例如
  - 怪兽：`MONSTER.COMBINE_BOSSLN`（ModelDb 键）
  - 能力：`COMBINE_BOSSLNMOD_POWER_COMBINE_BOSS_ADAPTABLE_POWER` 等
  - 吞噬：`COMBINE_BOSSLNMOD_AFFLICTION_DEVOURED`
- 本地化键：`{上述ID}.title / .description / .smartDescription / .extraCardText`

---

## 7. Boss 机制（CombineBossln，源码即文档）

### 血量/伤害（初始 → 进阶）
- 阶段 HP：P1 188→212，P2 388→436，P3 588→660（`AscensionHelper`，ToughEnemies）
- 伤害（DeadlyEnemies）：饥饿撕咬 30→36；眼部激光 12×4 击→14；燃烧 10×2 击→12；P3 撕咬 10×3；P3 激光 45→52

### 状态机（`GenerateMoveStateMachine`）
- 阶段1循环：HUNGER_BITE → EYE_LASER → BURNING → 循环
- 阶段2循环：HUNGER_BITE_PLUS → EYE_LASER_PLUS → BURNING_PLUS → 循环（次数 3+N，N=该行为已用次数）
- 阶段3循环：HUNGER_BITE_PLUSPRO → EYE_LASER_PLUSPRO → BURNING_PLUSPRO → 循环
- 复活行为 `COMBINE_RESURRECT_MOVE`（HealIntent+BuffIntent，`MustPerformOnceBeforeTransitioning`）→ `COMBINE_PHASE_BRANCH` 条件分支按 `Respawns` 数进入 P2/P3
- 行为效果：
  - 撕咬：移除自身临时 buff → 施加饥饿 → 攻击
  - 激光：移除临时 buff → 施加细看 → 多段攻击 → 获得 33 格挡
  - 燃烧：移除临时 buff → 施加紧握 → 攻击 → `IncreaseWitherIntensity`（升级玩家所有凋萎 + 洗入 1 张凋萎 + 获得 3+N 力量）→ `HandleAmalgam`（聚合体死亡则召唤，否则+1/2/3 力量）→ 获得覆甲 5/10/15
  - P3 燃烧额外：洗入 5 张灼伤、固定 3 力量
- 指定回合效果（`BeforeSideTurnStart`，被眩晕延迟）：
  - 回合1：1 层硬化外壳（回合结束移除）
  - 回合2：玩家 3 层魂缚锁链（同女王）
  - 回合3：玩家 99 层脆弱+虚弱+易伤
- 复活流程：`CombineBossAdaptablePower.AfterDeath` → `TriggerDeadState`（播放 DeadTrigger 动画）→ `ResurrectMove`（RespawnTrigger 动画 + 等待 1.2s → `Revive` 恢复对应阶段满血 → 阶段 buff）→ P3 后移除复活能力
- 阶段 buff：P1 激怒3+凋萎存在10；P2 疼痛戳刺1+凋萎存在8；P3 天罚1+凋萎存在8
- 立绘：`BuildCreatureVisuals()` 用 `res://CombineBosslnmod/images/hourglass.png`（1111×1477）按高 497 等比缩放构建 Sprite2D（非 Spine），Bounds/CenterPos/IntentPos 参照女王

---

## 8. 本地化

- 嵌入 DLL：`Localization\{eng,zhs}.json`（boss 名、遭遇名、4 能力、2 affliction 的全部文本）
- 资源包内：`CombineBosslnmod\localization\{eng,zhs}\{afflictions, encounters, monsters, powers}.json`
- 键示例：`combine_boss_ln.name`（名称）、`combine_boss_ln_encounter.title`（遭遇名）、`COMBINE_BOSSLNMOD_POWER_SCRUTINY_POWER.title/description/smartDescription`
- 文本支持 Godot BBCode（[gold]、[blue]）、SmartFormat 变量（{Amount:energyIcons()}、{Damage:diff()}）

---

## 9. 依赖与参考（游戏侧）

- 游戏程序集：`sts2.dll`（`MegaCrit.Sts2.*` 命名空间：Commands/Creatures/Models/MonsterMoves/Nodes/Combat/Rooms/Acts...）
- 框架：`STS2-RitsuLib.dll`（`STS2RitsuLib.*`：Scaffolding.Content 的 ModMonsterTemplate/ModEncounterTemplate、Interop.RitsuLibFramework、Settings 等）
- 补丁：0Harmony 2.4.2
- 参考的现成 Boss 类：`TorchHeadAmalgam`（聚合体）、`Glory`（第三层 Boss 池）、`Wither`/`Burn`（卡牌）、`WitheringPresencePower`/`EnragePower`/`PainfulStabsPower`/`NemesisPower`/`PlatingPower`/`HardenedShellPower`/`ChainsOfBindingPower`/`FrailPower`/`WeakPower`/`VulnerablePower`/`StrengthPower`（均为原版 Power）
- 反编译参考资料在 `reflection_dump\`（doormaker_full.cs、creature_full.cs、affliction_model.cs、list_monsters.txt、acts.txt 等）
- 原版场景/着色器/资源直接参考 `symod\ceshi1\`（解包工程，见 §2）

---

## 10. 开发工具链（工作区内）

- Godot 4.5.1 mono 编辑器（`symod\godot\`）+ 导出模板；GDRE tools（`symod\gdretool\`，游戏 pck 解包，产出 `symod\ceshi1\`）
- `dll\`：sts2.dll / 0Harmony.dll / GodotSharp.dll（编译引用，注意 csproj 里写的是 `D:\Desktop\dll`）
- ModUploader（`ModUpload\`）：Steam 工坊上传
- `ModKaiFaWenDang\`：RitsuLib 中文教程合集（卡牌/遗物/Boss/本地化/配置/动态变量等章节 + `具体开发模板`）
- 诊断：BossContent.WriteDiag → `user://combine_bossln_diag.txt` 与 `D:\Desktop\combine_bossln_diag.txt`（工作区根目录有副本 `combine_bossln_diag.txt`，记录过立绘构建成功与 `MONSTER.COMBINE_BOSSLN` 未注册异常——该异常来自早期 Entry.Init 中提前查询 ModelDb 的调试代码，现行版已用 try/catch 包裹）

---

## 11. 版本历史与已知坑

1. **v1.0.0 简单版**（`D:\Desktop\project\sts2mod\STS2-CombineBossln-mod\` 内 dll/json/pck）：究级混合怪，200 HP、10 伤害单攻击、单行为状态机；pck 仅含 hourglass.png 等少量资源
2. **现行版**（symod 源码 + 游戏已装 + 工坊）：三阶段复杂 Boss，内容大幅扩展
3. 已知坑（源码注释记录）：
   - "进阶10固定第二个 Boss" 补丁会导致第三层地图黑屏卡死 → 已移除，改用 `ActEncounter<Glory, ...>` 概率刷新
   - `EncounterModel.Title` 非虚属性 → 必须 Harmony 补丁
   - 地图刷新 Boss 黑屏 → 必须提供 RunHistoryIcon 资源（combine_boss_history.png/outline）
   - RitsuLib 运行时立绘工厂可能不生效 → 自带 `MonsterModel.CreateVisuals` Prefix 补丁兜底

---

## 12. 一句话总结

> 这是一个基于 **RitsuLib + Godot 4.5.1 (.NET 9) + Harmony** 的 StS2 第三层（Glory）三阶段原创 Boss 模组：
> 项目名 `STS2-CombineBossln-mod`（Mod ID 仍为 `CombineBosslnmod`），源码在 `symod\STS2-CombineBossln-mod`，
> 构建产物（dll/json/pck）在当前工作目录 `sts2mod\STS2-CombineBossln-mod`（旧版）与游戏 `mods\CombineBosslnmod`（现行版），桌面完整副本在 `D:\Desktop\STS2-CombineBossln-mod`，
> 核心为 `CombineBossln.cs`（Boss 状态机/复活/行为）、`CombineBosslnEncounter.cs`（遭遇）、`CombineBosslnPowers.cs`+`Afflictions.cs`（4 能力 2 吞噬）、
> `Entry.cs`（注册管线）、两个 Harmony 补丁（立绘 + 遭遇名），配沙漏立绘（hourglass.png）与中英双语本地化。
> 开发时随时可调用的资源：DLL 在 `D:\Desktop\project\sts2mod\dll`，文档在 `D:\Desktop\project\sts2mod\ModKaiFaWenDang`，
> 游戏在 `D:\SteamLibrary\steamapps\common\Slay the Spire 2`，原版反编译工程在 `D:\Desktop\project\sts2mod\symod\ceshi1`。
