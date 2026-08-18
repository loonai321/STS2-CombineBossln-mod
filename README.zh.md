# STS2-CombineBossln-mod — 实验体门扉型女王沙漏

一个 **《杀戮尖塔 2》（Slay the Spire 2）** 模组（项目名 **STS2-CombineBossln-mod**，Mod ID：`CombineBosslnmod`），为游戏添加了一个原创的**第三层（Glory）Boss**：**CombineBossln（实验体门扉型女王沙漏）**——融合了第三层的**四位 Boss**——**实验体（Test Subject）**、**永世沙漏（Aeonglass）**、**门扉缔造者（Door Maker）** 与 **女王（Queen）** 机制的怪物，并会与爪牙**火炬头聚合体（Torch Head Amalgam）** 一同出战。

## 关于这个 Boss

这是一个**三阶段**的巨型怪物，每个阶段被击败后都会**满血复活**——你需要击败它**三次**才能结束战斗。

| 阶段 | 基础血量（普通 → 进阶） | 特点 |
|---|---|---|
| 1 | 188 → 212 | 开局自带激怒 + 凋萎存在；行为循环：饥饿撕咬 → 细看激光 → 加大燃烧 |
| 2 | 388 → 436 | 获得疼痛戳刺；行为次数随使用次数递增（3+N 次） |
| 3 | 588 → 660 | 获得天罚；强化版行为、洗入 5 张灼伤、**不再复活** |

### 融合自第三层四位 Boss 的机制

- **实验体（Test Subject）** —— 阶段式复活：*适应*能力会在 Boss 死亡时阻止战斗结束，并触发进入下一阶段的复活流程。
- **永世沙漏（Aeonglass）** —— 对全体玩家施加凋萎存在；每次燃烧行为都会升级你所有的手牌/抽牌堆/弃牌堆中的凋萎，向弃牌堆洗入 1 张凋萎，并让 Boss 获得「愈演愈烈」的力量（3+N）。
- **门扉缔造者（Door Maker）** —— **饥饿 / 细看 / 紧握** 三种负面能力：饥饿会让你的攻击牌与技能牌附上【吞噬】（获得【消耗】），细看会阻止你回合内的正常抽牌，紧握会让你的卡牌附上【沉重】（打出时失去能量）。
- **女王（Queen）** —— 第 2 回合对玩家施加魂缚锁链；遭遇战的站位、怪物槽位、相机缩放与偏移均参照原版女王战。

### 其他战斗规则

- 指定回合效果（被眩晕时顺延）：**第 1 回合** → 硬化外壳；**第 2 回合** → 魂缚锁链；**第 3 回合** → 99 层脆弱 + 99 层虚弱 + 99 层易伤。
- 爪牙**火炬头聚合体**死亡后会被重新召唤，否则在 Boss 的燃烧行为中不断获得力量。
- 自定义**沙漏立绘**（Sprite2D）、自定义遭遇场景、地图节点图标与战绩图标。

## 前置要求

- **STS2-RitsuLib**（模组框架）**≥ 0.5.11** —— 必需依赖，请先安装。
- 兼容版本的《杀戮尖塔 2》。

## 安装方法

1. 先将 [STS2-RitsuLib](https://github.com/BAKAOLC/STS2-RitsuLib) 安装到游戏的 `mods/` 目录（Steam 创意工坊上也有整合版可订阅）。
2. 将本模组复制到游戏的 `mods/` 目录：

   ```
   mods/CombineBosslnmod/
   ├── CombineBosslnmod.dll
   ├── CombineBosslnmod.json
   └── CombineBosslnmod.pck
   ```

3. 启动游戏，在 游戏设置 → Mods 中启用本模组。

Boss 会概率刷新在第三层（Glory）的任意 Boss 地图节点，并始终携带火炬头聚合体出战。

## 从源码构建（开发者）

- 需要 **Godot 4.5.1（.NET / C#）** 与 **.NET SDK 9**。
- C# 源码位于 `Scripts/`；Godot 资源位于 `CombineBosslnmod/`（images、localization、visuals），以及 `scenes/`、`shaders/` 下的卡牌覆盖场景与着色器。
- `Localization/*.json` 会被嵌入 DLL（RitsuLib I18N 机制）；按类别的本地化文本随 PCK 打包在 `CombineBosslnmod/localization/{eng,zhs}/` 下。
- 引用 DLL（`sts2.dll`、`0Harmony.dll`、`STS2-RitsuLib.dll`）通过 `CombineBosslnmod.csproj` 中的 `DllDir` 属性解析——请按你的环境修改该路径。
- 用 Godot 导出预设导出资源包（`CombineBosslnmod.pck`），再编译 DLL。工程里的 `Copy Mod` MSBuild 目标会自动把编译产物 `dll` + `json` 复制到你的 mods 目录。

## 本地化

- 支持简体中文（`zhs`）与英文（`eng`）。
- 文本支持 Godot BBCode 与 SmartFormat 占位符（如 `{Damage:diff()}`、`{Amount:energyIcons()}`）。

## 致谢

- 作者：**loonai**
- 基于 [STS2-RitsuLib](https://github.com/BAKAOLC/STS2-RitsuLib)（作者 OLC）构建——本模组使用的《杀戮尖塔 2》模组框架。

---

*《杀戮尖塔 2》由 Mega Crit 开发。本模组为玩家自制内容，与官方无关联，亦未获得官方背书。*
