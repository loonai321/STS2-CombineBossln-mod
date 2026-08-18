# STS2-CombineBossln-mod — Test Subject Door Queen Hourglass

A **Slay the Spire 2** mod (project **STS2-CombineBossln-mod**, Mod ID: `CombineBosslnmod`) that adds an original **Act 3 (Glory) boss** to the game: **CombineBossln** (实验体门扉型女王沙漏 / "Test Subject Door Queen Hourglass") — a monstrous fusion of the **four Act 3 bosses** — **Test Subject**, **Aeonglass**, **Door Maker**, and **Queen** — which enters the arena together with a **Torch Head Amalgam** minion.

## The Boss

A three-phase colossus that **revives at full health after each phase** — you must defeat it **three times** to end the fight.

| Phase | Base HP (normal → Ascension) | Highlights |
|---|---|---|
| 1 | 188 → 212 | Starts with Enrage + Withering Presence; move loop: Hunger Bite → Eye Laser → Burning |
| 2 | 388 → 436 | Gains Painful Stabs; moves escalate in hit count (3 + times used) |
| 3 | 588 → 660 | Gains Nemesis; upgraded moves, shuffles 5 Burns into your deck, **no more revives** |

### Mechanics borrowed from the four Act 3 bosses

- **Test Subject** — phase-based revival: an *Adaptable* power stops the combat from ending on death and triggers the resurrection into the next phase.
- **Aeonglass** — Withering Presence applied to the whole party; every Burning move upgrades all your Wither cards, shuffles a Wither into your discard pile, and grants the boss *Increasing Intensity* Strength (3 + uses).
- **Door Maker** — the **Hunger / Scrutiny / Grasp** debuffs: Hunger afflicts your Attack & Skill cards with **Devoured** (they gain **Exhaust**), Scrutiny blocks your normal in-turn draws, Grasp afflicts your cards with **Weighted** (playing them costs Energy).
- **Queen** — round 2 applies **Chains of Binding** to the party; the encounter layout, monster slots, camera scaling and offsets follow the original Queen fight.

### Additional fight rules

- Scheduled effects (delayed if the boss is stunned): **Round 1** → Hardened Shell; **Round 2** → Chains of Binding; **Round 3** → 99 Frail + 99 Weak + 99 Vulnerable.
- The **Torch Head Amalgam** minion is summoned again if it dies; otherwise it gains Strength on the boss's Burning moves.
- Custom **hourglass artwork** (Sprite2D), a custom encounter scene, map node icon and run-history icons.

## Requirements

- **STS2-RitsuLib** (mod framework) **≥ 0.5.11** — required dependency, install it first.
- A compatible Slay the Spire 2 build.

## Installation

1. Install [STS2-RitsuLib](https://github.com/BAKAOLC/STS2-RitsuLib) into the game's `mods/` folder (a variant pack is also distributed on the Steam Workshop).
2. Copy the mod into the game's `mods/` folder:

   ```
   mods/CombineBosslnmod/
   ├── CombineBosslnmod.dll
   ├── CombineBosslnmod.json
   └── CombineBosslnmod.pck
   ```

3. Launch the game and enable the mod (Game Settings → Mods).

The boss can appear in any Act 3 (Glory) boss map node, always accompanied by a Torch Head Amalgam.

## Building from source (for developers)

- **Godot 4.5.1 (.NET / C#)** + **.NET SDK 9**.
- C# sources live in `Scripts/`; Godot assets live in `CombineBosslnmod/` (images, localization, visuals) plus the overlay scenes and shaders under `scenes/` and `shaders/`.
- `Localization/*.json` are embedded into the DLL (RitsuLib I18N); category localization is packed into the PCK under `CombineBosslnmod/localization/{eng,zhs}/`.
- Reference DLLs (`sts2.dll`, `0Harmony.dll`, `STS2-RitsuLib.dll`) are resolved via the `DllDir` property in `CombineBosslnmod.csproj` — adjust these paths to your environment.
- Export the resource pack (`CombineBosslnmod.pck`) from the Godot export preset, then build the DLL. The `Copy Mod` MSBuild target automatically copies the built `dll` + `json` into your mods folder.

## Localization

- English (`eng`) and Simplified Chinese (`zhs`).
- Texts support Godot BBCode and SmartFormat placeholders (e.g. `{Damage:diff()}`, `{Amount:energyIcons()}`).

## Credits

- Author: **loonai**
- Built with [STS2-RitsuLib](https://github.com/BAKAOLC/STS2-RitsuLib) by OLC — the Slay the Spire 2 modding framework used by this project.

---

*Slay the Spire 2 is a game by Mega Crit. This is a fan-made mod, not affiliated with or endorsed by the developers.*
