<div align="center">

# ⚔️ MonsterKnight

**Fast-paced 3D First-Person Online 2-Player Arena Brawler**  
*Clear waves in parallel → Spend Classic Cans at the Safe Shop → Win a Best-of-3 PvP Duel!*

![Unity](https://img.shields.io/badge/Unity-6000.5.2f1-000000?style=for-the-badge&logo=unity&logoColor=white)
![URP](https://img.shields.io/badge/URP-17.5.0-222222?style=for-the-badge&logo=unity&logoColor=44FF1A)
![Multiplayer](https://img.shields.io/badge/NGO_2.13.3-Unity_Relay-00B4FF?style=for-the-badge)
![Platform](https://img.shields.io/badge/Platform-Windows_PC-44FF1A?style=for-the-badge&logo=windows&logoColor=000000)

<!-- Replace with a gameplay GIF or screenshot before publishing on itch.io / GitHub! -->
<img src="Assets/_Project/media/pics/cards/classic%20currency/spr_can_classic.png" alt="MonsterKnight Classic Can" width="110" />
<img src="Assets/_Project/media/pics/cards/attack%20power/spr_card_attack_power.png" alt="Attack Power" width="110" />
<img src="Assets/_Project/media/pics/cards/attack%20speed/spr_card_attack_speed.png" alt="Attack Speed" width="110" />
<img src="Assets/_Project/media/pics/cards/max%20health/spr_card_max_health.png" alt="Max Health" width="110" />
<img src="Assets/_Project/media/pics/cards/movement%20speed/spr_card_move_speed.png" alt="Movement Speed" width="110" />
<img src="Assets/_Project/media/pics/cards/special%20ability/spr_card_special.png" alt="Special Ability" width="110" />

</div>

---

## 🎮 Overview

**MonsterKnight** is a 2-player online **first-person melee game** built in **Unity 6** using **Netcode for GameObjects (NGO)** and **Unity Relay** (6-character Join Code — zero port forwarding or dedicated servers required).

Two knights enter separate arenas (`Arena_A` & `Arena_B`), fight escalating enemy waves (Skeletons, Fireball Wizards, and two-phase Horsemen), collect **Classic Cans** as currency, gather inside a **60-second Safe Shop Hub** with no PvP damage to purchase **1 active sword skill** and up to **3 simultaneous sword enchants**, and duel **1v1 in the center arena** until one knight reaches **2 duel wins (Best-of-3)**.

---

## 🔄 Match Flow (Best-of-3 • Max 9 Waves)

```mermaid
flowchart LR
    M["Main Menu<br/>Host / Join (Relay Code)"] --> L["Lobby Room<br/>2 Players"]
    L --> W["Round Waves (1-3 / 4-6 / 7-9)<br/>Parallel Arenas + 5s Breaks"]
    W --> WAIT["Sync Gate<br/>Wait for Both Players"]
    WAIT --> S["Safe Shop Hub (60s)<br/>Combat Locked • Buy 1 Skill + ≤3 Enchants"]
    S --> C["3-2-1-FIGHT!<br/>Controls Locked"]
    C --> D["1v1 PvP Duel<br/>Center Arena • Live BO3 Scoreboard"]
    D -->|Score &lt; 2| W
    D -->|First to 2 Wins| WIN["Winner Screen<br/>Rematch [R] / Main Menu"]
```

- **Round 1:** Waves `1–3` → Safe Shop → **Duel #1**
- **Round 2:** Waves `4–6` → Safe Shop → **Duel #2** (`2–0` ends match; `1–1` continues)
- **Round 3:** Waves `7–9` → Safe Shop → **Duel #3** (`2–1` ends match; a draw holds Round 3 until someone reaches `2` wins)
- **Persistent Progression:** Purchased skills, enchants, upgrades, and unspent Cans carry across Rounds `1 → 2 → 3` and reset cleanly on **Rematch**.

---

## 🕹️ Controls

| Action | Input |
|---|---|
| Move | `W A S D` or `Arrow Keys` |
| Look | `Mouse` |
| Melee Attack (3-hit combo) | `Left Click` (`LMB`) |
| Block (`-75%` DMG) / Perfect Parry (`0.22s`, `0` DMG) | `Right Click` (`RMB`) |
| Dash | `Left Shift` |
| Equipped Active Skill | `1` |
| Open Merchant Shop (in Safe Hub) | `E` or `Left Click` on Merchant NPC |
| Pause Menu / Close Shop | `Esc` |
| Rematch (on Match Over screen) | `R` or `Enter` |

> **Base Knight Stats:** `150 HP` • `18 DMG` • `1.35 Attacks/s` • 3-hit combo (`1.0×` / `1.0×` / `1.35×`).

---

## ⚔️ Shopkeeper Arsenal (Safe Shop Hub — `60s`)

### Active Skills *(1 equipped at a time on Key `1` — buying another swaps it)*

| Skill | Cost | Effect | Cooldown |
|---|---|---|---|
| **Dash Thrust** | `10 Cans` | Forward lunge strike (`1.45×`, `~26 DMG`) | `5s` |
| **Whirlwind Spin** | `12 Cans` | `0.55s` overhead windup + `2.6s` `360°` spin (`0.45×` / `~8 DMG` per tick) | `11s` |
| **Leap Slam** | `12 Cans` | `+2.2m` jump forward + `3.2m` AoE slam (`2.22×`, `~40 DMG`) | `9s` |

### Sword Enchants *(up to 3 simultaneous, independent cooldowns, `CLEAR ENCHANTS` button)*

| Enchant | Cost | Effect | Cooldown |
|---|---|---|---|
| **Fire** | `10 Cans` | Burn DoT (`2 × 4 = 8 DMG` over `2s`) | `6s` |
| **Slow** | `8 Cans` | `-35%` move speed for `1s` (*Dash remains usable!*) | `5s` |
| **Lightning** | `14 Cans` | Delayed bolt after `2s` (`20 DMG`, blockable) | `10s` |
| **Lifesteal** | `10 Cans` | Heals `20%` of actual unblocked damage dealt | `4s` |
| **Bleed** | `10 Cans` | Bleed DoT (`3 × 3 = 9 DMG` over `3s`) | `7s` |
| **GuardBreaker** | `12 Cans` | Weakens enemy Block (`-75% → -45%`; ignored by Parry) | `8s` |

*All PvP skill hits, enchants, Lifesteal heals, GuardBreaker procs, Parry checks, and cooldowns are server-validated in `NetworkSkillSync` & `NetworkPvPCombat`.*

---

## 🌊 9-Wave Composition & Economy (`102 Cans` Total)

Drop values: **Skeleton (`Basic`) = `1 Can`** • **Wizard (`Ranged`) = `2 Cans`** • **Horseman = `2` (Mount) + `1` (Rider) = `3 Cans`**.

| Round | Wave | Basic | Ranged | Horseman | Wave Cans | Round Total |
|---:|---:|---:|---:|---:|---:|---:|
| 1 | W1 | 5 | 0 | 0 | 5 | |
| 1 | W2 | 4 | 1 | 0 | 6 | |
| 1 | W3 | 3 | 2 | 0 | 7 | **18 Cans** |
| 2 | W4 | 5 | 2 | 0 | 9 | |
| 2 | W5 | 4 | 2 | 1 | 11 | |
| 2 | W6 | 5 | 2 | 1 | 12 | **32 Cans** |
| 3 | W7 | 6 | 3 | 1 | 15 | |
| 3 | W8 | 5 | 3 | 2 | 17 | |
| 3 | W9 | 6 | 4 | 2 | 20 | **52 Cans** |

---

## ✨ Key Features

- **Online 2P via Unity Relay:** Instant Host/Join with 6-character code, server-authoritative `CurrentPhase` state machine, live **BO3 Scoreboard Badge** (`YOU / OPP`, `P1 / P2`, `R1/3–R3/3`), and full Rematch reset.
- **Wave Sync Gate & Arena Isolation:** Host spawns waves in `Arena_A` and Client spawns in `Arena_B` with capsule-cast wall collision (no backing through walls!) and a sync gate waiting for both knights before entering the Safe Shop.
- **Procedural 2-Arm Capsule Knight:** Clean capsule rig with user-positioned KayKit sword & shield, snappy 3-phase anticipation/slash/recovery combo arcs, forward guard pose, and skill poses.
- **Custom Audio & Atmosphere:** Procedural twilight skybox, realistic rain streaks/ripples/mist/ambience loop, **25+ custom synthesized SFX** (soft shield raise vs. metallic block clang, air-cut swings, footsteps, dash whoosh, Second Wind revive), and clean single-track music switching.
- **Defensive Gameplay Polish:** Input buffering, Second Wind revive with pushback in waves, fireball deflection on Perfect Parry, melee block/parry vs. NPCs, zero-overlap bottom cooldown HUD (`1` skill + `3` enchant pills).

---

## 🛠️ Tech Stack & Project Structure

| Layer | Technology |
|---|---|
| Engine | Unity 6 (`6000.5.2f1`) — Universal Render Pipeline (`URP 17.5.0`) |
| Networking | `com.unity.netcode.gameobjects` (`2.13.3`) + `com.unity.services.multiplayer` (`2.2.4` — Relay) |
| Input | Unity Input System (`1.19.0`) |
| UI | uGUI (`com.unity.ugui 2.5.0`, `LegacyRuntime.ttf` for Unity 6 compatibility) |
| Target Platform | PC — Windows Standalone (`.exe`) |

```text
Assets/_Project/
├── Audio/Generated_SFX/      # Custom synthesized combat, footstep & rain loop WAVs
├── Data/
│   ├── Enemies/              # EnemyStats SOs (Basic, Ranged, Horse, Rider)
│   └── Waves/                # Wave_01..09.asset (3 rounds × 3 waves = 102 Cans)
├── Prefabs/
│   ├── Enemies/              # NPC_Basic, NPC_Ranged, NPC_Horseman, NPC_Rider
│   ├── Player/               # Knight_FP (2-arm rig + network + combat components)
│   └── UI/                   # Menus, Lobby, Wave/Duel HUDs, WinnerScreen, MusicManager
├── Scenes/
│   ├── Main_Game.unity       # Primary Build Index 0 scene
│   └── Arena_Combat.unity    # Build Index 1 arena test scene
├── Scripts/
│   ├── Combat/               # Melee, Block/Parry, Sword Skills, Enchants, VFX/SFX
│   ├── Economy/              # CurrencyWallet, LootDropper, Monster can pickups
│   ├── Editor/               # One-click UI/Wave/Skybox setup tools
│   ├── Enemies/              # WaveSpawner, wall-colliding AI, Melee/Ranged/Horseman
│   ├── Environment/          # RealisticRainWeather
│   ├── Match/                # FlowBridge, BO3 Tracker, SafeHub, ShopkeeperNpc, Countdown
│   ├── Network/              # RelayHostJoin, MatchManager, PvPCombat, SkillSync, Rematch
│   ├── Player/               # Motor, Look, Dash, Cursor, RigBuilder, ProceduralAnimator
│   └── UI/                   # Menus, HUDs, SkillCooldownHud, MusicManager, PauseMenu
└── media/pics/cards/         # Monster-inspired card & can icons
docs/                         # GDD, Balance Table, Style Bible, Gantt Plan
CREDITS.md                    # Full third-party asset & license audit
```

---

## 🚀 Getting Started (Run or Build Locally)

1. **Clone the repository:**
   ```bash
   git clone https://github.com/Athena-IO/monsterknight.git
   ```
2. **Open in Unity 6 (`6000.5.2f1`)** via Unity Hub (let packages restore automatically from `Packages/manifest.json`).
3. **Open `Assets/_Project/Scenes/Main_Game.unity`.**
   - *(Optional Editor repair menu)*: `MonsterKnight → UI → AUTO-SETUP Main_Game UI (Build Everything!)`
4. **Play / Test:**
   - **Solo Wave & Shop Test (Editor only):** Enter Play Mode → `Host` → **`START SOLO TEST`** *(Windows builds always enforce 2 players)*.
   - **Online 2-Player Test:** Open two builds (or Editor + Build) → Player 1 clicks `Host` and shares the 6-character Join Code → Player 2 enters the code and clicks `Join` → Host clicks `Start Match`.
5. **Build for Windows:**
   - `File → Build Profiles → Windows` → confirm `Main_Game.unity` is enabled at **Index `0`** → uncheck `Development Build` → `Build` into a folder outside `Assets/` → zip the entire output folder (`.exe` + `*_Data` + `UnityPlayer.dll` + runtime folder).

---

## 👥 Team & Credits

- **Amirmahdi (`Track A`)** — First-person controls, melee combat, block/parry, active skills & enchants, networking (`NGO + Relay`), PvP duel loop, rain/sky atmosphere, and custom SFX synthesis.
- **Kamran (`Track B`)** — Wave system, enemy archetypes & Horseman 2-phase encounter, Monster can economy, UI/HUD prefabs, audio curation, and license audit.

All third-party assets and licenses (KayKit Adventurers, KayKit Skeletons, Modular Arenas by Loafbrr, Kenney Impact/RPG/UI Audio, Hit Impact Effects FREE, ithappy Animals FREE, Music) are tracked in **[`CREDITS.md`](CREDITS.md)**.

---

## 📝 Known Notes & Brand Disclaimer

- **Unused Folder:** `Assets/Photon/Fusion` is a legacy unused asset folder; the live game runs exclusively on **Unity Relay + NGO (`2.13.3`)**.
- **Design Choices in Prototype:** Free post-wave stat draft cards (`DraftPanel`) are bypassed in `Main_Game.unity` in favor of the `60s` Safe Shop Hub after every 3 waves; Block/Parry currently defends `360°`.
- **Brand / IP Notice:** `MonsterKnight` is a **non-commercial Game Jam prototype** inspired by the color-coding of energy drink cans. Branded names/imagery would be replaced with original IP prior to any commercial or wide public release.
