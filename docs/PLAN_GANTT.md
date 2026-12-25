# گانت‌چارت خطی دوتیمی پروژه `MonsterKnight` (3D FPS — Online 2P)

این فایل **تنها منبع حقیقت (Single Source of Truth)** برای ترتیب اجرای تسک‌ها، وابستگی‌ها و تقسیم کار بین **امیرمهدی** و **کامران** است.
- سند طراحی بازی (v2.0): [GDD.md](./GDD.md)
- راهنمای سبک بصری: [STYLE_BIBLE.md](./STYLE_BIBLE.md)
- قالب استاندارد کارت تسک: [TASK_TEMPLATE.md](./TASK_TEMPLATE.md)
- کارت‌های کامل فاز ۲ (همراه `Guide + SoD + DoD + AC`): [PHASE_2_TASKS.md](./PHASE_2_TASKS.md)
- قانون اجرای تک‌به‌تک: [AGENTS.md](../AGENTS.md)
- مشخصات قفل‌شده: **Unity 6 (`6000.5.2f1`)** | **PC (Windows)** | **3D First-Person** | **Online 2P رایگان (NGO + Unity Relay Join Code)** | **۲ آرنای مجزا → شاپ → دوئل 1v1 PvP مرکزی**
- **قاعده میکرو بودن (Atomic):** هر تسک دقیقاً **۱ خروجی مشخص** (۱ تصمیم / ۱ پکیج / ۱ اسکریپت / ۱ Prefab / ۱ تنظیم) است و معمولاً **۳ تا ۱۰ دقیقه** طول می‌کشد.

---

## نشانگر تسک‌های فعال (Active Task Pointers)

| مالک | تسک فعال فعلی | وضعیت |
|---|---|---|
| **امیرمهدی (Track A — FPS Controller / Combat / Online NGO+Relay / PvP)** | `CURRENT_TASK_AMIRMAHDI: AM-P2-T14` | `🟡 Waiting Approval (Pre-Gate)` *(فاز ۱ تمام ✅)* |
| **کامران (Track B — Waves / 3D NPCs / Monster Cans / Draft Cards / Shop UI)** | `CURRENT_TASK_KAMRAN: KM-P1-T15` | `🟡 Waiting Approval (Pre-Gate)` *(پس از T20 ادامه به `KM-P2-T01`)* |
| **گیت ادغام فاز ۱ (Integration Gate)** | `SYNC-P1` | `⬜ Optional Quick Sync (پس از KM-P1-T20؛ قابل ادغام در SYNC-P2)` |
| **گیت ادغام فاز ۲ (Integration Gate)** | `SYNC-P2` | `⬜ Locked (منتظر AM-P2-T14 و KM-P2-T14)` |

---

## تفکیک مالکیت پوشه‌ها (جلوگیری از Merge Conflict در Unity)

| مالک | پوشه‌ها و صحنه‌های اختصاصی |
|---|---|
| **امیرمهدی (Track A)** | `Assets/_Project/Scripts/Player/` • `.../Scripts/Combat/` • `.../Scripts/Network/` • `.../Scripts/Match/` • `.../Prefabs/Player/` • `.../Scenes/Arena_Combat.unity` |
| **کامران (Track B)** | `Assets/_Project/Scripts/Enemies/` • `.../Scripts/Economy/` • `.../Scripts/Upgrades/` • `.../Scripts/UI/` • `.../Data/` • `.../Prefabs/Enemies/` • `.../Prefabs/Pickups/` • `.../Scenes/UI_Sandbox.unity` |
| **مشترک (فقط در SYNC Gate)** | `Assets/_Project/Scenes/Main_Game.unity` • `Assets/_Project/Scripts/Core/` *(قراردادها/Interfaces)* |

---

## نمای کلان فازها (Macro Roadmap — ۶ فاز)

```mermaid
flowchart LR
    P1["Phase 1<br/>3D FPS Core + NGO Relay<br/>24 AM ✅ | 14/20 KM"] --> P2["Phase 2<br/>Upgrades, Dash, SecondWind, Waves & HUD<br/>14 AM + 14 KM + SYNC-P2"]
    P2 --> P3["Phase 3 (Alpha)<br/>Pre-Duel Shop + 1v1 PvP + Rematch"]
    P3 --> P4["Phase 4 (Beta)<br/>Monster Can Art, Viewmodel & Balance"]
    P4 --> P5["Phase 5<br/>Abilities, Juice & Polish"]
    P5 --> P6["Phase 6<br/>Online QA, Freeze & PC Build"]
```

---

## بخش اول (Track A): گانت‌چارت امیرمهدی — فاز ۱ (**✅ تکمیل**)

| # | ID | میکروتسک (دقیقاً ۱ خروجی) | Prev | Depends On | Unlocks | SoD / DoD (خلاصه) | تخمین | اولویت | اسکیل | وضعیت |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | `AM-P1-T01` | نهایی کردن قاعده مرگ وسط ویو در `GDD.md` | `NONE` | `NONE` | `AM-P1-T02` | **SoD:** `GDD v2.0` • **DoD:** یک گزینه قطعی ثبت و از سؤالات باز خارج شده | 5m | `Must` | `game-ideation-pitch` | `✅ Done` |
| 2 | `AM-P1-T02` | ساخت فقط پوشه‌های Track A و `Core` داخل `Assets/_Project/` | `AM-P1-T01` | `AM-P1-T01` | `AM-P1-T03` | **SoD:** Unity باز • **DoD:** پوشه‌های Track A و Core ساخته شده | 3m | `Must` | `game-architecture-coding` | `✅ Done` |
| 3 | `AM-P1-T03` | بررسی/نصب فقط پکیج `Input System` + تنظیم Active Input Handling | `AM-P1-T02` | `AM-P1-T02` | `AM-P1-T04` | **SoD:** Package Manager • **DoD:** `Input System` بدون ارور نصب و فعال است | 5m | `Must` | `game-architecture-coding` | `✅ Done` |
| 4 | `AM-P1-T04` | نصب فقط پکیج `Netcode for GameObjects (NGO)` | `AM-P1-T03` | `AM-P1-T02` | `AM-P1-T05` | **SoD:** بدون نوشتن کد • **DoD:** پکیج NGO بدون خطای کامپایل نصب شده | 5m | `Must` | `game-architecture-coding` | `✅ Done` |
| 5 | `AM-P1-T05` | نصب فقط پکیج `Unity Multiplayer Services` | `AM-P1-T04` | `AM-P1-T04` | `AM-P1-T06` | **SoD:** NGO نصب شده • **DoD:** پکیج Relay بدون ارور کامپایل نصب شده | 5m | `Must` | `game-architecture-coding` | `✅ Done` |
| 6 | `AM-P1-T06` | اتصال پروژه Unity به Unity Cloud (Free) و فعال‌سازی Relay در Dashboard | `AM-P1-T05` | `AM-P1-T05` | `AM-P1-T07` | **SoD:** اکانت Unity • **DoD:** Project ID متصل و سرویس Relay روی `ON` است | 10m | `Must` | `game-architecture-coding` | `✅ Done` |
| 7 | `AM-P1-T07` | ساخت فقط فایل `PlayerInputActions` (`Move`, `Look`, `Attack`, `Dash`, `Pause`) | `AM-P1-T06` | `AM-P1-T03` | `AM-P1-T08` | **SoD:** Input System فعال • **DoD:** اکشن‌های کیبورد+موس بدون تداخل ثبت و ذخیره شده | 7m | `Must` | `game-architecture-coding` | `✅ Done` |
| 8 | `AM-P1-T08` | ساخت فقط `PlayerStats.cs` (`ScriptableObject`) + نمونه `DefaultKnightStats` | `AM-P1-T07` | `AM-P1-T02` | `AM-P1-T09` | **SoD:** بدون هاردکد اعداد • **DoD:** فایل داده با فیلدهای پایه ساخته شده | 7m | `Must` | `game-stats-balance` | `✅ Done` |
| 9 | `AM-P1-T09` | ساخت صحنه `Arena_Combat.unity` + نور + کف ساده `Arena_A` | `AM-P1-T08` | `AM-P1-T02` | `AM-P1-T10` | **SoD:** پوشه Scenes آماده • **DoD:** صحنه ذخیره شده و کف با Collider دارد | 5m | `Must` | `game-level-ui-design` | `✅ Done` |
| 10 | `AM-P1-T10` | افزودن دیوارها و `SpawnPoint_P1` به `Arena_A` + ساخت `Arena_B` و `SpawnPoint_P2` | `AM-P1-T09` | `AM-P1-T09` | `AM-P1-T11` | **SoD:** `Arena_A` آماده • **DoD:** دو آرنای جدا با Spawn Point مشخص | 7m | `Must` | `game-level-ui-design` | `✅ Done` |
| 11 | `AM-P1-T11` | ساخت کف، دیوارها و دو Spawn Point روبه‌روی هم برای `Center_PvP_Arena` | `AM-P1-T10` | `AM-P1-T10` | `AM-P1-T12` | **SoD:** آرنا A/B آماده • **DoD:** آرنای مرکزی PvP مستقل و آماده تلپورت | 7m | `Must` | `game-level-ui-design` | `✅ Done` |
| 12 | `AM-P1-T12` | ساخت Prefab پایه `Knight_FP` (`CharacterController` + کپسول + `NetworkObject`) | `AM-P1-T11` | `AM-P1-T04, AM-P1-T09` | `AM-P1-T13` | **SoD:** NGO نصب • **DoD:** Prefab ذخیره و بدون ارور روی `Arena_A` می‌ایستد | 7m | `Must` | `game-architecture-coding` | `✅ Done` |
| 13 | `AM-P1-T13` | افزودن `CameraPivot` + دوربین FP + شمشیر موقت (`Viewmodel`) | `AM-P1-T12` | `AM-P1-T12` | `AM-P1-T14` | **SoD:** `Knight_FP` موجود • **DoD:** شمشیر پایین-راست جلوی دوربین دیده می‌شود | 7m | `Must` | `game-architecture-coding` | `✅ Done` |
| 14 | `AM-P1-T14` | ساخت فقط اسکریپت `CursorController.cs` | `AM-P1-T13` | `AM-P1-T07` | `AM-P1-T15` | **SoD:** Input Asset آماده • **DoD:** قفل/آزاد شدن موس با `Esc` تست شد | 5m | `Must` | `game-architecture-coding` | `✅ Done` |
| 15 | `AM-P1-T15` | ساخت فقط اسکریپت `FirstPersonLook.cs` | `AM-P1-T14` | `AM-P1-T07, T08, T13, T14` | `AM-P1-T16` | **SoD:** دوربین آماده • **DoD:** چرخش موس نرم و محدودشده | 8m | `Must` | `game-architecture-coding` | `✅ Done` |
| 16 | `AM-P1-T16` | ساخت فقط اسکریپت `FirstPersonMotor.cs` | `AM-P1-T15` | `AM-P1-T07, T08, T12` | `AM-P1-T17` | **SoD:** Prefab آماده • **DoD:** حرکت و برخورد با دیوار سالم | 8m | `Must` | `game-architecture-coding` | `✅ Done` |
| 17 | `AM-P1-T17` | ساخت فقط اینترفیس مشترک `IDamageable.cs` در `Scripts/Core/` | `AM-P1-T16` | `AM-P1-T02` | `AM-P1-T18` | **SoD:** پوشه `Core` آماده • **DoD:** بدون ارور کامپایل | 3m | `Must` | `game-architecture-coding` | `✅ Done` |
| 18 | `AM-P1-T18` | ساخت فقط اسکریپت `HealthComponent.cs` | `AM-P1-T17` | `AM-P1-T08, T17` | `AM-P1-T19` | **SoD:** `IDamageable` موجود • **DoD:** رویدادهای کاهش HP و مرگ سالم | 7m | `Must` | `game-architecture-coding` | `✅ Done` |
| 19 | `AM-P1-T19` | ساخت فقط اسکریپت `MeleeAttack.cs` | `AM-P1-T18` | `AM-P1-T07, T08, T13, T17` | `AM-P1-T20a` | **SoD:** کنترل FPS و `IDamageable` • **DoD:** دمیج به هدف تست تأیید شد | 10m | `Must` | `game-architecture-coding` | `✅ Done` |
| 20a | `AM-P1-T20a` | ساخت فقط `SwordSwingFeedback.cs` | `AM-P1-T19` | `AM-P1-T19` | `AM-P1-T20b` | **SoD:** `MeleeAttack` فعال • **DoD:** حرکت ۳ فازی شمشیر تأیید شد | 5m | `Must` | `game-feel-juice` | `✅ Done` |
| 20b | `AM-P1-T20b` | ساخت فقط `HitFlashFeedback.cs` (URP `MaterialPropertyBlock`) | `AM-P1-T20a` | `AM-P1-T18` | `AM-P1-T21` | **SoD:** `HealthComponent` آماده • **DoD:** فلش برخورد روی `Cube` تأیید شد | 5m | `Must` | `game-feel-juice` | `✅ Done` |
| 21 | `AM-P1-T21` | ساخت فقط اسکریپت `RelayHostJoin.cs` | `AM-P1-T20b` | `AM-P1-T04, T05, T06` | `AM-P1-T22a` | **SoD:** Relay فعال • **DoD:** کامپایل سالم با MPS `2.2.4` | 10m | `Must` | `game-architecture-coding` | `✅ Done` |
| 22a | `AM-P1-T22a` | ساخت فقط `NetworkKnightOwner.cs` + `NetworkTransform (Owner)` | `AM-P1-T21` | `AM-P1-T10, T12, T16, T21` | `AM-P1-T22b` | **SoD:** `RelayHostJoin` آماده • **DoD:** Prefab آماده شبکه | 8m | `Must` | `game-architecture-coding` | `✅ Done` |
| 22b | `AM-P1-T22b` | ساخت `NetworkTestUI.cs` + تست واقعی ۲ بازیکن آنلاین | `AM-P1-T22a` | `AM-P1-T21, T22a` | `AM-P2-T01` | **SoD:** `Knight_FP` آماده شبکه • **DoD:** اتصال ۲ بازیکن در `Arena_A`/`Arena_B` تأیید شد | 10m | `Must` | `game-architecture-coding` | `✅ Done` |

---

## بخش اول — ادامه (Track A): گانت‌چارت امیرمهدی — **فاز ۲** (**۱۴ میکروتسک — آماده شروع فوری!**)

> کارت‌های کامل (همراه `Guide`، `SoD`، `DoD` و **`Acceptance Criteria`**): [PHASE_2_TASKS.md](./PHASE_2_TASKS.md)  
> هیچ‌کدام از تسک‌های `AM-P2-T01` تا `AM-P2-T14` به تسک‌های باقی‌مانده کامران (`KM-P1-T15..T20`) وابسته نیستند!

### نمودار وابستگی خطی امیرمهدی فاز ۲ (`AM-P2-T01` → `AM-P2-T14`)

```mermaid
flowchart TD
    A201["P2-T01<br/>RuntimePlayerStats"] --> A202["P2-T02<br/>Motor/Melee Hook"]
    A202 --> A203["P2-T03<br/>PlayerHealthSync"]
    A203 --> A204["P2-T04<br/>UpgradeReceiver"]
    A204 --> A205["P2-T05<br/>Upgrade Card Test"]
    A205 --> A206["P2-T06<br/>PlayerDash.cs"]
    A206 --> A207["P2-T07<br/>Wire Dash + NGO"]
    A207 --> A208["P2-T08<br/>Health I-Frames"]
    A208 --> A209["P2-T09<br/>SecondWindRespawn"]
    A209 --> A210["P2-T10<br/>Wire & Test Death"]
    A210 --> A211["P2-T11<br/>PvP Arena Naming"]
    A211 --> A212["P2-T12<br/>PlayerMatchProgress"]
    A212 --> A213["P2-T13<br/>ArenaSpawnRig x4"]
    A213 --> A214["P2-T14<br/>UiFocusBridge + Test"]
    A214 --> S2["SYNC-P2"]
```

### جدول گانت‌چارت امیرمهدی (Track A — Phase 2)

| # | ID | میکروتسک (دقیقاً ۱ خروجی) | Prev | Depends On | Unlocks | DoD / AC (خلاصه) | تخمین | اولویت | اسکیل | وضعیت |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | `AM-P2-T01` | ساخت `RuntimePlayerStats.cs` (کپی زمان اجرای `PlayerStats` بدون دستکاری Asset) | `AM-P1-T22b` | `AM-P1-T08` | `AM-P2-T02` | **DoD:** متصل به `DefaultKnightStats` • **AC:** تغییر استت در `Play` فایل Asset را تغییر نمی‌دهد | 7m | `Must` | `game-architecture-coding` | `✅ Done` |
| 2 | `AM-P2-T02` | اتصال `FirstPersonMotor` و `MeleeAttack` به `RuntimePlayerStats` | `AM-P2-T01` | `AM-P2-T01` | `AM-P2-T03` | **DoD:** Fallback ایمن به `stats` • **AC:** تغییر سرعت/دمیج از فریم/ضربه بعد اثر می‌کند | 8m | `Must` | `game-architecture-coding` | `✅ Done` |
| 3 | `AM-P2-T03` | افزودن `IncreaseMaxHp` به `HealthComponent` + ساخت `PlayerHealthSync.cs` | `AM-P2-T02` | `AM-P1-T18, AM-P2-T01` | `AM-P2-T04` | **DoD:** مستقل از `PlayerStats` • **AC:** `+25 Max HP` جان فعلی را هم `+25` می‌کند | 7m | `Must` | `game-architecture-coding` | `✅ Done` |
| 4 | `AM-P2-T04` | ساخت `PlayerUpgradeReceiver.cs` (`ApplyUpgrade(UpgradeCardData)`) | `AM-P2-T03` | `KM-P1-T11, AM-P2-T01, AM-P2-T03` | `AM-P2-T05` | **DoD:** ۵ نوع `UpgradeStatType` پشتیبانی شده • **AC:** کارت `SpecialAbility` رویداد مجزا می‌دهد | 7m | `Must` | `game-architecture-coding` | `✅ Done` |
| 5 | `AM-P2-T05` | تست عملی ۵ کارت واقعی `Data/Upgrades/` روی `Knight_FP` در `Arena_Combat` | `AM-P2-T04` | `KM-P1-T12, AM-P2-T04` | `AM-P2-T06` | **DoD:** بدون ارور • **AC:** کارت دمیج (`+5`) مکعب `100HP` را در ۴ ضربه می‌کشد | 5m | `Must` | `game-qa-playtest` | `✅ Done` |
| 6 | `AM-P2-T06` | ساخت `PlayerDash.cs` (`Left Shift` + `RuntimePlayerStats` + Input Buffer) | `AM-P2-T05` | `AM-P1-T07, AM-P2-T01` | `AM-P2-T07` | **DoD:** از `CharacterController.Move` استفاده می‌کند • **AC:** دش `~2.8m` بدون عبور از دیوار | 8m | `Must` | `game-feel-juice` | `✅ Done` |
| 7 | `AM-P2-T07` | اتصال `PlayerDash` روی `Knight_FP.prefab` و فیلتر `IsOwner` در `NetworkKnightOwner` | `AM-P2-T06` | `AM-P2-T06, AM-P1-T22a` | `AM-P2-T08` | **DoD:** Save شده • **AC:** فقط مالک دش دارد و در حالت `Esc` غیرفعال است | 5m | `Must` | `game-feel-juice` | `✅ Done` |
| 8 | `AM-P2-T08` | افزودن پشتیبانی `I-Frames` (`SetInvulnerable(float)`) به `HealthComponent.cs` | `AM-P2-T07` | `AM-P1-T18` | `AM-P2-T09` | **DoD:** ریست در `ResetHealth()` • **AC:** در بازه ضدضربه `TakeDamage` هیچ اثری ندارد | 5m | `Must` | `game-architecture-coding` | `✅ Done` |
| 9 | `AM-P2-T09` | ساخت `SecondWindRespawn.cs` (`3s` / پوش‌بک شعاعی / `50% HP` / `2s` ضدضربه / `-25%` ارز) | `AM-P2-T08` | `AM-P1-T01, AM-P2-T08` | `AM-P2-T10` | **DoD:** اعداد `SerializeField` • **AC:** دشمنان نزدیک پس زده می‌شوند و فقط در فاز ویو فعال است | 8m | `Must` | `game-architecture-coding` | `✅ Done` |
| 10 | `AM-P2-T10` | اتصال و تست مرگ `SecondWindRespawn` روی `Knight_FP.prefab` و `NetworkKnightOwner` | `AM-P2-T09` | `AM-P2-T09` | `AM-P2-T11` | **DoD:** Save شده • **AC:** مرگ → ۳ ثانیه توقف → ری‌اسپاون با `50 HP` و `2s` ضدضربه | 5m | `Must` | `game-qa-playtest` | `✅ Done` |
| 11 | `AM-P2-T11` | مرتب‌سازی نام‌های `Center_PvP_Arena` (`Floor_PvP`, `PvP_Spawn_P1`, `PvP_Spawn_P2`) | `AM-P2-T10` | `AM-P1-T11` | `AM-P2-T12` | **DoD:** نام تکراری حذف • **AC:** دو Spawn Point با فاصله `16m` روبه‌روی هم | 4m | `Must` | `game-level-ui-design` | `✅ Done` |
| 12 | `AM-P2-T12` | ساخت `PlayerMatchProgress.cs` (`NetworkVariable` برای Wave / Cans / Ready) | `AM-P2-T11` | `AM-P1-T22a` | `AM-P2-T13` | **DoD:** روی `Knight_FP.prefab` • **AC:** تغییر ویو کلاینت سمت Host دیده می‌شود | 8m | `Must` | `game-architecture-coding` | `✅ Done` |
| 13 | `AM-P2-T13` | ساخت `ArenaSpawnRig.cs` + ۴ نقطه `EnemySpawn_01..04` در `Arena_A` و `Arena_B` | `AM-P2-T12` | `AM-P1-T10` | `AM-P2-T14` | **DoD:** روی هر دو آرنا وصل • **AC:** همه نقاط حداقل `8m` از بازیکن فاصله دارند | 6m | `Must` | `game-level-ui-design` | `✅ Done` |
| 14 | `AM-P2-T14` | ساخت `PlayerUiFocusBridge.cs` + خودآزمایی کامل Track A فاز ۲ | `AM-P2-T13` | `AM-P1-T14, AM-P2-T04..T13` | `SYNC-P2` | **DoD:** بدون Error • **AC:** `EnterUiMode()` موس را آزاد و حمله را قفل می‌کند | 8m | `Must` | `game-qa-playtest` | `🟡` |

---

## بخش دوم (Track B): گانت‌چارت کامران — فاز ۱ (**۲۰ میکروتسک — ۱۴/۲۰ انجام‌شده**)

| # | ID | میکروتسک (دقیقاً ۱ خروجی) | Prev | Depends On | Unlocks | SoD / DoD (خلاصه) | تخمین | اولویت | اسکیل | وضعیت |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | `KM-P1-T01` | نهایی کردن جدول نگاشت رنگ/طعم قوطی مانستر ← اثر بازی در `GDD.md` | `NONE` | `NONE` | `KM-P1-T02` | **SoD:** `GDD v2.0` • **DoD:** رنگ هر استت قفل شده | 5m | `Must` | `game-ideation-pitch` | `✅ Done` |
| 2 | `KM-P1-T02` | ثبت اعداد پایه (مقدار بونوس هر کارت + قیمت اولیه آیتم‌های شاپ) در `GDD.md` | `KM-P1-T01` | `KM-P1-T01` | `KM-P1-T03` | **SoD:** جدول رنگ قفل • **DoD:** اعداد اولیه بدون ابهام ثبت شده‌اند | 7m | `Must` | `game-stats-balance` | `✅ Done` |
| 3 | `KM-P1-T03` | ساخت فقط پوشه‌های Track B داخل `Assets/_Project/` | `KM-P1-T02` | `KM-P1-T01` | `KM-P1-T04` | **SoD:** Unity باز • **DoD:** پوشه‌های Track B ساخته شده | 3m | `Must` | `game-architecture-coding` | `✅ Done` |
| 4 | `KM-P1-T04` | ساخت `docs/STYLE_BIBLE.md` (پالت هگز برند) و `CREDITS.md` | `KM-P1-T03` | `KM-P1-T01` | `KM-P1-T05` | **SoD:** جدول رنگ قفل • **DoD:** پالت رنگی آرنا و قوطی‌ها ثبت شده | 5m | `Must` | `game-assets-pipeline` | `✅ Done` |
| 5 | `KM-P1-T05` | ساخت Materialهای ساده Greybox داخل Unity | `KM-P1-T04` | `KM-P1-T03, KM-P1-T04` | `KM-P1-T06` | **SoD:** Style Bible آماده • **DoD:** ۹ متریال URP آماده استفاده | 7m | `Must` | `game-assets-pipeline` | `✅ Done` |
| 6 | `KM-P1-T06` | ساخت فقط `EnemyStats.cs` (`ScriptableObject`) + نمونه `EnemyStats_Basic` | `KM-P1-T05` | `KM-P1-T03` | `KM-P1-T07` | **SoD:** پوشه Data آماده • **DoD:** فایل داده ساخته شده | 7m | `Must` | `game-stats-balance` | `✅ Done` |
| 7 | `KM-P1-T07` | ساخت فقط Prefab سه‌بعدی `TrainingDummy` | `KM-P1-T06` | `KM-P1-T03` | `KM-P1-T08` | **SoD:** پوشه Enemies آماده • **DoD:** ذخیره شده | 5m | `Must` | `game-architecture-coding` | `✅ Done` |
| 8 | `KM-P1-T08` | ساخت فقط Prefab سه‌بعدی `NPC_Basic` | `KM-P1-T07` | `KM-P1-T06, KM-P1-T07` | `KM-P1-T09` | **SoD:** `EnemyStats` آماده • **DoD:** متمایز از دامی | 5m | `Must` | `game-architecture-coding` | `✅ Done` |
| 9 | `KM-P1-T09` | ساخت فقط اسکریپت `WaveConfig.cs` (`ScriptableObject`) | `KM-P1-T08` | `KM-P1-T06, KM-P1-T08` | `KM-P1-T10` | **SoD:** `NPC_Basic` آماده • **DoD:** بدون خطا کامپایل | 5m | `Must` | `game-stats-balance` | `✅ Done` |
| 10 | `KM-P1-T10` | ساخت ۳ فایل داده `Wave_01`، `Wave_02` و `Wave_03` | `KM-P1-T09` | `KM-P1-T09` | `KM-P1-T11` | **SoD:** `WaveConfig` موجود • **DoD:** ۳ ویو مقداردهی شده | 5m | `Must` | `game-stats-balance` | `✅ Done` |
| 11 | `KM-P1-T11` | ساخت فقط `UpgradeCardData.cs` (`ScriptableObject`) | `KM-P1-T10` | `KM-P1-T01, KM-P1-T03` | `KM-P1-T12` | **SoD:** نگاشت رنگ قفل • **DoD:** بدون خطا کامپایل | 7m | `Must` | `game-stats-balance` | `✅ Done` |
| 12 | `KM-P1-T12` | ساخت ۵ فایل نمونه کارت با رنگ قوطی متناظر | `KM-P1-T11` | `KM-P1-T11` | `KM-P1-T13` | **SoD:** `UpgradeCardData` موجود • **DoD:** ۵ کارت ساخته شده | 7m | `Must` | `game-stats-balance` | `✅ Done` |
| 13 | `KM-P1-T13` | ساخت فقط Prefab سه‌بعدی `Pickup_MonsterCan_Classic` | `KM-P1-T12` | `KM-P1-T05` | `KM-P1-T14` | **SoD:** متریال کلاسیک آماده • **DoD:** Trigger و ظاهر واضح | 5m | `Must` | `game-assets-pipeline` | `✅ Done` |
| 14 | `KM-P1-T14` | ساخت فقط اسکریپت `PickupBobRotate.cs` | `KM-P1-T13` | `KM-P1-T13` | `KM-P1-T15` | **SoD:** Prefab قوطی آماده • **DoD:** چرخش و شناوری سالم | 5m | `Must` | `game-feel-juice` | `✅ Done` |
| 15 | `KM-P1-T15` | ساخت فقط اسکریپت `CurrencyWallet.cs` (`ClassicCans` + `Add` + `TrySpend` + `OnChanged`) | `KM-P1-T14` | `KM-P1-T03` | `KM-P1-T16` | **SoD:** پوشه Economy آماده • **DoD:** مستقل از UI | 5m | `Must` | `game-architecture-coding` | `🟡` |
| 16 | `KM-P1-T16` | ساخت فقط اسکریپت `LootDropper.cs` | `KM-P1-T15` | `KM-P1-T06, T13, T15` | `KM-P1-T17` | **SoD:** `Pickup` و `Wallet` آماده • **DoD:** مرگ دشمن قوطی می‌اندازد | 8m | `Must` | `game-architecture-coding` | `⬜` |
| 17 | `KM-P1-T17` | ساخت صحنه `UI_Sandbox.unity` + Canvas + Prefab `UpgradeCardView` | `KM-P1-T16` | `KM-P1-T03, T11` | `KM-P1-T18` | **SoD:** پوشه UI آماده • **DoD:** کارت تکی با جای عکس قوطی خوانا | 10m | `Must` | `game-level-ui-design` | `⬜` |
| 18 | `KM-P1-T18` | ساخت فقط اسکریپت `DraftPanelUI.cs` (۳ کارت + رویداد `OnCardSelected`) | `KM-P1-T17` | `KM-P1-T12, T17` | `KM-P1-T19` | **SoD:** ۵ کارت و Prefab آماده • **DoD:** کلیک نام کارت را لاگ می‌کند | 10m | `Must` | `game-level-ui-design` | `⬜` |
| 19 | `KM-P1-T19` | ساخت فقط اسکریپت `WaveSpawner.cs` | `KM-P1-T18` | `KM-P1-T08, T09, T10` | `KM-P1-T20` | **SoD:** `WaveConfig` آماده • **DoD:** یک ویو NPC روی صحنه ظاهر می‌شود | 10m | `Must` | `game-architecture-coding` | `⬜` |
| 20 | `KM-P1-T20` | افزودن حلقه ویو `1 → 2 → 3` + ایونت‌های `OnWaveCleared` / `OnAllWavesCleared` | `KM-P1-T19` | `KM-P1-T19` | `KM-P2-T01` | **SoD:** `WaveSpawner` آماده • **DoD:** هر ۳ ویو به ترتیب تمام می‌شوند *(مستقیم می‌رود به فاز ۲!)* | 8m | `Must` | `game-architecture-coding` | `⬜` |

---

## بخش دوم — ادامه (Track B): گانت‌چارت کامران — **فاز ۲** (**۱۴ میکروتسک — پیوسته پس از `KM-P1-T20`**)

> کارت‌های کامل (همراه `Guide`، `SoD`، `DoD` و **`Acceptance Criteria`**): [PHASE_2_TASKS.md](./PHASE_2_TASKS.md)  
> وقتی کامران `KM-P1-T20` را تمام کند، بدون هیچ وقفه‌ای مستقیم **`KM-P2-T01`** را شروع می‌کند.

### نمودار وابستگی خطی کامران فاز ۲ (`KM-P1-T20` → `KM-P2-T01` → `KM-P2-T14`)

```mermaid
flowchart TD
    K120["P1-T20<br/>Wave 1->3 Events"] --> K201["P2-T01<br/>Health+Flash on NPCs"]
    K201 --> K202["P2-T02<br/>EnemyUnit.cs"]
    K202 --> K203["P2-T03<br/>EnemyChaseAI.cs"]
    K203 --> K204["P2-T04<br/>EnemyMeleeAttack"]
    K204 --> K205["P2-T05<br/>Wire NPC_Basic"]
    K205 --> K206["P2-T06<br/>CanPickupCollector"]
    K206 --> K207["P2-T07<br/>Wallet Death Penalty"]
    K207 --> K208["P2-T08<br/>WaveSpawner -> OnDied"]
    K208 --> K209["P2-T09<br/>DraftCardSelector"]
    K209 --> K210["P2-T10<br/>DraftPanel Unique+Bonus"]
    K210 --> K211["P2-T11<br/>WaveDraftFlowController"]
    K211 --> K212["P2-T12<br/>WaveHudUI Prefab"]
    K212 --> K213["P2-T13<br/>SecondWind Banner"]
    K213 --> K214["P2-T14<br/>Track B E2E Test"]
    K214 --> S2["SYNC-P2"]
```

### جدول گانت‌چارت کامران (Track B — Phase 2)

| # | ID | میکروتسک (دقیقاً ۱ خروجی) | Prev | Depends On | Unlocks | DoD / AC (خلاصه) | تخمین | اولویت | اسکیل | وضعیت |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | `KM-P2-T01` | افزودن `HealthComponent` و `HitFlashFeedback` روی `TrainingDummy` و `NPC_Basic` | `KM-P1-T20` | `KM-P1-T07, T08, AM-P1-T18, T20b` | `KM-P2-T02` | **DoD:** روی هر ۲ Prefab ذخیره • **AC:** ضربه شمشیر HP کم و فلش می‌زند | 5m | `Must` | `game-architecture-coding` | `⬜` |
| 2 | `KM-P2-T02` | ساخت `EnemyUnit.cs` (اتصال `EnemyStats` به `HealthComponent` و `OnEnemyDied`) | `KM-P2-T01` | `KM-P1-T06, KM-P2-T01` | `KM-P2-T03` | **DoD:** متد `ApplyStats` • **AC:** پس از ۳ ضربه `20` می‌میرد و حذف می‌شود | 7m | `Must` | `game-architecture-coding` | `⬜` |
| 3 | `KM-P2-T03` | ساخت `EnemyChaseAI.cs` (تعقیب روی صفحه `XZ` تا `attackRange`) | `KM-P2-T02` | `KM-P2-T02` | `KM-P2-T04` | **DoD:** بدون کج شدن/فرو رفتن • **AC:** در `1.8m` متوقف می‌شود | 8m | `Must` | `game-architecture-coding` | `⬜` |
| 4 | `KM-P2-T04` | ساخت `EnemyMeleeAttack.cs` (تلگراف `0.35s` + ضربه به `IDamageable`) | `KM-P2-T03` | `AM-P1-T17, KM-P2-T03` | `KM-P2-T05` | **DoD:** اعداد از `EnemyStats` • **AC:** با دش در تلگراف دمیج نمی‌خورد | 8m | `Must` | `game-feel-juice` | `⬜` |
| 5 | `KM-P2-T05` | اتصال ۴ اسکریپت روی `NPC_Basic.prefab` (`Unit`, `Chase`, `Attack`, `LootDropper`) | `KM-P2-T04` | `KM-P1-T16, KM-P2-T02..T04` | `KM-P2-T06` | **DoD:** هیچ فیلد خالی نیست • **AC:** چرخه کامل دشمن تا دراپ قوطی | 5m | `Must` | `game-architecture-coding` | `⬜` |
| 6 | `KM-P2-T06` | ساخت `CanPickupCollector.cs` + Magnet کوتاه روی `Pickup_MonsterCan_Classic` | `KM-P2-T05` | `KM-P1-T13, T15` | `KM-P2-T07` | **DoD:** محافظ double-collect • **AC:** دقیقاً `+1` به کیف پول اضافه می‌شود | 7m | `Must` | `game-architecture-coding` | `⬜` |
| 7 | `KM-P2-T07` | افزودن `ApplyDeathPenalty(float fraction)` به `CurrencyWallet.cs` | `KM-P2-T06` | `KM-P1-T15, AM-P1-T01` | `KM-P2-T08` | **DoD:** هرگز منفی نمی‌شود • **AC:** `12` با `0.25` می‌شود `9` | 4m | `Must` | `game-stats-balance` | `⬜` |
| 8 | `KM-P2-T08` | اتصال مستقیم `WaveSpawner.cs` به `EnemyUnit.OnEnemyDied` و `playerTarget` | `KM-P2-T07` | `KM-P1-T20, KM-P2-T02, T05` | `KM-P2-T09` | **DoD:** حذف وابستگی به دکمه تست • **AC:** با مرگ ۳ دشمن `OnWaveCleared(1)` | 7m | `Must` | `game-architecture-coding` | `⬜` |
| 9 | `KM-P2-T09` | ساخت `DraftCardSelector.cs` (انتخاب ۳ کارت غیرتکراری با `Fisher-Yates`) | `KM-P2-T08` | `KM-P1-T12` | `KM-P2-T10` | **DoD:** مستقل از UI • **AC:** در ۱۰۰ تست هیچ کارت تکراری نمی‌آید | 5m | `Must` | `game-stats-balance` | `⬜` |
| 10 | `KM-P2-T10` | اتصال `DraftPanelUI.cs` به `DraftCardSelector` + بونوس `+5 Classic Cans` اسلات رزرو | `KM-P2-T09` | `KM-P1-T18, KM-P2-T09` | `KM-P2-T11` | **DoD:** برچسب واضح روی اسلات رزرو • **AC:** کلیک پنل را بسته و رویداد می‌دهد | 7m | `Must` | `game-level-ui-design` | `⬜` |
| 11 | `KM-P2-T11` | ساخت `WaveDraftFlowController.cs` (`W1→D1→W2→D2→W3→D3→Complete`) | `KM-P2-T10` | `KM-P2-T08, KM-P2-T10` | `KM-P2-T12` | **DoD:** `ResetFlow()` تمیز • **AC:** بدون انتخاب کارت ویو بعدی شروع نمی‌شود | 8m | `Must` | `game-architecture-coding` | `⬜` |
| 12 | `KM-P2-T12` | ساخت `WaveHudUI.cs` و Prefab HUD (`HP`, `Wave X/3`, `Cans`, `Opponent Wave`) | `KM-P2-T11` | `KM-P1-T17, AM-P1-T18, KM-P1-T15` | `KM-P2-T13` | **DoD:** سازگار با `720p` و `1080p` • **AC:** هر ۴ مقدار دقیق آپدیت می‌شوند | 10m | `Must` | `game-level-ui-design` | `⬜` |
| 13 | `KM-P2-T13` | افزودن بنر شمارش معکوس `Second Wind` (`Respawning in 3...`) به `WaveHudUI` | `KM-P2-T12` | `KM-P2-T12, AM-P2-T09` | `KM-P2-T14` | **DoD:** در حالت عادی مخفی • **AC:** عدد صحیح رو به بالا (`CeilToInt`) نمایش داده می‌شود | 5m | `Must` | `game-level-ui-design` | `⬜` |
| 14 | `KM-P2-T14` | تست کامل مستقل Track B (`Wave 1→2→3` + AI + دراپ + Draft + HUD) | `KM-P2-T13` | `KM-P2-T01..T13` | `SYNC-P2` | **DoD:** بدون Soft-Lock و `NullRef` • **AC:** رسیدن سالم به `OnAllWavesCompleted` | 10m | `Must` | `game-qa-playtest` | `⬜` |

---

## گیت‌های ادغام مشترک (`SYNC-P1` / `SYNC-P2`)

| ID | مالک | تسک | Depends On | Unlocks | DoD / AC (خلاصه) | تخمین | اسکیل | وضعیت |
|---|---|---|---|---|---|---|---|---|
| `SYNC-P1` | **امیرمهدی + کامران** | *(اختیاری اگر جدا خواستی)* ادغام سریع فاز ۱ پس از `KM-P1-T20` | `AM-P1-T01..T22b`, `KM-P1-T01..T20` | *(اختیاری)* | قابل ادغام مستقیم داخل `SYNC-P2` تا کار امیرمهدی متوقف نشود | 15m | `game-critical-review` | `⬜ Optional` |
| `SYNC-P2` | **امیرمهدی + کامران** | اتصال کامل Track A + Track B در `Main_Game.unity` + نقد `Keep / Fix / Cut` | `AM-P2-T01..T14`, `KM-P2-T01..T14` | `Phase 3 (Alpha)` | **AC:** دو بازیکن آنلاین همزمان ۳ ویو مستقل می‌زنند، قوطی/آپگرید می‌گیرند، `Second Wind` کار می‌کند و `Opponent: Wave X/3` زنده است | 25m | `game-critical-review` | `⬜ Locked` |

---

## نقشه فازهای ۳ تا ۶ (بازشدنی پس از `SYNC-P2`)

| فاز | عنوان | سهم امیرمهدی (Track A) | سهم کامران (Track B) | وضعیت |
|---|---|---|---|---|
| **Phase 3 (Alpha)** | Pre-Duel Shop + 1v1 PvP + Full Loop | سینک `Ready` دو بازیکن، تلپورت به `Center_PvP_Arena`، مبارزه زنده PvP، صفحه برنده و `Rematch` | UI شاپ قبل دوئل (خرید قوطی قرمز/آبی/نقره‌ای/طلایی/بنفش)، منوی شروع اصلی | `⬜ Locked` |
| **Phase 4 (Beta)** | Monster Assets, Viewmodel & Balance | مدل دست/شمشیر اول شخص، انیمیشن ضربه/دش، بالانس TTK PvP | مدل سه‌بعدی قوطی‌های مانستر، کارت‌ها، SFX/موسیقی، `CREDITS.md`، جدول بالانس | `⬜ Locked` |
| **Phase 5** | Abilities, Juice & UI/UX Polish | پیاده‌سازی ابیلیتی‌های خاص، Hitstop، لرزش دوربین | آموزش بدون متن، Signposting، افکت Pickup و پولیش UI | `⬜ Locked` |
| **Phase 6** | Online QA, Freeze & PC Build | Feature Freeze، تست ۲ PC واقعی روی اینترنت با Relay، بیلد نهایی Windows | چک‌لیست QA کور (P0–P3)، بالانس نهایی و پکیج ارائه | `⬜ Locked` |

---

## تاریخچه تصمیمات و گیت‌های فاز (Phase Gate Log)

| تاریخ | گیت / تسک | تصمیم (`Keep / Fix / Cut`) | یادداشت |
|---|---|---|---|
| `2026-12-23` | تصحیح بیس گیم (`GDD v2.0`) | `Fix` | مشخصات واقعی ثبت شد: 3D FPS، PC، آنلاین رایگان (NGO + Relay)، ۲ آرنای مجزا، قوطی کلاسیک=ارز، قوطی رنگی=کارت/شاپ. |
| `2026-12-23` | ریز کردن فاز ۱ (`Atomic Split`) | `Fix` | فاز ۱ از ۱۰+۱۰ تسک بزرگ به **۲۲ میکروتسک برای امیرمهدی + ۲۰ میکروتسک برای کامران** (هر تسک دقیقاً ۱ خروجی، ۳–۱۰ دقیقه) شکسته شد. |
| `2026-12-23` | `AM-P1-T01` (Death Rule) | `Keep` | گزینه `Second Wind` تأیید و در `GDD.md` قفل شد (`3s` / `50% HP` / `2s` ضدضربه / `25%` جریمه قوطی کلاسیک). |
| `2026-12-23` | `AM-P1-T02` (Track A Folders) | `Keep` | پوشه‌های Track A و `Core` در `Assets/_Project/` ساخته و تأیید شدند. |
| `2026-12-23` | `AM-P1-T03` (Input System) | `Keep` | `com.unity.inputsystem` (`1.19.0`) و `activeInputHandler: 1` بررسی و تأیید شدند (بدون ارور). |
| `2026-12-23` | `AM-P1-T04` (NGO) | `Keep` | `com.unity.netcode.gameobjects` نسخه `2.13.3` نصب و در `manifest.json` تأیید شد. |
| `2026-12-23` | `AM-P1-T05` (Multiplayer Services) | `Keep` | `com.unity.services.multiplayer` نسخه `2.2.4` نصب و در `manifest.json` تأیید شد. |
| `2026-12-23` | `AM-P1-T06` (UGS / Relay Link) | `Keep` | `cloudProjectId` (`7aec7e1a-0c78-42ca-b744-986b80a1a5ff`) و `organizationId` در `ProjectSettings.asset` تأیید شدند؛ روشن بودن Relay در داشبورد طبق تأیید کاربر ثبت شد. |
| `2026-12-23` | `AM-P1-T07` (PlayerInputActions) | `Keep` | فایل `Assets/_Project/PlayerInputActions.inputactions` با ۵ اکشن (`Move`, `Look`, `Attack`, `Dash=LeftShift`, `Pause=Escape`) ساخته و تأیید شد. |
| `2026-12-23` | `AM-P1-T08` (PlayerStats) | `Keep` | `PlayerStats.cs` ساخته شد و `DefaultKnightStats` در `Assets/_Project/Prefabs/Player/` تأیید شد. |
| `2026-12-24` | `AM-P1-T09` (Arena_Combat + Floor) | `Keep` | صحنه `Arena_Combat.unity` با `Arena_A` (`20m × 20m`) ساخته و تأیید شد. |
| `2026-12-24` | `AM-P1-T10` (Arena A/B Walls & Spawns) | `Keep` | `Arena_A` (`-40,0,0`) و `Arena_B` (`+40,0,0`) با ۴ دیوار بسته و `SpawnPoint_P1`/`P2` تأیید شدند. |
| `2026-12-24` | `AM-P1-T11` (Center_PvP_Arena) | `Keep` | `Center_PvP_Arena` (`0,0,0`، `24m × 24m`) با `PvP_Spawn_P1` و `PvP_Spawn_P2` روبه‌روی هم تأیید شد. |
| `2026-12-24` | `AM-P1-T12` (Knight_FP Root) | `Keep` | `Knight_FP.prefab` با `CharacterController`، `NetworkObject` و `BodyVisual` بدون Collider تأیید شد. |
| `2026-12-24` | `AM-P1-T13` (FP Camera + Sword) | `Keep` | `CameraPivot`، `PlayerCamera` (`FOV=70`) و `SwordPivot`/`SwordVisual` بدون Collider تأیید شدند. |
| `2026-12-24` | `AM-P1-T14` (CursorController) | `Keep` | `CursorController.cs` ساخته، روی `Knight_FP.prefab` وصل و تست شد. |
| `2026-12-24` | `AM-P1-T15` (FirstPersonLook) | `Keep` | `FirstPersonLook.cs` ساخته، روی `Knight_FP.prefab` وصل و تست شد. |
| `2026-12-24` | `AM-P1-T16` (FirstPersonMotor) | `Keep` | `FirstPersonMotor.cs` ساخته، روی `Knight_FP.prefab` وصل و حرکت در `Arena_A` تأیید شد. |
| `2026-12-24` | `AM-P1-T17` (IDamageable) | `Keep` | اینترفیس مشترک `MonsterKnight.Core.IDamageable` بدون ارور کامپایل شد. |
| `2026-12-24` | `AM-P1-T18` (HealthComponent) | `Keep` | `HealthComponent.cs` ساخته و روی `Knight_FP.prefab` (`Max Hp = 100`) تأیید شد. |
| `2026-12-24` | `AM-P1-T19` (MeleeAttack) | `Keep` | `MeleeAttack.cs` ساخته، روی `Knight_FP.prefab` وصل و کاهش `CurrentHp` روی `Cube` تأیید شد. |
| `2026-12-24` | `AM-P1-T20a` (SwordSwingFeedback) | `Keep` | `SwordSwingFeedback.cs` ساخته و روی `Knight_FP.prefab` تأیید شد. |
| `2026-12-24` | `AM-P1-T20b` (HitFlashFeedback) | `Keep` | `HitFlashFeedback.cs` (`MaterialPropertyBlock` + URP `_BaseColor`) روی `Cube` تست و تأیید شد. |
| `2026-12-25` | `AM-P1-T21` (RelayHostJoin) | `Keep` | `RelayHostJoin.cs` (Multiplayer Services `2.2.4` + `WithRelayNetwork`) بدون ارور کامپایل شد. |
| `2026-12-25` | `AM-P1-T22a` (NetworkKnightOwner) | `Keep` | `NetworkKnightOwner.cs` ساخته، `HealthComponent` با Apply All روی `Knight_FP.prefab` ذخیره و `NetworkTransform` (`Owner`) وصل شد. |
| `2026-12-25` | `AM-P1-T22b` (Relay UI + 2P Test) | `Keep` | **پایان کامل Phase 1 شاخه امیرمهدی (`Track A`):** `NetworkTestUI.cs`، `NetworkManager` و اتصال ۲ بازیکن آنلاین روی `Arena_A`/`Arena_B` تأیید شدند. |
| `2026-12-24` | `KM-P1-T01` (Can Color Map) | `Keep` | نگاشت ۶ رنگ تکی در `GDD.md` قفل شد: Classic Green (ارز)، Red (HP)، Blue (Attack Speed)، Silver (Movement Speed)، Gold (Attack Damage)، Purple (Special Ability). |
| `2026-12-24` | `KM-P1-T02` (Initial Balance) | `Keep` | اعداد پایه کارت‌های Draft و قیمت/اثر آیتم‌های شاپ در بخش‌های `3.C`، `3.D` و `3.E` فایل `GDD.md` ثبت شدند. |
| `2026-12-24` | `KM-P1-T03` (Track B Folders) | `Keep` | پوشه‌های Track B در `Assets/_Project/` ساخته و در Unity 6 تأیید شدند. |
| `2026-12-24` | `KM-P1-T04` (Style Bible & Credits) | `Keep` | `docs/STYLE_BIBLE.md` با پالت ۱۰ رنگ و `CREDITS.md` ساخته و تأیید شدند. |
| `2026-12-24` | `KM-P1-T05` (Greybox Materials) | `Keep` | ۹ متریال URP Lit در `Assets/_Project/Materials/` مطابق `STYLE_BIBLE.md` ساخته و تأیید شدند. |
| `2026-12-24` | `KM-P1-T06` (EnemyStats SO) | `Keep` | `EnemyStats.cs` و فایل `EnemyStats_Basic.asset` ساخته و تأیید شدند. |
| `2026-12-24` | `KM-P1-T07` (TrainingDummy Prefab) | `Keep` | لایه `Enemy` و `TrainingDummy.prefab` ساخته و تأیید شدند. |
| `2026-12-24` | `KM-P1-T08` (NPC_Basic Prefab) | `Keep` | `NPC_Basic.prefab` با `Visor` رو به `+Z` و لایه `Enemy` تأیید شد. |
| `2026-12-24` | `KM-P1-T09` (WaveConfig SO) | `Keep` | `WaveConfig.cs` بدون خطا کامپایل و تأیید شد. |
| `2026-12-24` | `KM-P1-T10` (3 Wave Assets) | `Keep` | `Wave_01 (3)`، `Wave_02 (5)` و `Wave_03 (7)` ساخته و تأیید شدند. |
| `2026-12-24` | `KM-P1-T11` (UpgradeCardData SO) | `Keep` | `UpgradeCardData.cs` با `UpgradeStatType` و `MonsterCanColor` تأیید شد. |
| `2026-12-24` | `KM-P1-T12` (5 Upgrade Card Assets) | `Keep` | ۵ کارت نمونه در `Assets/_Project/Data/Upgrades/` تأیید شدند. |
| `2026-12-24` | `KM-P1-T13` (Can Pickup Prefab) | `Keep` | `Pickup_MonsterCan_Classic.prefab` با `SphereCollider (Is Trigger)` تأیید شد. |
| `2026-12-24` | `KM-P1-T14` (PickupBobRotate) | `Keep` | `PickupBobRotate.cs` روی `Visual` قوطی کلاسیک تست و تأیید شد. |
| `2026-12-25` | `Phase 2 Expansion` (AM + KM) | `Keep` | **۲۸ میکروتسک فاز ۲** (`14` برای امیرمهدی `AM-P2-T01..T14` + `14` برای کامران `KM-P2-T01..T14` پیوسته بعد از `KM-P1-T20`) همراه با `Guide`، `SoD`، `DoD` و `Acceptance Criteria` در `docs/PHASE_2_TASKS.md` و `docs/PLAN_GANTT.md` اضافه شدند. `CURRENT_TASK_AMIRMAHDI` روی `AM-P2-T01` قرار گرفت و `CURRENT_TASK_KAMRAN` (`KM-P1-T15`) دست‌نخورده ماند. |
| `2026-12-25` | `AM-P2-T01` (RuntimePlayerStats) | `Keep` | `RuntimePlayerStats.cs` ساخته و روی `Knight_FP.prefab` با `DefaultKnightStats` تأیید شد؛ ایده ابیلیتی‌های خاص (`Burn`) در `GDD.md` بخش `3.F` ثبت شد. |
| `2026-12-25` | `AM-P2-T02` (Motor & Melee Runtime Stats) | `Keep` | `FirstPersonMotor` و `MeleeAttack` به `RuntimePlayerStats` (با Fallback به `stats`) متصل و تأیید شدند. |
| `2026-12-25` | `AM-P2-T03` (PlayerHealthSync) | `Keep` | `IncreaseMaxHp` به `HealthComponent` اضافه شد و `PlayerHealthSync.cs` روی `Knight_FP.prefab` تأیید شد. |
| `2026-12-25` | `AM-P2-T04` (PlayerUpgradeReceiver) | `Keep` | `PlayerUpgradeReceiver.cs` متصل به `UpgradeCardData` کامران روی `Knight_FP.prefab` تأیید شد. |
| `2026-12-25` | `AM-P2-T05` (Real Cards Test) | `Keep` | اعمال واقعی کارت‌های `Assets/_Project/Data/Upgrades/` روی `Knight_FP` بدون دستکاری `DefaultKnightStats` تأیید شد. |
| `2026-12-25` | `AM-P2-T06` (PlayerDash Script) | `Keep` | `PlayerDash.cs` (`Left Shift`, `Input Buffer`, `CharacterController.Move`) بدون ارور کامپایل شد. |
| `2026-12-25` | `AM-P2-T07` (PlayerDash Prefab & NGO) | `Keep` | `PlayerDash` روی `Knight_FP.prefab` وصل و با `NetworkKnightOwner` تست شد. |
| `2026-12-25` | `AM-P2-T08` (HealthComponent I-Frames) | `Keep` | `SetInvulnerable(float)` و `IsInvulnerable` به `HealthComponent.cs` اضافه و تأیید شد. |
| `2026-12-25` | `AM-P2-T09` (SecondWindRespawn + Pushback) | `Keep` | `RestoreToFraction` و `SecondWindRespawn.cs` (با موج پوش‌بک شعاعی ایمن نسبت به دیوار) بدون ارور کامپایل شدند. |
| `2026-12-25` | `AM-P2-T10` (SecondWind In-Place Test) | `Keep` | `teleportToSpawn = false` قفل شد (زنده شدن در همان محل + پوش‌بک شعاعی + `50% HP` + `2s` ضدضربه) و روی `Knight_FP.prefab` تأیید شد. |
| `2026-12-25` | `AM-P2-T11` (Center_PvP_Arena Cleanup) | `Keep` | نام‌گذاری `Floor_PvP`، `PvP_Spawn_P1` و `PvP_Spawn_P2` تأیید شد. |
| `2026-12-25` | `AM-P2-T12` (PlayerMatchProgress) | `Keep` | `PlayerMatchProgress.cs` ساخته و روی `Knight_FP.prefab` تأیید شد. |
| `2026-12-25` | `AM-P2-T13` (ArenaSpawnRig x4) | `Keep` | `ArenaSpawnRig.cs` و ۴ نقطه `EnemySpawn_01..04` روی `Arena_A` و `Arena_B` تأیید شدند. |
