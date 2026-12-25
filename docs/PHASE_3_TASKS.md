# جزئیات میکروتسک‌های فاز ۳ (Alpha) — `MonsterKnight` (`Guide + SoD + DoD + AC`)

این فایل مرجع کامل کارت‌های **فاز ۳ (Alpha — Complete Loop + Live Online 1v1 PvP + Upgraded Combat + Pre-Duel Shop + 3 Enemy Archetypes)** است.
هم‌راستا با [GDD.md](./GDD.md)، [STYLE_BIBLE.md](./STYLE_BIBLE.md)، [TASK_TEMPLATE.md](./TASK_TEMPLATE.md) و جدول گانت در [PLAN_GANTT.md](./PLAN_GANTT.md).

- **امیرمهدی (`Track A`):** **`AM-P3-T01` تا `AM-P3-T20`** *(۲۰ میکروتسک — تماماً بدون معطلی روی کامران قابل اجرا از همین الان!)*
  - بلوک A1 (`T01–T09`): هسته آنلاین دوئل `1v1 PvP`، `MatchPhase`، سینک HP/Stats، آسیب سروری، پایان دوئل و `Rematch`
  - بلوک A2 (`T10–T16`): ارتقای حرفه‌ای مبارزه برای گیم جم (`3-Hit Combo`، `Block/Parry` روی کلیک راست، `Knockback` ایمن، `Micro Camera Shake + Weapon Hitstop`)
  - بلوک A3 (`T17–T20`): هویت بصری `P1/P2`، واکنش حریف روی شبکه، آدمک گرم کردن و تست آنلاین ۲ نفره
- **کامران (`Track B`):** **`KM-P3-T01` تا `KM-P3-T22`** *(۲۲ میکروتسک — دقیقاً بعد از `KM-P2-T14` ادامه می‌یابد!)*
  - بلوک B1 (`T01–T16` — `Must`): منوی اصلی (حذف `NetworkTestUI`)، لابی Join Code، **شاپ قبل دوئل**، صفحه انتظار، منوی Pause + صدا، HUD دوئل، صفحه برنده/Rematch، تست کامل UI
  - بلوک B2 (`T17–T22` — `Should`): **۳ نوع دشمن کامل** (`Melee` + `Ranged Fireball` با قابلیت `Deflect` + `Horseman` دو فازی با پاداش مرگ اسب) + بالانس ویو ۱ تا ۳
- **گیت ادغام فاز ۳:** **`SYNC-P3`** *(اتصال کامل Alpha در `Main_Game.unity` + تست ۲ PC واقعی + نقد `Keep / Fix / Cut`)*

> **قانون اجرا:** همچنان طبق [AGENTS.md](../AGENTS.md)، در زمان اجرا **هر بار فقط یک میکروتسک** باز می‌شود (`Pre-Gate` → پیاده‌سازی و توضیح → `Post-Gate / DoD`).

---

## بخش اول (Track A — امیرمهدی): کارت‌های `AM-P3-T01` تا `AM-P3-T20`

### بلوک A1: هسته آنلاین `1v1 PvP`، وضعیت مچ و `Rematch`

### [AM-P3-T01] ساخت `MatchPhase.cs` (Enum صریح مراحل مچ)
- **فایل:** `Assets/_Project/Scripts/Match/MatchPhase.cs`
- **Prev:** `AM-P2-T14` (`✅ Done`) | **Depends On:** `AM-P1-T02` (`✅ Done`) | **Unlocks:** `AM-P3-T02`
- **تخمین:** `3 min` | **اولویت:** `Must` | **اسکیل:** `game-architecture-coding`
- **SoD:**
  - *داخل دامنه:* تعریف فقط `public enum MatchPhase` شامل: `Lobby`, `Waves`, `Shop`, `WaitingForOpponent`, `DuelCountdown`, `PvP`, `MatchOver`.
  - *خارج از دامنه:* هرگونه منطق شبکه یا انتقال صحنه.
- **راهنما (Guide):**
  1. `MatchPhase.cs` را در `Assets/_Project/Scripts/Match/` با `namespace MonsterKnight.Match` بساز.
- **DoD:**
  - [ ] فایل بدون Error در Unity 6 کامپایل می‌شود.
- **Acceptance Criteria (AC):**
  - **Given** هر اسکریپت `Match`/`Network`/`UI` مقدار `MonsterKnight.Match.MatchPhase` را می‌خواند → **Then** بدون وابستگی دایره‌ای تمام ۷ فاز مچ در دسترس هستند.

---

### [AM-P3-T02] ساخت `NetworkMatchManager.cs` (مدیریت سروری مراحل مچ و `Ready`)
- **فایل:** `Assets/_Project/Scripts/Network/NetworkMatchManager.cs`
- **Prev:** `AM-P3-T01` | **Depends On:** `AM-P3-T01`, `AM-P2-T12` (`✅ Done`) | **Unlocks:** `AM-P3-T03`
- **تخمین:** `10 min` | **اولویت:** `Must` | **اسکیل:** `game-architecture-coding`, `using-unity` (`build-multiplayer-game`)
- **SoD:**
  - *داخل دامنه:* یک `NetworkBehaviour` مرکزی (سرور-محور) با:
    - `NetworkVariable<MatchPhase> CurrentPhase` (`Write: Server`, `Read: Everyone`)
    - `NetworkVariable<ulong> WinnerClientId` و `NetworkVariable<bool> IsDraw`
    - متد `StartWavesPhase()` (فقط سرور — وقتی میزبان بازی را شروع می‌کند)
    - متد `NotifyReadyStateChanged()` (چک می‌کند هر ۲ بازیکن متصل `PlayerMatchProgress.IsReadyForPvP.Value == true` هستند؛ به محض آماده شدن هر دو، فاز را به `DuelCountdown` می‌برد!)
    - رویدادهای `OnPhaseChanged(MatchPhase)` و `OnMatchResultChanged(ulong winnerId, bool isDraw)`
  - *خارج از دامنه:* تلپورت فیزیکی (`T03`)، تایمر شمارش معکوس (`T04`) یا UI (`KM-P3`).
- **راهنما (Guide):**
  1. `NetworkMatchManager.cs` را در `Scripts/Network/` بساز و در `Arena_Combat` یک آبجکت `MatchManager` با `NetworkObject` و `NetworkMatchManager` بگذار.
- **DoD:**
  - [ ] بدون خطای کامپایل با `NGO 2.13.3` و `NetworkObject` در صحنه ذخیره شده است.
  - [ ] فقط سرور (`IsServer`) اجازه نوشتن `CurrentPhase` دارد.
- **Acceptance Criteria (AC):**
  - **Given** ۲ بازیکن متصل هستند → **When** فقط بازیکن ۱ `IsReadyForPvP = true` می‌کند → **Then** فاز همچنان تغییر نمی‌کند.
  - **Given** بازیکن ۲ هم `IsReadyForPvP = true` می‌کند → **Then** سرور `CurrentPhase` را دقیقاً یک‌بار روی `DuelCountdown` می‌گذارد و هر دو کلاینت رویداد `OnPhaseChanged(DuelCountdown)` را می‌گیرند.

---

### [AM-P3-T03] ساخت `PvPTeleportController.cs` (تلپورت ۲ شوالیه به `Center_PvP_Arena`)
- **فایل:** `Assets/_Project/Scripts/Network/PvPTeleportController.cs`
- **Prev:** `AM-P3-T02` | **Depends On:** `AM-P2-T11` (`✅ Done`), `AM-P3-T02` | **Unlocks:** `AM-P3-T04`
- **تخمین:** `8 min` | **اولویت:** `Must` | **اسکیل:** `game-architecture-coding`
- **SoD:**
  - *داخل دامنه:* هنگام ورود `NetworkMatchManager` به فاز `DuelCountdown`:
    - ارسال `TeleportToPvPClientRpc` به هر بازیکن:
      - Host (`ServerClientId`) → `Center_PvP_Arena/PvP_Spawn_P1` (`0, 1, -8` رو به `+Z`)
      - Client → `Center_PvP_Arena/PvP_Spawn_P2` (`0, 1, 8` رو به `-Z`)
    - استفاده از `FirstPersonMotor.Teleport(...)` + `FirstPersonLook.ResetPitch()` + `HealthComponent.ResetHealth()` (**`100% MaxHp`** طبق `GDD 3.E`!) + `SecondWindRespawn.SetWavePhaseActive(false)`.
    - همچنین متد `TeleportBackToWaveArenas()` آماده برای `Rematch` (`T09`).
  - *خارج از دامنه:* تایمر `3-2-1` (`T04`).
- **راهنما (Guide):**
  1. `PvPTeleportController.cs` را بساز و روی همان `MatchManager` (دارای `NetworkObject`) اضافه کن.
- **DoD:**
  - [ ] از نام‌های تمیزشده در `AM-P2-T11` (`PvP_Spawn_P1` و `PvP_Spawn_P2`) استفاده می‌کند.
  - [ ] بدون `NullRef` و خطای کنسول کامپایل می‌شود.
- **Acceptance Criteria (AC):**
  - **Given** فاز به `DuelCountdown` می‌رود → **Then** هر دو شوالیه هم‌زمان روبه‌روی هم با فاصله `16m`، `CurrentHp == MaxHp` و `SecondWindRespawn.IsWavePhaseActive == false` ظاهر می‌شوند.

---

### [AM-P3-T04] ساخت `PvPDuelCountdown.cs` (فریز و شمارش معکوس `3 - 2 - 1 - FIGHT!`)
- **فایل:** `Assets/_Project/Scripts/Match/PvPDuelCountdown.cs`
- **Prev:** `AM-P3-T03` | **Depends On:** `AM-P3-T02`, `AM-P3-T03` | **Unlocks:** `AM-P3-T05`
- **تخمین:** `7 min` | **اولویت:** `Must` | **اسکیل:** `game-level-ui-design`, `game-feel-juice`
- **SoD:**
  - *داخل دامنه:* پس از تلپورت به آرنای مرکزی:
    - به مدت **`3` ثانیه** حرکت/دش/حمله را فریز نگه می‌دارد (اما اجازه `Mouse Look` را می‌دهد تا حریف را ببینی!).
    - انتشار رویداد `OnCountdownTick(int secondsRemaining)` (`3 → 2 → 1 → 0`) و `OnDuelStarted()` برای `DuelHudUI` کامران.
    - در `0`، سرور فاز را به **`MatchPhase.PvP`** تغییر می‌دهد و کنترل‌ها آزاد می‌شوند.
  - *خارج از دامنه:* ساخت گرافیک متن شمارش (`KM-P3-T10`).
- **راهنما (Guide):**
  1. `PvPDuelCountdown.cs` را روی `MatchManager` اضافه کن.
- **DoD:**
  - [ ] اعداد زمان قابل تغییر در Inspector (`countdownSeconds = 3f`).
  - [ ] در زمان `Rematch` تایمر تمیز ریست می‌شود.
- **Acceptance Criteria (AC):**
  - **Given** فاز `DuelCountdown` شروع می‌شود → **When** در طول `3s` بازیکن `W` یا کلیک چپ می‌زند → **Then** حرکت و ضربه قفل است؛ و پس از `3s` دقیقاً با `OnDuelStarted()` هر دو بازیکن هم‌زمان اجازه مبارزه می‌گیرند.

---

### [AM-P3-T05] ساخت `NetworkPlayerHealth.cs` (سینک زنده `HP` بین Host و Client)
- **فایل:** `Assets/_Project/Scripts/Network/NetworkPlayerHealth.cs`
- **Prev:** `AM-P3-T04` | **Depends On:** `AM-P1-T18` (`✅ Done`), `AM-P1-T22a` (`✅ Done`) | **Unlocks:** `AM-P3-T06`
- **تخمین:** `8 min` | **اولویت:** `Must` | **اسکیل:** `game-architecture-coding`, `using-unity` (`build-multiplayer-game`)
- **SoD:**
  - *داخل دامنه:* یک `NetworkBehaviour` روی `Knight_FP.prefab` با:
    - `NetworkVariable<float> SyncedCurrentHp` و `NetworkVariable<float> SyncedMaxHp` (`Write: Server`, `Read: Everyone`)
    - روی سرور: گوش دادن به `HealthComponent.OnHealthChanged` و آپدیت متغیرهای شبکه.
    - روی کلاینت‌ها: انتشار رویداد `OnSyncedHealthChanged(float cur, float max)` تا **`DuelHudUI`** بتواند نوار جان **خودت** و **حریف** را دقیق و زنده نشان دهد!
  - *خارج از دامنه:* منطق اعتبارسنجی برخورد شمشیر (`T07`).
- **راهنما (Guide):**
  1. `NetworkPlayerHealth.cs` را بساز و روی `Knight_FP.prefab` اضافه و `Save` کن.
- **DoD:**
  - [ ] در `OnNetworkSpawn`/`OnNetworkDespawn` تمیز Subscribe/Unsubscribe می‌شود.
  - [ ] روی `Knight_FP.prefab` ذخیره شده است.
- **Acceptance Criteria (AC):**
  - **Given** سرور HP بازیکن ۱ را از `100` به `80` کم می‌کند → **Then** در سمت کلاینت ۲، `SyncedCurrentHp` بازیکن ۱ برابر **`80`** دریافت می‌شود.

---

### [AM-P3-T06] ساخت `NetworkPlayerStatsSync.cs` (سینک استت‌های آپگریدشده قبل از PvP)
- **فایل:** `Assets/_Project/Scripts/Network/NetworkPlayerStatsSync.cs`
- **Prev:** `AM-P3-T05` | **Depends On:** `AM-P2-T01` (`✅ Done`), `AM-P3-T05` | **Unlocks:** `AM-P3-T07`
- **تخمین:** `8 min` | **اولویت:** `Must` | **اسکیل:** `game-architecture-coding`, `using-unity` (`build-multiplayer-game`)
- **SoD:**
  - *داخل دامنه:* قبل از شروع دوئل (یا هنگام تغییر `RuntimePlayerStats`)، مالک استت‌های نهایی خود را با `SubmitStatsServerRpc(maxHp, damage, attackSpeed, moveSpeed)` ارسال می‌کند؛ سرور محدوده‌های معقول را بررسی (`Clamp`) و در `NetworkVariable`های سروری ذخیره می‌کند تا دمیج PvP در `T07` فقط از آمار معتبر سرور خوانده شود!
  - *خارج از دامنه:* ضدتقلب پیچیده (فقط `Clamp` پایه معقول برای گیم جم).
- **راهنما (Guide):**
  1. `NetworkPlayerStatsSync.cs` را بساز و روی `Knight_FP.prefab` اضافه و `Save` کن.
- **DoD:**
  - [ ] روی `Knight_FP.prefab` ذخیره شده و متد `PushLocalStatsToServer()` دارد.
- **Acceptance Criteria (AC):**
  - **Given** کلاینت از کارت Draft و شاپ `MaxHp = 155` و `AttackDamage = 31` گرفته → **When** وارد `DuelCountdown` می‌شود → **Then** سمت سرور `AuthoritativeDamage == 31` و `SyncedMaxHp == 155` ثبت می‌شود.

---

### [AM-P3-T07] ساخت `NetworkPvPCombat.cs` (ثبت ضربه سروری در `1v1 PvP`)
- **فایل:** `Assets/_Project/Scripts/Network/NetworkPvPCombat.cs`
- **Prev:** `AM-P3-T06` | **Depends On:** `AM-P1-T19`, `AM-P3-T02`, `AM-P3-T05`, `AM-P3-T06` | **Unlocks:** `AM-P3-T08`
- **تخمین:** `10 min` | **اولویت:** `Must` | **اسکیل:** `game-architecture-coding`, `using-unity` (`build-multiplayer-game`)
- **SoD:**
  - *داخل دامنه:* گوش دادن به `MeleeAttack.OnHitTarget` وقتی `CurrentPhase == MatchPhase.PvP` و هدف یک **`NetworkKnightOwner`** دیگر است:
    - ارسال `ReportPvPHitServerRpc(ulong targetNetworkObjectId, Vector3 hitPoint)` به سرور.
    - سرور بررسی می‌کند: ۱) فاز واقعاً `PvP` است، ۲) مهاجم و هدف هر دو زنده‌اند، ۳) فاصله از `attackRange + 1.5m` (بافر لگ!) بیشتر نیست، ۴) هدف در `I-Frames` نیست → سپس دمیج را از `NetworkPlayerStatsSync.AuthoritativeDamage` مهاجم روی `HealthComponent` هدف اعمال می‌کند!
    - انتشار رویداد `OnPvPHitConfirmed(ulong attackerId, ulong victimId, float damage, Vector3 hitPoint)` (برای `Block/Parry` در `T14`, `Knockback` در `T15`, `Flash/Juice` در `T16–T17`).
  - *خارج از دامنه:* منطق `Block/Parry` (`T13–T14`) — فعلاً یک هوک تمیز `DamageModifier` باز می‌گذارد!
- **راهنما (Guide):**
  1. `NetworkPvPCombat.cs` را روی `Knight_FP.prefab` اضافه و Save کن.
  2. در `MeleeAttack.cs` یک فلگ/فیلتر کوچک بگذار که در حالت `PvP` روی هدف شبکه‌ای مستقیم دمیج محلی نزند و اجازه دهد `NetworkPvPCombat` روی سرور اعمالش کند!
- **DoD:**
  - [ ] هیچ دمیج PvP دو بار اعمال نمی‌شود (نه روی کلاینت و نه روی سرور).
  - [ ] بدون خطای کامپایل روی `Knight_FP.prefab` ذخیره شده است.
- **Acceptance Criteria (AC):**
  - **Given** دو بازیکن در `Center_PvP_Arena` و فاز `PvP` هستند → **When** Client به Host شمشیر می‌زند → **Then** سرور دقیقاً `AuthoritativeDamage` کلاینت را از جان Host کم می‌کند و هر دو صفحه مقدار یکسان می‌بینند.

---

### [AM-P3-T08] ساخت `NetworkDuelEndHandler.cs` (تشخیص برنده / مساوی و پایان مچ)
- **فایل:** `Assets/_Project/Scripts/Network/NetworkDuelEndHandler.cs`
- **Prev:** `AM-P3-T07` | **Depends On:** `AM-P3-T02`, `AM-P3-T05`, `AM-P2-T14` (`✅ Done`) | **Unlocks:** `AM-P3-T09`
- **تخمین:** `7 min` | **اولویت:** `Must` | **اسکیل:** `game-architecture-coding`
- **SoD:**
  - *داخل دامنه:* فقط روی سرور هنگام `MatchPhase.PvP`:
    - بررسی `OnDied` هر دو بازیکن.
    - اگر یک نفر مرد → آن یکی برنده (`WinnerClientId`) و `IsDraw = false`.
    - اگر هر دو هم‌زمان مردند (Edge Case!) → `IsDraw = true`.
    - انتقال به `MatchPhase.MatchOver` → ارسال `OnDuelEndedClientRpc` → باز کردن موس با `PlayerUiFocusBridge.EnterUiMode(true)`.
  - *خارج از دامنه:* ظاهر UI برنده (`KM-P3-T11`).
- **راهنما (Guide):**
  1. `NetworkDuelEndHandler.cs` را روی `MatchManager` اضافه کن.
- **DoD:**
  - [ ] حالت مرگ هم‌زمان (`Draw`) هندل شده و هیچ Soft-Lock ندارد.
  - [ ] پس از پایان دوئل موس هر دو بازیکن خودکار آزاد می‌شود.
- **Acceptance Criteria (AC):**
  - **Given** جان بازیکن ۲ در فاز `PvP` به `0` می‌رسد → **Then** `CurrentPhase == MatchOver`، `WinnerClientId == player1.OwnerClientId` و موس هر دو بازیکن آزاد است.

---

### [AM-P3-T09] ساخت `NetworkRematchController.cs` (ریست ۱۰۰٪ تمیز و `Rematch` آنلاین)
- **فایل:** `Assets/_Project/Scripts/Network/NetworkRematchController.cs`
- **Prev:** `AM-P3-T08` | **Depends On:** `AM-P2-T01`, `AM-P2-T04`, `AM-P2-T12`, `AM-P3-T03`, `AM-P3-T08` | **Unlocks:** `AM-P3-T10`
- **تخمین:** `8 min` | **اولویت:** `Must` | **اسکیل:** `game-architecture-coding`, `game-qa-playtest`
- **SoD:**
  - *داخل دامنه:* متد `RequestRematchServerRpc()` (وقتی هر دو بازیکن `Rematch` را زدند، یا با دکمه Host):
    - ریست کامل `RuntimePlayerStats.ResetToBase()`، `PlayerUpgradeReceiver.ClearAppliedCards()`، `HealthComponent.ResetHealth()`، `PlayerMatchProgress.ResetForRematch()`، و بازگشت به `Arena_A`/`Arena_B` با `SecondWindRespawn.SetWavePhaseActive(true)`.
    - انتشار رویداد `OnMatchReset()` برای ریست کردن `WaveSpawner`/`CurrencyWallet`/`DraftFlow` کامران در `SYNC-P3`.
    - تغییر فاز به `MatchPhase.Waves`.
  - *خارج از دامنه:* UI دکمه Rematch (`KM-P3-T11`).
- **راهنما (Guide):**
  1. `NetworkRematchController.cs` را روی `MatchManager` اضافه کن.
- **DoD:**
  - [ ] هیچ استت، کارت، تایمر یا `IsReadyForPvP` قدیمی بعد از Rematch باقی نمی‌ماند.
- **Acceptance Criteria (AC):**
  - **Given** مچ اول تمام شده و دو بازیکن `Rematch` می‌زنند → **Then** هر دو در `Arena_A`/`Arena_B` با `100/100 HP`، `DMG=20`، `Wave=1`، `Cans=0` و `IsReadyForPvP=false` شروع می‌کنند (تست ۳ بار پشت‌سرهم بدون باگ!).

---

### بلوک A2: ارتقای حرفه‌ای مبارزه برای نمره بالای گیم جم (`Combo + Block/Parry + Knockback + Juice`)

### [AM-P3-T10] افزودن اکشن `Block` (`Right Click`) به `PlayerInputActions.inputactions`
- **فایل:** `Assets/_Project/PlayerInputActions.inputactions`
- **Prev:** `AM-P3-T09` | **Depends On:** `AM-P1-T07` (`✅ Done`) | **Unlocks:** `AM-P3-T11`
- **تخمین:** `3 min` | **اولویت:** `Must` | **اسکیل:** `game-architecture-coding`
- **SoD:**
  - *داخل دامنه:* اضافه کردن فقط ۱ اکشن **`Block`** (`Button` → `<Mouse>/rightButton`, کنترل‌اسکیم `Keyboard&Mouse`) به `Player` Map در فایل موجود [PlayerInputActions.inputactions](file:///d:/gamejam/monsterknight/Assets/_Project/PlayerInputActions.inputactions).
  - *خارج از دامنه:* تغییر ۵ اکشن قبلی.
- **راهنما (Guide):**
  1. فایل را به‌روز کن و داخل Unity 6 چک کن `Player/Block` دیده می‌شود.
- **DoD:**
  - [ ] ۶ اکشن سالم در `Player` Map وجود دارد (`Move`, `Look`, `Attack`, `Dash`, `Pause`, `Block`) و هیچ تداخلی ندارد.
- **Acceptance Criteria (AC):**
  - **Given** `PlayerInputActions` در Input Actions Editor باز می‌شود → **Then** `Block` روی `<Mouse>/rightButton` با `GUID` یکتا ذخیره شده است.

---

### [AM-P3-T11] ساخت `MeleeComboState.cs` (**کامبوی ۳ ضربه‌ای**: چپ ← راست ← ضربه سنگین!)
- **فایل:** `Assets/_Project/Scripts/Combat/MeleeComboState.cs` + اتصال سبک در [MeleeAttack.cs](file:///d:/gamejam/monsterknight/Assets/_Project/Scripts/Combat/MeleeAttack.cs)
- **Prev:** `AM-P3-T10` | **Depends On:** `AM-P1-T19` (`✅ Done`) | **Unlocks:** `AM-P3-T12`
- **تخمین:** `8 min` | **اولویت:** `Must` | **اسکیل:** `game-feel-juice`, `game-stats-balance`
- **SoD:**
  - *داخل دامنه:*
    - چرخه ۳ مرحله‌ای: `Step 0 (Slash 1 — 1.0x)` → `Step 1 (Slash 2 — 1.0x)` → `Step 2 (Heavy Finisher — 1.4x DMG!)`
    - پنجره ادامه کامبو (`comboResetTime = 0.9s` از آخرین ضربه)؛ اگر دیرتر بزنی دوباره از `Step 0` شروع می‌شود.
    - انتشار `OnComboSwing(int stepIndex, bool isHeavy)` تا `SwordSwingFeedback` انیمیشن متفاوت پخش کند و `ImpactCameraJuice` فقط روی ضربه سوم/سنگین ضربه محکم بزند!
  - *خارج از دامنه:* تغییر انیمیشن شمشیر (`AM-P3-T12`).
- **راهنما (Guide):**
  1. `MeleeComboState.cs` را بساز و به `Knight_FP.prefab` اضافه و به `MeleeAttack` وصل کن.
- **DoD:**
  - [ ] ضریب دمیج هر ضربه از Inspector قابل تنظیم است (بدون هاردکد).
- **Acceptance Criteria (AC):**
  - **Given** بازیکن ۳ بار پشت‌سرهم (زیر `0.9s`) کلیک چپ می‌زند → **Then** دمیج پایه به ترتیب **`20 → 20 → 28`** اعمال می‌شود و روی ضربه چهارم دوباره به `Step 0` برمی‌گردد.
  - **Given** بازیکن پس از ضربه اول `1.5s` صبر می‌کند → **Then** ضربه بعدی دوباره `Step 0` (`20`) است.

---

### [AM-P3-T12] ارتقای `SwordSwingFeedback.cs` به **۳ حرکت متمایز کامبو**
- **فایل:** [SwordSwingFeedback.cs](file:///d:/gamejam/monsterknight/Assets/_Project/Scripts/Combat/SwordSwingFeedback.cs)
- **Prev:** `AM-P3-T11` | **Depends On:** `AM-P1-T20a` (`✅ Done`), `AM-P3-T11` | **Unlocks:** `AM-P3-T13`
- **تخمین:** `7 min` | **اولویت:** `Must` | **اسکیل:** `game-feel-juice`
- **SoD:**
  - *داخل دامنه:* خواندن `stepIndex` از `MeleeComboState` و پخش ۳ قوس ضربه متفاوت و جذاب:
    - ضربه ۱: مورب **راست به چپ**
    - ضربه ۲: مورب **چپ به راست** (بک‌اسلش!)
    - ضربه ۳ (`Heavy`): کوبش قدرتمند **از بالا به پایین** (با کمی Anticipation بلندتر و Slash سریع‌تر!).
  - *خارج از دامنه:* افکت‌های ذرات/صدا (فاز ۴).
- **راهنما (Guide):**
  1. فایل را آپدیت کن و روی `Knight_FP.prefab` فیلد `Combo State` را وصل کن و Save بزن.
- **DoD:**
  - [ ] هر ۳ حرکت روان و خوانا هستند و شمشیر پس از اتمام دقیقاً به حالت استراحت برمی‌گردد.
- **Acceptance Criteria (AC):**
  - **Given** بازیکن ۳ بار سریع کلیک چپ می‌زند → **Then** ۳ قوس کاملاً متمایز (`راست→چپ`، `چپ→راست`، `بالا→پایین`) دیده می‌شوند.

---

### [AM-P3-T13] ساخت `PlayerBlockParry.cs` (**دفاع و پری `Right Click`** — قلب مهارت PvP!)
- **فایل:** `Assets/_Project/Scripts/Combat/PlayerBlockParry.cs`
- **Prev:** `AM-P3-T12` | **Depends On:** `AM-P3-T10`, `AM-P2-T08` (`✅ Done`) | **Unlocks:** `AM-P3-T14`
- **تخمین:** `10 min` | **اولویت:** `Must` | **اسکیل:** `game-feel-juice`, `game-architecture-coding`
- **SoD:**
  - *داخل دامنه:*
    - نگه داشتن **`Right Click`**: `IsBlocking = true` → کاهش **`75%`** دمیج ورودی (`blockDamageMultiplier = 0.25f`).
    - فشردن **`Right Click`** درست لحظه برخورد (پنجره **`0.22s`** اول!): **`Perfect Parry`** → **`0%` دمیج** + انتشار رویداد **`OnParrySucceeded()`** (برای فلش طلایی/صدای شمشیر و Stagger `0.6s` روی مهاجم!) + کاهش جزئی حرکت هنگام گارد گرفتن (`60%` سرعت) تا حس استراتژیک بدهد!
    - متد `EvaluateIncomingDamage(float rawDamage, out bool wasParried, out bool wasBlocked)` — هم برای PvP و هم برای NPCها کار می‌کند!
    - **هوک آماده `Deflect`:** رویداد `OnParryActiveChanged(bool)` تا روی `FireballProjectile` کامران در `KM-P3-T18` هم بشود فایربال را برگرداند!
  - *خارج از دامنه:* اتصال به شبکه (`AM-P3-T14`).
- **راهنما (Guide):**
  1. `PlayerBlockParry.cs` را بساز و فیلد `Block Action` را به `Player/Block` وصل کن.
- **DoD:**
  - [ ] اعداد `blockDamageMultiplier`، `parryWindow` (`0.22s`) و `staggerDuration` (`0.6s`) همگی `SerializeField` هستند.
- **Acceptance Criteria (AC):**
  - **Given** بازیکن `Right Click` را از `1s` قبل نگه داشته و `20` دمیج می‌خورد → **Then** فقط **`5`** دمیج می‌گیرد (`wasBlocked = true`).
  - **Given** بازیکن `0.15s` قبل از ضربه `Right Click` می‌زند → **Then** **`0`** دمیج می‌گیرد (`wasParried = true`) و `OnParrySucceeded` شلیک می‌شود.

---

### [AM-P3-T14] اتصال `PlayerBlockParry` به `NetworkPvPCombat`, `SwordPivot` و `NetworkKnightOwner`
- **فایل:** [NetworkPvPCombat.cs](file:///d:/gamejam/monsterknight/Assets/_Project/Scripts/Network/NetworkPvPCombat.cs) • [SwordSwingFeedback.cs](file:///d:/gamejam/monsterknight/Assets/_Project/Scripts/Combat/SwordSwingFeedback.cs) • [NetworkKnightOwner.cs](file:///d:/gamejam/monsterknight/Assets/_Project/Scripts/Network/NetworkKnightOwner.cs)
- **Prev:** `AM-P3-T13` | **Depends On:** `AM-P3-T07`, `AM-P3-T13` | **Unlocks:** `AM-P3-T15`
- **تخمین:** `8 min` | **اولویت:** `Must` | **اسکیل:** `game-architecture-coding`, `game-feel-juice`
- **SoD:**
  - *داخل دامنه:*
    1. سینک `NetworkVariable<bool> IsBlocking` و زمان شروع گارد روی سرور تا **`NetworkPvPCombat`** دفاع و **Parry** را عادلانه سمت سرور تشخیص دهد (و روی Parry موفق، مهاجم برای `0.6s` `Staggered` شود!).
    2. هنگام نگه داشتن `Right Click`، `SwordPivot` به ژست گارد افقی جلوی صورت می‌رود.
    3. در `NetworkKnightOwner` فقط بازیکن مالک ورودی `PlayerBlockParry` را می‌خواند.
- **DoD:**
  - [ ] گارد گرفتن در `Play` واضح دیده می‌شود و هنگام `Block` نمی‌توان هم‌زمان شمشیر زد.
  - [ ] Parry موفق روی دو بازیکن آنلاین ثبت می‌شود.
- **Acceptance Criteria (AC):**
  - **Given** P1 درست هنگام ضربه P2 کلید راست‌کلیک می‌زند → **Then** P1 دمیج `0` می‌گیرد و P2 به مدت `0.6s` نمی‌تواند ضربه بعدی را بزند.

---

### [AM-P3-T15] ساخت `MeleeKnockback.cs` (پس زدن ایمن و سنگین هنگام برخورد)
- **فایل:** `Assets/_Project/Scripts/Combat/MeleeKnockback.cs`
- **Prev:** `AM-P3-T14` | **Depends On:** `AM-P1-T19`, `AM-P3-T11` | **Unlocks:** `AM-P3-T16`
- **تخمین:** `6 min` | **اولویت:** `Must` | **اسکیل:** `game-feel-juice`
- **SoD:**
  - *داخل دامنه:* پس زدن کنترل‌شده هدف در جهت ضربه روی صفحه `XZ` (ضربه عادی `~0.9m`، ضربه سنگین سوم کامبو `~1.8m`!) با `CharacterController.Move` یا چک دیوار `Raycast` تا هیچ هدف/بازیکنی از دیوار آرنا بیرون نیفتد!
  - *خارج از دامنه:* ذرات/لرزش دوربین (`AM-P3-T16`).
- **راهنما (Guide):**
  1. `MeleeKnockback.cs` را بساز و به `Knight_FP.prefab` اضافه و به `MeleeAttack`/`NetworkPvPCombat` وصل کن.
- **DoD:**
  - [ ] مقدار Knockback عادی و Heavy در Inspector قابل تنظیم است.
  - [ ] هدف نزدیک دیوار از آرنا بیرون پرت نمی‌شود.
- **Acceptance Criteria (AC):**
  - **Given** بازیکن ضربه سوم کامبو (Heavy) را به حریف/NPC می‌زند → **Then** هدف تقریباً **`2x`** ضربه عادی به عقب پس زده می‌شود و پشت دیوار نمی‌رود.

---

### [AM-P3-T16] ساخت `ImpactCameraJuice.cs` (لرزش میکرو دوربین + `Weapon Hitstop` محلی)
- **فایل:** `Assets/_Project/Scripts/Combat/ImpactCameraJuice.cs`
- **Prev:** `AM-P3-T15` | **Depends On:** `AM-P3-T11`, `AM-P3-T13` | **Unlocks:** `AM-P3-T17`
- **تخمین:** `7 min` | **اولویت:** `Must` | **اسکیل:** `game-feel-juice`
- **SoD:**
  - *داخل دامنه:*
    - **لرزش میکرو دوربین (`Micro Screen Shake`)** متناسب با شدت رویداد (`قانون اعتدال` از `game-feel-juice`): ضربه عادی (کم)، ضربه سوم Heavy (متوسط)، ضربه خوردن (تیز و کوتاه)، `Perfect Parry` (قوی و کوتاه) — با کلید خاموش/کاهش (`shakeEnabled`).
    - **`Weapon Hitstop` محلی (`35ms`):** **مهم!** در بازی آنلاین هرگز از `Time.timeScale = 0` استفاده **نمی‌کنیم** (چون شبکه و تایمر حریف را خراب می‌کند!) — فقط حرکت شمشیر/مکث انیمیشن محلی را `35ms` متوقف می‌کنیم!
  - *خارج از دامنه:* تغییر در `FirstPersonLook` یا صدا (فاز ۴).
- **راهنما (Guide):**
  1. `ImpactCameraJuice.cs` را بساز و روی `Knight_FP.prefab` اضافه و به `PlayerCamera` (یا Offset فرزندش) وصل کن.
- **DoD:**
  - [ ] **هیچ استفاده‌ای از `Time.timeScale = 0` در کد نیست!**
  - [ ] لرزش دوربین سریع میرا می‌شود و باعث سرگیجه/خراب شدن نشانه‌گیری نمی‌شود.
- **Acceptance Criteria (AC):**
  - **Given** بازیکن ضربه سوم کامبو یا `Parry` موفق می‌زند → **Then** دوربین یک لرزش کوتاه واضح می‌زند، شمشیر لحظه‌ای مکث حسی (`35ms`) دارد و بازی آنلاین کاملاً بدون لگ ادامه می‌یابد.

---

### بلوک A3: خوانایی حریف، گرم‌کردن انتظار و تست نهایی آنلاین فاز ۳

### [AM-P3-T17] ساخت `NetworkRemoteVisualSync.cs` (فلش آسیب / گارد / Parry روی بدنه حریف)
- **فایل:** `Assets/_Project/Scripts/Network/NetworkRemoteVisualSync.cs`
- **Prev:** `AM-P3-T16` | **Depends On:** `AM-P1-T20b`, `AM-P3-T07`, `AM-P3-T14` | **Unlocks:** `AM-P3-T18`
- **تخمین:** `6 min` | **اولویت:** `Must` | **اسکیل:** `game-feel-juice`, `game-level-ui-design`
- **SoD:**
  - *داخل دامنه:* ارسال `ClientRpc` سبک برای نشان دادن بازخورد لحظه‌ای روی `BodyVisual` حریف:
    - ضربه خوردن ← فلش قرمز (`HitFlashFeedback`)
    - گارد گرفتن (`IsBlocking`) ← تغییر ملایم رنگ/رنگ آبی-نقره‌ای حریف یا تگ وضعیت
    - `Perfect Parry` ← فلش طلایی روشن (`#FFB800`) تا مهاجم فوراً بفهمد پری شده!
  - *خارج از دامنه:* انیمیشن اسکلتی دست (فاز ۴).
- **DoD:**
  - [ ] در شبکه فقط `ClientRpc` کوتاه ارسال می‌شود (بدون Bandwidth اضافه در هر فریم).
- **Acceptance Criteria (AC):**
  - **Given** P1 ضربه P2 را `Parry` می‌کند → **Then** روی صفحه P2 بدنه P1 یک لحظه طلایی فلش می‌زند و واضحاً نشان می‌دهد ضربه‌اش پری شده است.

---

### [AM-P3-T18] ساخت `PlayerColorIdentity.cs` (تمایز رنگ `P1` سبز نئون و `P2` آبی الکتریک)
- **فایل:** `Assets/_Project/Scripts/Player/PlayerColorIdentity.cs`
- **Prev:** `AM-P3-T17` | **Depends On:** `KM-P1-T05` (`✅ Done`), `AM-P1-T22a` (`✅ Done`) | **Unlocks:** `AM-P3-T19`
- **تخمین:** `4 min` | **اولویت:** `Must` | **اسکیل:** `game-level-ui-design`, `game-assets-pipeline`
- **SoD:**
  - *داخل دامنه:* رنگ‌آمیزی خودکار `BodyVisual` و تیغه/تریم شمشیر بازیکن بر اساس `OwnerClientId` مطابق [STYLE_BIBLE.md](./STYLE_BIBLE.md):
    - **P1 (Host):** سبز نئون **`#44FF1A`** (`Mat_Can_Classic`)
    - **P2 (Client):** آبی الکتریک **`#00B4FF`** (`Mat_Can_Blue`)
  - *خارج از دامنه:* مدل‌های سه‌بعدی نهایی شوالیه (فاز ۴).
- **DoD:**
  - [ ] رنگ‌ها مستقیم از متریال‌های آماده `Assets/_Project/Materials/` کامران خوانده می‌شوند.
- **Acceptance Criteria (AC):**
  - **Given** دو بازیکن وارد `Center_PvP_Arena` می‌شوند → **Then** هر بازیکن بلافاصله حریف را با رنگ متمایز (سبز vs آبی) تشخیص می‌دهد.

---

### [AM-P3-T19] ساخت `WaitingRoomDummy.cs` (آدمک گرم کردن در زمان انتظار قبل PvP)
- **فایل:** `Assets/_Project/Scripts/Match/WaitingRoomDummy.cs`
- **Prev:** `AM-P3-T18` | **Depends On:** `AM-P1-T18`, `AM-P3-T02`, `KM-P1-T07` (`✅ Done`) | **Unlocks:** `AM-P3-T20`
- **تخمین:** `5 min` | **اولویت:** `Should` | **اسکیل:** `game-level-ui-design`
- **SoD:**
  - *داخل دامنه:* یک نمونه `TrainingDummy` (نامیرا — وقتی HP به `0` رسید بعد `1s` خودش دوباره پر می‌شود!) داخل `Arena_A`/`Arena_B` که فقط وقتی `CurrentPhase == WaitingForOpponent` است فعال می‌شود تا بازیکنی که زودتر ویو ৩ را تمام کرده، منتظر نماند و بتواند کامبو و دش را تمرین کند!
  - *خارج از دامنه:* تغییر منطق `TrainingDummy.prefab` پایه کامران.
- **DoD:**
  - [ ] در فاز `Waves` و `PvP` غیرفعال است تا شمارش دشمنان ویو را خراب نکند.
- **Acceptance Criteria (AC):**
  - **Given** P1 ویو ۳ و شاپ را تمام کرده و `WaitingForOpponent` است → **Then** یک دامی تمرینی نامیرا در آرنای خودش ظاهر می‌شود و با شلیک `DuelCountdown` فوری مخفی می‌شود.

---

### [AM-P3-T20] خودآزمایی نهایی آنلاین فاز ۳ (`Track A` — **Editor + Build 2P PvP!**)
- **فایل:** بدون فایل کد جدید (تست واقعی + ثبت نتایج در `Phase Gate Log`)
- **Prev:** `AM-P3-T19` | **Depends On:** `AM-P3-T01..T19` | **Unlocks:** `SYNC-P3`
- **تخمین:** `15 min` | **اولویت:** `Must` | **اسکیل:** `game-qa-playtest`
- **SoD:**
  - *داخل دامنه:* تست واقعی ۲ نمونه آنلاین (Unity Editor + Windows Build با Join Code):
    1. اتصال با Join Code
    2. تست `3-Hit Combo` + `Knockback` + `Micro Camera Shake` + `Weapon Hitstop`
    3. تست `Ready` دوطرفه → تلپورت به `Center_PvP_Arena` → `3-2-1` → دوئل واقعی
    4. تست **`Block`** (`75%` کاهش) و **`Perfect Parry`** (`0%` دمیج + `0.6s` Stagger + فلش طلایی)
    5. تست برد / باخت / باز شدن موس و **`3× Rematch`** تمیز پشت سر هم!
- **DoD:**
  - [ ] صفر خطای `P0` / `P1` در `Console` و هر ۳ دور Rematch کاملاً تمیز ریست می‌شوند.
- **Acceptance Criteria (AC):**
  - **Given** دو بازیکن ۳ بار پشت‌سرهم دوئل PvP و Rematch می‌زنند → **Then** هر بار HP، استت‌ها، فازها، تایمرها و کنترل‌ها دقیقاً از صفر بدون نشت وضعیت قبلی شروع می‌شوند.

---

## بخش دوم (Track B — کامران): کارت‌های `KM-P3-T01` تا `KM-P3-T22`

> دقیقاً بعد از **`KM-P2-T14`** شروع می‌شود. ابتدا **بلوک B1 (`Must` — منو، شاپ، UI دوئل)** تا Alpha سریع بسته شود، سپس **بلوک B2 (`Should` — ۳ تایپ دشمن طبق `GDD 3.G`)**.

### بلوک B1: منوی اصلی، لابی، شاپ قبل دوئل و UI دوئل/برنده (`Must`)

### [KM-P3-T01] ساخت `ShopItemData.cs` (`ScriptableObject`)
- **فایل:** `Assets/_Project/Scripts/Economy/ShopItemData.cs`
- **Prev:** `KM-P2-T14` | **Depends On:** `KM-P1-T11` (`✅ Done`) | **Unlocks:** `KM-P3-T02`
- **تخمین:** `5 min` | **اولویت:** `Must` | **اسکیل:** `game-stats-balance`
- **SoD:** تعریف `ScriptableObject` برای آیتم‌های شاپ قبل دوئل با استفاده از همان Enumهای `UpgradeStatType` و `MonsterCanColor` + `classicCanCost`, `upgradeAmount`, `maxPurchasesPerMatch`, `canColorTint`, `canIcon`, `valueDisplayText`, `description`, `isReservedPlaceholder`.
- **راهنما (Guide):** از `CreateAssetMenu("MonsterKnight/Shop Item")` بساز و در `Scripts/Economy/` قرار بده.
- **DoD:** بدون خطای کامپایل و قابل ساخت از منوی Create.
- **AC:** **Given** طراح یک فایل `ShopItemData` می‌سازد → **Then** همه فیلدهای قیمت، رنگ قوطی، سقف خرید و مقدار بونوس در Inspector قابل ویرایش‌اند.

---

### [KM-P3-T02] ساخت ۵ فایل آیتم شاپ در `Assets/_Project/Data/Shop/` (طبق `GDD 3.D`)
- **فایل:** `Assets/_Project/Data/Shop/Shop_*.asset` (۵ فایل)
- **Prev:** `KM-P3-T01` | **Depends On:** `KM-P3-T01`, `KM-P1-T02` (`✅ Done`) | **Unlocks:** `KM-P3-T03`
- **تخمین:** `6 min` | **اولویت:** `Must` | **اسکیل:** `game-stats-balance`
- **SoD:** ساخت دقیق ۵ آیتم تأییدشده:
  - `Shop_Red_Health` (`8 Cans`, `+30 Max HP`, قرمز)
  - `Shop_Gold_Damage` (`10 Cans`, `+6 DMG`, طلایی)
  - `Shop_Blue_AttackSpeed` (`10 Cans`, `+0.35 AS`, آبی)
  - `Shop_Silver_MoveSpeed` (`8 Cans`, `+1.2 MS`, نقره‌ای)
  - `Shop_Purple_Special` (`15 Cans`, Placeholder رزرو، بنفش)
- **راهنما (Guide):** پوشه `Assets/_Project/Data/Shop/` بساز و ۵ نمونه با کدهای Hex [STYLE_BIBLE.md](./STYLE_BIBLE.md) پر کن.
- **DoD:** هر ۵ فایل بدون مقدار صفر/اشتباه ذخیره شده‌اند.
- **AC:** **Given** هر فایل باز می‌شود → **Then** قیمت و اثر آن با جدول `GDD 3.D` دقیقاً یکسان است.

---

### [KM-P3-T03] ساخت Prefab و اسکریپت `ShopItemView`
- **فایل:** `Assets/_Project/Scripts/UI/ShopItemView.cs` • `Assets/_Project/Prefabs/UI/ShopItemView.prefab`
- **Prev:** `KM-P3-T02` | **Depends On:** `KM-P3-T01` | **Unlocks:** `KM-P3-T04`
- **تخمین:** `8 min` | **اولویت:** `Must` | **اسکیل:** `game-level-ui-design`
- **SoD:** نمایش عکس/رنگ قوطی مانستر، عنوان، مقدار اثر، **قیمت با آیکون قوطی کلاسیک سبز** و دکمه `Buy` (با حالت غیرفعال وقتی پول کافی نیست یا سقف خرید پر شده).
- **راهنما (Guide):** شبیه `UpgradeCardView` در `UI_Sandbox.unity` بساز و به‌عنوان Prefab ذخیره کن.
- **DoD:** Prefab خوانا با حالت `Affordable / CannotAfford / SoldOut`.
- **AC:** **Given** `RefreshState(currentCans = 5, remainingStock = 1)` روی آیتم `8` قوطی → **Then** دکمه `Buy` غیرقابل کلیک می‌شود.

---

### [KM-P3-T04] ساخت `ShopPanelUI.cs` (منوی شاپ قبل دوئل + دکمه `Ready for Duel`)
- **فایل:** `Assets/_Project/Scripts/UI/ShopPanelUI.cs`
- **Prev:** `KM-P3-T03` | **Depends On:** `KM-P3-T02`, `KM-P3-T03` | **Unlocks:** `KM-P3-T05`
- **تخمین:** `8 min` | **اولویت:** `Must` | **اسکیل:** `game-level-ui-design`
- **SoD:** پر کردن ۵ `ShopItemView`، نمایش موجودی زنده `Classic Cans`، دکمه بزرگ **`READY FOR DUEL`** و رویدادهای `OnItemBuyRequested(ShopItemData)` و `OnReadyClicked`.
- **راهنما (Guide):** در `UI_Sandbox.unity` با Anchor مناسب `1280×720` و `1920×1080` بچین و ذخیره کن.
- **DoD:** کلیک روی هر آیتم و دکمه `Ready` رویداد صحیح شلیک می‌کند.
- **AC:** **Given** ۵ آیتم و موجودی `20` داده می‌شود → **Then** تمام آیتم‌های قابل خرید فعال و دکمه `Ready` همیشه قابل کلیک است.

---

### [KM-P3-T05] ساخت `ShopTransactionController.cs` (خرید واقعی و تبدیل ارز به آپگرید)
- **فایل:** `Assets/_Project/Scripts/Economy/ShopTransactionController.cs`
- **Prev:** `KM-P3-T04` | **Depends On:** `KM-P1-T15` (`✅ Done`), `KM-P3-T04`, `AM-P2-T04` (`✅ Done`) | **Unlocks:** `KM-P3-T06`
- **تخمین:** `7 min` | **اولویت:** `Must` | **اسکیل:** `game-architecture-coding`
- **SoD:** چک `CurrencyWallet.TrySpend(item.classicCanCost)`، شمارش تعداد خرید هر آیتم در مچ (`maxPurchasesPerMatch`)، اعمال اثر روی `RuntimePlayerStats` (یا رویداد `SpecialAbility`) و متد `ResetShopStock()` برای `Rematch`.
- **راهنما (Guide):** هیچ کدی داخل UI برای کم کردن پول ننویس؛ تمام منطق خرید در این کلاس می‌ماند.
- **DoD:** بدون خطا و قابل تست در `UI_Sandbox`.
- **AC:** **Given** بازیکن `10` قوطی کلاسیک دارد و `Shop_Red_Health (8)` را می‌خرد → **Then** موجودی دقیقاً `2` می‌شود، `MaxHp` برابر `+30` می‌گردد و دیگر نمی‌تواند آیتم `8` قوطی بخرد.

---

### [KM-P3-T06] ساخت `WaitingForOpponentUI.cs` (صفحه انتظار بعد از `Ready`)
- **فایل:** `Assets/_Project/Scripts/UI/WaitingForOpponentUI.cs`
- **Prev:** `KM-P3-T05` | **Depends On:** `KM-P3-T04` | **Unlocks:** `KM-P3-T07`
- **تخمین:** `5 min` | **اولویت:** `Must` | **اسکیل:** `game-level-ui-design`
- **SoD:** نمایش پیام شفاف `Waiting for Opponent...` + وضعیت زنده حریف (`Opponent: Wave X/3` یا `In Shop` یا `READY!`) + یادآور کوتاه تمرین با دامی.
- **راهنما (Guide):** یک پنل جمع‌وجور بالا/وسط صفحه بساز که جلوی دید FPS گرم‌کردن با دامی را نگیرد!
- **DoD:** قابل نمایش/مخفی کردن با `Show()`/`Hide()`.
- **AC:** **Given** وضعیت حریف از `Wave 2` به `Shop` تغییر می‌کند → **Then** متن صفحه بلافاصله آپدیت می‌شود.

---

### [KM-P3-T07] ساخت `MainMenuUI.cs` (جایگزین نهایی `NetworkTestUI.cs`!)
- **فایل:** `Assets/_Project/Scripts/UI/MainMenuUI.cs`
- **Prev:** `KM-P3-T06` | **Depends On:** `KM-P1-T04` (`✅ Done`), `AM-P1-T21` (`✅ Done`) | **Unlocks:** `KM-P3-T08`
- **تخمین:** `10 min` | **اولویت:** `Must` | **اسکیل:** `game-level-ui-design`
- **SoD:** پنل شیک Canvas با پالت مشکی/سبز نئون مانستر: عنوان **`MONSTER KNIGHT`**، دکمه **`HOST MATCH`**، فیلد **`Join Code`** + دکمه **`JOIN MATCH`**، بنر نمایش خطا/وضعیت، دکمه `Mute` و `Quit`. *(کاملاً بدون `OnGUI`!)*
- **راهنما (Guide):** `RelayHostJoin` را از طریق رویداد/متدهای تمیز متصل کن و برای دکمه `Host/Join` حالت `Disabled` در حال اتصال (`IsBusy`) بگذار.
- **DoD:** با دوبار کلیک هیچ درخواستی دو بار فرستاده نمی‌شود.
- **AC:** **Given** کاربر کد خالی وارد می‌کند و `Join` می‌زند → **Then** پیام خطای واضح فارسی/انگلیسی نشان داده می‌شود و دکمه دوباره فعال می‌شود.

---

### [KM-P3-T08] ساخت `LobbyRoomUI.cs` (نمایش `Join Code` + `Copy` + وضعیت ۲ بازیکن)
- **فایل:** `Assets/_Project/Scripts/UI/LobbyRoomUI.cs`
- **Prev:** `KM-P3-T07` | **Depends On:** `KM-P3-T07` | **Unlocks:** `KM-P3-T09`
- **تخمین:** `7 min` | **اولویت:** `Must` | **اسکیل:** `game-level-ui-design`
- **SoD:** نمایش **`Join Code`** با فونت درشت + دکمه **`COPY`**, وضعیت **`Player 1 (Host): Connected`** و **`Player 2 (Client): Waiting / Connected`**، دکمه **`START MATCH`** (فقط برای Host و فقط وقتی ۲ بازیکن متصلند!) و `Leave`.
- **راهنما (Guide):** در `UI_Sandbox` به‌عنوان Prefab بساز تا در `SYNC-P3` مستقیم روی `Main_Game` بیفتد.
- **DoD:** دکمه `Copy` کد را داخل `GUIUtility.systemCopyBuffer` کپی می‌کند.
- **AC:** **Given** فقط ۱ بازیکن متصل است → **Then** دکمه `START MATCH` غیرفعال است؛ با ورود بازیکن ۲ فعال می‌شود.

---

### [KM-P3-T09] ساخت `PauseMenuUI.cs` (`Resume` / `Volume & Mute` / `Leave Match`)
- **فایل:** `Assets/_Project/Scripts/UI/PauseMenuUI.cs`
- **Prev:** `KM-P3-T08` | **Depends On:** `AM-P1-T14` (`✅ Done`) | **Unlocks:** `KM-P3-T10`
- **تخمین:** `6 min` | **اولویت:** `Must` | **اسکیل:** `game-level-ui-design`
- **SoD:** منوی Pause ساده و خوانا (بدون تغییر `Time.timeScale` در بازی آنلاین!) با `Resume`، اسلایدر `Volume` + دکمه `Mute` و `Leave Match`.
- **راهنما (Guide):** از `AudioListener.volume` استفاده کن و در `SYNC-P3` به `CursorController.OnGameplayInputChanged` وصل شود.
- **DoD:** `Time.timeScale` را دستکاری **نمی‌کند**!
- **AC:** **Given** بازیکن `Mute` می‌زند → **Then** صدا صفر می‌شود و با زدن دوباره دقیقاً به مقدار قبلی اسلایدر برمی‌گردد.

---

### [KM-P3-T10] ساخت `DuelHudUI.cs` (Crosshair + جان خودت/حریف + کول‌داون Dash + شمارش `3-2-1-FIGHT!`)
- **فایل:** `Assets/_Project/Scripts/UI/DuelHudUI.cs`
- **Prev:** `KM-P3-T09` | **Depends On:** `KM-P2-T12`, `AM-P3-T04`, `AM-P3-T05` | **Unlocks:** `KM-P3-T11`
- **تخمین:** `10 min` | **اولویت:** `Must` | **اسکیل:** `game-level-ui-design`
- **SoD:** ۵ عنصر حداقلی دوئل PvP:
  1. **Crosshair** کوچک مرکزی
  2. نوار **`MY HP`** (سبز)
  3. نوار **`OPPONENT HP`** (آبی/قرمز بالای صفحه)
  4. آیکون/نوار **`DASH`** (متصل به `PlayerDash.OnDashCooldownChanged`)
  5. متن بزرگ وسط **`3 - 2 - 1 - FIGHT!`** (متصل به `PvPDuelCountdown.OnCountdownTick`)
- **راهنما (Guide):** کاملاً تمیز بدون متن اضافه؛ کنار `OPPONENT HP` رنگ متمایز حریف را نشان بده.
- **DoD:** در `720p` و `1080p` بدون هم‌پوشانی ذخیره شده است.
- **AC:** **Given** `SetOpponentHp(60, 125)` صدا زده می‌شود → **Then** طول نوار حریف دقیقاً `48%` پر می‌شود.

---

### [KM-P3-T11] ساخت `WinnerScreenUI.cs` (`VICTORY / DEFEAT / DRAW` + `Rematch` + `Menu`)
- **فایل:** `Assets/_Project/Scripts/UI/WinnerScreenUI.cs`
- **Prev:** `KM-P3-T10` | **Depends On:** `AM-P3-T08`, `AM-P3-T09` | **Unlocks:** `KM-P3-T12`
- **تخمین:** `7 min` | **اولویت:** `Must` | **اسکیل:** `game-level-ui-design`
- **SoD:** نمایش نتیجه (`VICTORY` سبز / `DEFEAT` قرمز / `DRAW` طلایی)، دکمه **`REMATCH`** (با حالت `Waiting...` اگر یکی زده)، دکمه **`MAIN MENU`** و رویدادهای تمیز.
- **راهنما (Guide):** در `UI_Sandbox` با `Canvas` مستقل و Prefab بساز.
- **DoD:** هر ۳ حالت نتیجه تست شده‌اند.
- **AC:** **Given** `ShowResult(ResultType.Victory)` صدا زده می‌شود → **Then** تیتر `VICTORY` سبز و دکمه‌های `REMATCH` و `MAIN MENU` فوراً قابل کلیک‌اند.

---

### [KM-P3-T12] ساخت `AudioVolumeController.cs` (کنترل مشترک Volume و Mute)
- **فایل:** `Assets/_Project/Scripts/UI/AudioVolumeController.cs`
- **Prev:** `KM-P3-T11` | **Depends On:** `KM-P3-T07`, `KM-P3-T09` | **Unlocks:** `KM-P3-T13`
- **تخمین:** `4 min` | **اولویت:** `Must` | **اسکیل:** `game-level-ui-design`
- **SoD:** یک کلاس کوچک برای ذخیره `MasterVolume` و `IsMuted` در `PlayerPrefs` و هماهنگ‌سازی اسلایدر `MainMenuUI` و `PauseMenuUI`.
- **راهنما (Guide):** مقدار پیش‌فرض صدا `0.8f`.
- **DoD:** پس از بستن و باز کردن دوباره بازی، تنظیم صدا حفظ می‌شود.
- **AC:** **Given** کاربر صدا را روی `0.4` می‌گذارد و بازی را می‌بندد → **Then** در اجرای بعدی همچنان `0.4` است.

---

### [KM-P3-T13] به‌روزرسانی `WaveHudUI.cs` برای نمایش حالت `Shop` و جابه‌جایی تمیز با `DuelHudUI`
- **فایل:** `Assets/_Project/Scripts/UI/WaveHudUI.cs`
- **Prev:** `KM-P3-T12` | **Depends On:** `KM-P2-T12`, `KM-P3-T10` | **Unlocks:** `KM-P3-T14`
- **تخمین:** `5 min` | **اولویت:** `Must` | **اسکیل:** `game-level-ui-design`
- **SoD:** اضافه کردن متد `SetOpponentStatusText(string text)` (مثلاً `Wave 2/3` / `In Shop` / `Ready!`) و `SetVisible(bool)` تا هنگام شروع دوئل `WaveHudUI` خاموش و `DuelHudUI` روشن شود.
- **DoD:** هیچ دو HUD هم‌زمان روی صفحه نمی‌افتند.
- **AC:** **Given** فاز به `PvP` می‌رود → **Then** `WaveHudUI` مخفی و فقط `DuelHudUI` فعال است.

---

### [KM-P3-T14] بسته‌بندی تمام ۷ پنل UI فاز ۳ به‌صورت Prefab تمیز در `Assets/_Project/Prefabs/UI/`
- **فایل:** `Assets/_Project/Prefabs/UI/*.prefab`
- **Prev:** `KM-P3-T13` | **Depends On:** `KM-P3-T04..T13` | **Unlocks:** `KM-P3-T15`
- **تخمین:** `6 min` | **اولویت:** `Must` | **اسکیل:** `game-architecture-coding`
- **SoD:** اطمینان از اینکه `MainMenuUI`, `LobbyRoomUI`, `ShopPanelUI`, `WaitingForOpponentUI`, `PauseMenuUI`, `DuelHudUI`, `WinnerScreenUI` همگی Prefab مستقل در `Prefabs/UI/` هستند تا در `SYNC-P3` فقط با Drag&Drop وارد `Main_Game.unity` شوند!
- **DoD:** هیچ Prefab رفرنس شکسته (`Missing`) ندارد.
- **AC:** **Given** هر Prefab در یک Canvas خالی انداخته می‌شود → **Then** بدون `NullRef` و با چیدمان سالم نمایش داده می‌شود.

---

### [KM-P3-T15] تست رزولوشن واکنش‌گرا (`1280×720` و `1920×1080`) روی کل UI فاز ۳
- **فایل:** `Assets/_Project/Prefabs/UI/*.prefab`
- **Prev:** `KM-P3-T14` | **Depends On:** `KM-P3-T14` | **Unlocks:** `KM-P3-T16`
- **تخمین:** `6 min` | **اولویت:** `Must` | **اسکیل:** `game-level-ui-design`
- **SoD:** تنظیم `Canvas Scaler` روی `Scale With Screen Size (1920×1080, Match 0.5)` و بررسی بصری هر ۷ پنل در ۲ رزولوشن اصلی PC.
- **DoD:** هیچ متنی بریده یا بیرون کادر نیست و هیچ دکمه‌ای روی دکمه دیگر نمی‌افتد.
- **AC:** **Given** Game View از `1920×1080` به `1280×720` عوض می‌شود → **Then** تمام دکمه‌ها، کارت‌ها و نوارهای HP کاملاً خوانا و داخل کادرند.

---

### [KM-P3-T16] تست کامل چرخه UI فاز ۳ در `UI_Sandbox.unity` (Solo Test)
- **فایل:** `Assets/_Project/Scenes/UI_Sandbox.unity`
- **Prev:** `KM-P3-T15` | **Depends On:** `KM-P3-T01..T15` | **Unlocks:** `KM-P3-T17`
- **تخمین:** `8 min` | **اولویت:** `Must` | **اسکیل:** `game-qa-playtest`
- **SoD:** تست متوالی تمام صفحه‌های UI: `MainMenu → Lobby → WaveHUD → Shop (خرید قوطی قرمز/طلایی) → Waiting → DuelHUD (3-2-1) → Winner → Rematch`.
- **DoD:** صفر `NullRef` در `Console` و گذار نرم بین تمام صفحات.
- **AC:** **Given** موجودی شبیه ویو ۳ (`20 Cans`) وارد Shop می‌شود → **Then** خرید ۲ قوطی، زدن `Ready`، دیدن `Waiting`، شمارش `3-2-1` و نمایش `VICTORY` همگی تمیز اجرا می‌شوند.

---

### بلوک B2: پیاده‌سازی ۳ تایپ دشمن طبق `GDD.md` بخش `3.G` (`Should`)

### [KM-P3-T17] ارتقای `WaveConfig.cs` به لیست چند نوع دشمن در هر ویو
- **فایل:** [WaveConfig.cs](file:///d:/gamejam/monsterknight/Assets/_Project/Scripts/Enemies/WaveConfig.cs) + [WaveSpawner.cs](file:///d:/gamejam/monsterknight/Assets/_Project/Scripts/Enemies/WaveSpawner.cs)
- **Prev:** `KM-P3-T16` | **Depends On:** `KM-P1-T09`, `KM-P2-T08` | **Unlocks:** `KM-P3-T18`
- **تخمین:** `7 min` | **اولویت:** `Should` | **اسکیل:** `game-architecture-coding`
- **SoD:** افزودن `List<WaveEnemyEntry> entries` (شامل `enemyPrefab`, `enemyStats`, `count`, `spawnInterval`) به `WaveConfig` با حفظ سازگاری عقب‌رو با فیلدهای قدیمی `Wave_01..03` تا چیزی نشکند!
- **DoD:** `Wave_01..03` قبلی همچنان سالم اجرا می‌شوند و ویوهای ترکیبی (`Melee + Ranged + Horseman`) پشتیبانی می‌شوند.
- **AC:** **Given** یک `WaveConfig` شامل `2 Melee` و `1 Ranged` است → **Then** `WaveSpawner` دقیقاً هر ۳ را اسپاون کرده و فقط بعد از مرگ هر ۳ `OnWaveCleared` می‌دهد.

---

### [KM-P3-T18] ساخت `FireballProjectile.cs` و `Projectile_Fireball.prefab` (با هوک `Deflect`!)
- **فایل:** `Assets/_Project/Scripts/Enemies/FireballProjectile.cs` • `Assets/_Project/Prefabs/Enemies/Projectile_Fireball.prefab`
- **Prev:** `KM-P3-T17` | **Depends On:** `AM-P1-T17` (`✅ Done`) | **Unlocks:** `KM-P3-T19`
- **تخمین:** `8 min` | **اولویت:** `Should` | **اسکیل:** `game-architecture-coding`, `game-feel-juice`
- **SoD:** پرتابه کره‌ای درخشان با سرعت خوانا (`~9 m/s`)، عمر محدود (`4s`)، تخریب با دیوار، ضربه به `IDamageable` (جلوگیری از برخورد با خود شلیک‌کننده) + متد **`Deflect(Vector3 newDir, Transform newOwner)`** تا با `Perfect Parry` شوالیه به سمت دشمن برگردد!
- **DoD:** Prefab داخل `Prefabs/Enemies/` ذخیره شده و نشت آبجکت ندارد.
- **AC:** **Given** فایربال به دیوار یا بازیکن می‌خورد → **Then** فقط یک‌بار دمیج می‌زند (یا برخورد دیوار) و حذف می‌شود؛ اگر `Deflect` شود به جهت دوربین بازیکن برمی‌گردد و به دشمن آسیب می‌زند!

---

### [KM-P3-T19] ساخت `EnemyRangedAI.cs` و `NPC_Ranged.prefab` (فایربال + تلگراف `0.6s`)
- **فایل:** `Assets/_Project/Scripts/Enemies/EnemyRangedAI.cs` • `Assets/_Project/Prefabs/Enemies/NPC_Ranged.prefab` • `EnemyStats_Ranged.asset`
- **Prev:** `KM-P3-T18` | **Depends On:** `KM-P2-T02`, `KM-P3-T18` | **Unlocks:** `KM-P3-T20`
- **تخمین:** `10 min` | **اولویت:** `Should` | **اسکیل:** `game-feel-juice`, `game-stats-balance`
- **SoD:** دشمن برددار که در فاصله `6–10m` می‌ماند، **`0.6s` تلگراف شارژ واضح** (بزرگ شدن/نور فایربال جلوی خودش!) نشان می‌دهد، سپس `Projectile_Fireball` را به سمت موقعیت لحظه شلیک بازیکن پرتاب می‌کند (نه دنبال‌کننده ناعادلانه!).
- **DoD:** ظاهر متمایز از `NPC_Basic` دارد، `HealthComponent`/`HitFlashFeedback`/`LootDropper` متصل است.
- **AC:** **Given** بازیکن `0.6s` تلگراف شارژ را می‌بیند و به چپ `Dash` می‌زند → **Then** فایربال از کنارش رد می‌شود و هیچ دمیجی نمی‌خورد.

---

### [KM-P3-T20] ساخت `HorsemanMount.cs` و `NPC_Horseman.prefab` (مینی‌باس **۲ فازی**!)
- **فایل:** `Assets/_Project/Scripts/Enemies/HorsemanMount.cs` • `Assets/_Project/Prefabs/Enemies/NPC_Horseman.prefab` • `EnemyStats_Horse.asset` • `EnemyStats_Rider.asset`
- **Prev:** `KM-P3-T19` | **Depends On:** `KM-P2-T05`, `KM-P2-T08` | **Unlocks:** `KM-P3-T21`
- **تخمین:** `10 min` | **اولویت:** `Should` | **اسکیل:** `game-architecture-coding`, `game-feel-juice`
- **SoD:** پیاده‌سازی ترفند ساده و فوق‌العاده جذاب `GDD 3.G`:
  - **فاز ۱ (سوار):** `Mount` سریع‌تر (`moveSpeed ~ 5.2`) با HP جدا (`EnemyStats_Horse`: مثلاً `80 HP`).
  - **فاز ۲ (پیاده شدن):** لحظه‌ای که `Mount.OnDied` شلیک شد: **`2` قوطی کلاسیک جایزه** همان‌جا دراپ می‌شود + **`NPC_Rider`** (`NPC_Basic` با `EnemyStats_Rider` قوی‌تر) دقیقاً روی زمین (`Y = 0`) اسپاون شده و در شمارنده `WaveSpawner` ثبت می‌شود تا ویو **قبل از مرگ سوارکار** تمام نشود!
- **DoD:** `WaveSpawner` مرگ `Rider` را می‌شمارد (نه فقط مرگ `Mount`!).
- **AC:** **Given** `NPC_Horseman` در `Wave 3` هست → **When** بازیکن فقط **اسب** را می‌کشد → **Then** `2` قوطی سبز می‌افتد، `Rider` فوراً پیاده ظاهر می‌شود و ویو ۳ هنوز تمام نشده است؛ فقط پس از کشتن `Rider` ویو تمام می‌شود!

---

### [KM-P3-T21] به‌روزرسانی چیدمان و بالانس `Wave_01`, `Wave_02` و `Wave_03`
- **فایل:** `Assets/_Project/Data/Waves/Wave_01..03.asset`
- **Prev:** `KM-P3-T20` | **Depends On:** `KM-P3-T17`, `KM-P3-T19`, `KM-P3-T20` | **Unlocks:** `KM-P3-T22`
- **تخمین:** `5 min` | **اولویت:** `Should` | **اسکیل:** `game-stats-balance`
- **SoD:** چیدمان منحنی سختی پیشنهادی `GDD 3.G`:
  - **`Wave_01`:** `3` عدد `NPC_Basic` (آموزش امن)
  - **`Wave_02`:** `3` عدد `NPC_Basic` + `2` عدد `NPC_Ranged` (تنش و `Dash`)
  - **`Wave_03`:** `1` عدد `NPC_Horseman` (۲ فازی!) + `2` عدد `NPC_Basic` + `1` عدد `NPC_Ranged` (اوج قبل از شاپ و PvP!)
- **DoD:** کل دراپ قوطی‌های کلاسیک تا پایان ویو ۳ منطقی برای خرید ۱–۲ قوطی شاپ (`8–15 Cans`) است.
- **AC:** **Given** بازیکن هر ۳ ویو را کامل می‌کند → **Then** حدود `18–26` قوطی کلاسیک جمع می‌کند (کافی برای تصمیم واقعی در شاپ: مثلاً `Red 8 + Gold 10 = 18`!).

---

### [KM-P3-T22] تست کامل هر ۳ تایپ دشمن در موج‌های ۱ تا ۳ (`Track B`)
- **فایل:** تست روی `UI_Sandbox` / صحنه تست Track B
- **Prev:** `KM-P3-T21` | **Depends On:** `KM-P3-T17..T21` | **Unlocks:** `SYNC-P3`
- **تخمین:** `10 min` | **اولویت:** `Should` | **اسکیل:** `game-qa-playtest`
- **SoD:** بررسی عملی کل ۳ موج با هر ۳ دشمن (`Basic`, `Ranged`, `Horseman` دو فازی)، فایربال، پاداش مرگ اسب و شمارش درست `WaveSpawner`.
- **DoD:** صفر Soft-Lock و صفر `NullRef` در `Console`.
- **AC:** **Given** `Wave 3` با `Horseman` فعال است → **Then** فقط پس از مرگ کامل `Rider`، `Basic`ها و `Ranged` رویداد `OnAllWavesCompleted` شلیک می‌شود.

---

## گیت ادغام و نقد انتقادی مشترک (`SYNC-P3` — **Alpha Complete!**)
- **مالک:** امیرمهدی + کامران | **Depends On:** `AM-P3-T01..T20` و `KM-P3-T01..T22` *(در صورت کمبود وقت، `KM-P3-T17..T22` با Cut-Line قابل تعویق است)* | **Unlocks:** **`Phase 4 (Beta — Assets, VFX, Audio & Balance)`**
- **هدف:** ادغام نهایی در **`Main_Game.unity`** (حذف کامل `NetworkTestUI` موقت و جایگزینی با `MainMenuUI` + `LobbyRoomUI`)، اتصال همه سیستم‌های Track A و Track B و اجرای نقد انتقادی **`game-critical-review` (`Keep / Fix / Cut`)**.
- **Acceptance Criteria (AC):**
  - **Given** ۲ بازیکن واقعی با ۲ Build جدا (یا ۲ PC روی اینترنت با Join Code) وارد بازی می‌شوند → **Then** کل حلقه `MainMenu → Lobby → Waves 1→2→3 (Melee/Ranged/Horseman + Drops + Draft + SecondWind Pushback) → Pre-Duel Shop → Ready Sync → Center PvP (3-2-1 + Combo + Dash + Block/Parry + Knockback + Synced HP) → Winner → Rematch (×3)` بدون هیچ باگ `P0`/`P1` اجرا می‌شود!
