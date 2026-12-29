# گانت‌چارت خطی دوتیمی پروژه `MonsterKnight` (3D FPS — Online 2P)

این فایل **تنها منبع حقیقت (Single Source of Truth)** برای ترتیب اجرای تسک‌ها، وابستگی‌ها و تقسیم کار بین **امیرمهدی** و **کامران** است.
- سند طراحی بازی (v2.0): [GDD.md](./GDD.md)
- راهنمای سبک بصری: [STYLE_BIBLE.md](./STYLE_BIBLE.md)
- قالب استاندارد کارت تسک: [TASK_TEMPLATE.md](./TASK_TEMPLATE.md)
- کارت‌های کامل فاز ۲ (همراه `Guide + SoD + DoD + AC`): [PHASE_2_TASKS.md](./PHASE_2_TASKS.md)
- کارت‌های کامل فاز ۳ (Alpha — همراه `Guide + SoD + DoD + AC`): [PHASE_3_TASKS.md](./PHASE_3_TASKS.md)
- کارت‌های کامل فاز ۴ (Beta — است‌های آماده، VFX، صدا، بالانس + `Guide + SoD + DoD + AC`): [PHASE_4_TASKS.md](./PHASE_4_TASKS.md)
- کارت‌های کامل فاز ۵ (ابیلیتی‌های خاص `GDD 3.F`، آموزش بدون متن، Juice و پولیش): [PHASE_5_TASKS.md](./PHASE_5_TASKS.md)
- قانون اجرای تک‌به‌تک: [AGENTS.md](../AGENTS.md)
- مشخصات قفل‌شده: **Unity 6 (`6000.5.2f1`)** | **PC (Windows)** | **3D First-Person** | **Online 2P رایگان (NGO + Unity Relay Join Code)** | **۲ آرنای مجزا → شاپ → دوئل 1v1 PvP مرکزی**
- **قاعده میکرو بودن (Atomic):** هر تسک دقیقاً **۱ خروجی مشخص** (۱ تصمیم / ۱ پکیج / ۱ اسکریپت / ۱ Prefab / ۱ تنظیم) است و معمولاً **۳ تا ۱۰ دقیقه** طول می‌کشد.

---

## نشانگر تسک‌های فعال (Active Task Pointers)

| مالک | تسک فعال فعلی | وضعیت |
|---|---|---|
<<<<<<< HEAD
| **امیرمهدی (Track A — FPS Controller / Combat / Online NGO+Relay / PvP)** | `CURRENT_TASK_AMIRMAHDI: SYNC-P4/P5 (Main_Game.unity & Final Build)` | `🟡 Ready to Integrate` *(فاز ۴ و ۵ Track A تمام ✅!)* |
| **کامران (Track B — Waves / 3D NPCs / Monster Cans / Draft Cards / Shop UI)** | `CURRENT_TASK_KAMRAN: NONE (Phase 4 Track B Complete ✅)` | `✅ ۱۸/۱۸ فاز ۴ تمام (منتظر Track A و SYNC-P3/SYNC-P4)` |
| **گیت ادغام فاز ۱ (Integration Gate)** | `SYNC-P1` | `✅ Merged in SYNC-P2` |
| **گیت ادغام فاز ۲ (Integration Gate)** | `SYNC-P2` | `🟡 Ready to Sync (AM & KM هر دو فاز ۲ را تمام کردند!)` |
| **گیت ادغام فاز ۳ (Alpha Complete Gate)** | `SYNC-P3` | `🟡 Waiting AM-P3-T20 (شاخه کامران ۲۲/۲۲ آماده است ✅)` |
| **گیت ادغام فاز ۴ (Beta Complete Gate)** | `SYNC-P4` | `🟡 Ready to Sync (AM 18/18 ✅ & KM 18/18 ✅ — آماده ساخت Main_Game.unity!)` |
=======
| **امیرمهدی (Track A — FPS Controller / Combat / Online NGO+Relay / PvP)** | `CURRENT_TASK_AMIRMAHDI: AM-P4-T18` | `🟡 Waiting Approval (Pre-Gate)` *(آخرین تسک فاز ۴ Track A!)* |
| **کامران (Track B — Waves / 3D NPCs / Monster Cans / Draft Cards / Shop UI)** | `CURRENT_TASK_KAMRAN: SYNC-P5` | `✅ Track B فاز ۵ کامل (۱۴/۱۴ ✅ — آماده SYNC-P5 پس از AM-P5)` |
| **گیت ادغام فاز ۱ (Integration Gate)** | `SYNC-P1` | `✅ Merged in SYNC-P2` |
| **گیت ادغام فاز ۲ (Integration Gate)** | `SYNC-P2` | `🟡 Ready to Sync (AM & KM هر دو فاز ۲ را تمام کردند!)` |
| **گیت ادغام فاز ۳ (Alpha Complete Gate)** | `SYNC-P3` | `🟡 Waiting AM-P3-T20 (شاخه کامران ۲۲/۲۲ آماده است ✅)` |
| **گیت ادغام فاز ۴ (Beta Complete Gate)** | `SYNC-P4` | `🟡 Waiting AM-P4 (شاخه کامران ۱۸/۱۸ آماده است ✅)` |
| **گیت ادغام فاز ۵ (Phase 5 Complete Gate)** | `SYNC-P5` | `🟡 Waiting AM-P5 (شاخه کامران ۱۴/۱۴ آماده است ✅)` |
>>>>>>> 55fc1c675499d947c95b4ba96a063fe255ee8c28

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
    P1["Phase 1<br/>3D FPS Core + NGO Relay<br/>24 AM ✅ | 20 KM ✅"] --> P2["Phase 2<br/>Upgrades, Dash, SecondWind, Waves & HUD<br/>14 AM ✅ | 14 KM ✅ | SYNC-P2 🟡"]
    P2 --> P3["Phase 3 (Alpha)<br/>Pre-Duel Shop + 1v1 PvP + Rematch"]
    P3 --> P4["Phase 4 (Beta)<br/>3D Assets, VFX, Audio & Balance<br/>18 AM + 18 KM + SYNC-P4"]
    P4 --> P5["Phase 5<br/>Abilities, Juice & Polish<br/>14 KM ✅"]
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

## بخش اول — ادامه (Track A): گانت‌چارت امیرمهدی — **فاز ۲** (**۱۴ میکروتسک — ✅ تکمیل**)

> کارت‌های کامل (همراه `Guide`، `SoD`، `DoD` و **`Acceptance Criteria`**): [PHASE_2_TASKS.md](./PHASE_2_TASKS.md)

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
| 14 | `AM-P2-T14` | ساخت `PlayerUiFocusBridge.cs` + خودآزمایی کامل Track A فاز ۲ | `AM-P2-T13` | `AM-P1-T14, AM-P2-T04..T13` | `SYNC-P2` | **DoD:** بدون Error • **AC:** `EnterUiMode()` موس را آزاد و حمله را قفل می‌کند | 8m | `Must` | `game-qa-playtest` | `✅ Done` |

---

## بخش اول — ادامه (Track A): گانت‌چارت امیرمهدی — **فاز ۳ (Alpha)** (**۲۰ میکروتسک — در حال اجرا**)

> کارت‌های کامل (همراه `Guide`، `SoD`، `DoD` و **`Acceptance Criteria`**): [PHASE_3_TASKS.md](./PHASE_3_TASKS.md)  
> بلوک A1 (`T01..T09`) تکمیل شده ✅ و کامران هم فاز ۲ را تمام کرده و روی `KM-P3-T05` است.

### نمودار وابستگی خطی امیرمهدی فاز ۳ (`AM-P3-T01` → `AM-P3-T20`)

```mermaid
flowchart TD
    A301["T01<br/>MatchPhase"] --> A302["T02<br/>NetMatchMgr"]
    A302 --> A303["T03<br/>PvPTeleport"]
    A303 --> A304["T04<br/>3-2-1 Countdown"]
    A304 --> A305["T05<br/>NetPlayerHP"]
    A305 --> A306["T06<br/>NetStatsSync"]
    A306 --> A307["T07<br/>NetPvPCombat"]
    A307 --> A308["T08<br/>DuelEndHandler"]
    A308 --> A309["T09<br/>RematchCtrl"]
    A309 --> A310["T10<br/>Block Input"]
    A310 --> A311["T11<br/>3-Hit Combo"]
    A311 --> A312["T12<br/>3-Arc Swing"]
    A312 --> A313["T13<br/>Block/Parry"]
    A313 --> A314["T14<br/>Wire Net Parry"]
    A314 --> A315["T15<br/>Knockback"]
    A315 --> A316["T16<br/>Shake+Hitstop"]
    A316 --> A317["T17<br/>RemoteVisualSync"]
    A317 --> A318["T18<br/>P1/P2 Colors"]
    A318 --> A319["T19<br/>Warmup Dummy"]
    A319 --> A320["T20<br/>2P Online PvP Test"]
    A320 --> S3["SYNC-P3"]
```

### جدول گانت‌چارت امیرمهدی (Track A — Phase 3)

| # | ID | میکروتسک (دقیقاً ۱ خروجی) | Prev | Depends On | Unlocks | DoD / AC (خلاصه) | تخمین | اولویت | اسکیل | وضعیت |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | `AM-P3-T01` | ساخت `MatchPhase.cs` (۷ فاز صریح مچ) | `AM-P2-T14` | `AM-P1-T02` | `AM-P3-T02` | **DoD:** بدون ارور کامپایل • **AC:** قابل استفاده در تمام ماژول‌ها | 3m | `Must` | `game-architecture-coding` | `✅ Done` |
| 2 | `AM-P3-T02` | ساخت `NetworkMatchManager.cs` (`CurrentPhase`, `WinnerClientId`, چک Ready ۲ نفره) | `AM-P3-T01` | `AM-P3-T01, AM-P2-T12` | `AM-P3-T03` | **DoD:** سرور-محور • **AC:** با Ready هر دو بازیکن → `DuelCountdown` | 10m | `Must` | `game-architecture-coding` | `✅ Done` |
| 3 | `AM-P3-T03` | ساخت `PvPTeleportController.cs` (تلپورت P1/P2 به `Center_PvP_Arena` + HP پر) | `AM-P3-T02` | `AM-P2-T11, AM-P3-T02` | `AM-P3-T04` | **DoD:** `SecondWind` خاموش در PvP • **AC:** فاصله `16m` روبه‌روی هم | 8m | `Must` | `game-architecture-coding` | `✅ Done` |
| 4 | `AM-P3-T04` | ساخت `PvPDuelCountdown.cs` (فریز و شمارش `3-2-1-FIGHT!`) | `AM-P3-T03` | `AM-P3-T02, T03` | `AM-P3-T05` | **DoD:** تایمر `SerializeField` • **AC:** تا صفر قفل حرکت/حمله | 7m | `Must` | `game-feel-juice` | `✅ Done` |
| 5 | `AM-P3-T05` | ساخت `NetworkPlayerHealth.cs` (سینک زنده `CurrentHp`/`MaxHp`) | `AM-P3-T04` | `AM-P1-T18, T22a` | `AM-P3-T06` | **DoD:** روی `Knight_FP.prefab` • **AC:** کاهش HP روی سرور سمت کلاینت دیده می‌شود | 8m | `Must` | `game-architecture-coding` | `✅ Done` |
| 6 | `AM-P3-T06` | ساخت `NetworkPlayerStatsSync.cs` (سینک و Clamp استت‌های آپگریدشده) | `AM-P3-T05` | `AM-P2-T01, AM-P3-T05` | `AM-P3-T07` | **DoD:** روی `Knight_FP.prefab` • **AC:** سرور دمیج آپگریدشده واقعی می‌گیرد | 8m | `Must` | `game-architecture-coding` | `✅ Done` |
| 7 | `AM-P3-T07` | ساخت `NetworkPvPCombat.cs` (ثبت ضربه سروری در `MatchPhase.PvP`) | `AM-P3-T06` | `AM-P1-T19, AM-P3-T02..T06` | `AM-P3-T08` | **DoD:** بدون دوبار دمیج • **AC:** سرور برخورد و فاصله را تأیید و HP کم می‌کند | 10m | `Must` | `game-architecture-coding` | `✅ Done` |
| 8 | `AM-P3-T08` | ساخت `NetworkDuelEndHandler.cs` (برنده/باخت/مساوی + آزاد کردن موس) | `AM-P3-T07` | `AM-P3-T02, T05, AM-P2-T14` | `AM-P3-T09` | **DoD:** حالت `Draw` هندل شده • **AC:** مرگ بازیکن → `MatchOver` | 7m | `Must` | `game-architecture-coding` | `✅ Done` |
| 9 | `AM-P3-T09` | ساخت `NetworkRematchController.cs` (ریست کامل + بازگشت به `Arena_A`/`B`) | `AM-P3-T08` | `AM-P2-T01, T04, T12, AM-P3-T03, T08` | `AM-P3-T10` | **DoD:** ریست کامل تمام Stateها • **AC:** ۳× Rematch پشت‌سرهم سالم | 8m | `Must` | `game-qa-playtest` | `✅ Done` |
| 10 | `AM-P3-T10` | افزودن اکشن `Block` (`Right Click`) به `PlayerInputActions` | `AM-P3-T09` | `AM-P1-T07` | `AM-P3-T11` | **DoD:** ۶ اکشن بدون تداخل • **AC:** GUID یکتا ذخیره شده | 3m | `Must` | `game-architecture-coding` | `✅ Done` |
| 11 | `AM-P3-T11` | ساخت `MeleeComboState.cs` (کامبوی ۳ ضربه‌ای `1.0x → 1.0x → 1.4x`) | `AM-P3-T10` | `AM-P1-T19` | `AM-P3-T12` | **DoD:** ضریب‌ها در Inspector • **AC:** دمیج `20 → 20 → 28` | 8m | `Must` | `game-feel-juice` | `✅ Done` |
| 12 | `AM-P3-T12` | ارتقای `SwordSwingFeedback.cs` به ۳ قوس متمایز کامبو | `AM-P3-T11` | `AM-P1-T20a, AM-P3-T11` | `AM-P3-T13` | **DoD:** بازگشت دقیق به استراحت • **AC:** ۳ انیمیشن متفاوت دیده می‌شود | 7m | `Must` | `game-feel-juice` | `✅ Done` |
| 13 | `AM-P3-T13` | ساخت `PlayerBlockParry.cs` (`Block -75%` و `Parry 0.22s = 0% + Stagger`) | `AM-P3-T12` | `AM-P3-T10, AM-P2-T08` | `AM-P3-T14` | **DoD:** اعداد `SerializeField` • **AC:** هوک `Deflect` فایربال آماده | 10m | `Must` | `game-feel-juice` | `✅ Done` |
| 14 | `AM-P3-T14` | اتصال `PlayerBlockParry` به `NetworkPvPCombat`, `SwordPivot` و `NetworkKnightOwner` | `AM-P3-T13` | `AM-P3-T07, T13` | `AM-P3-T15` | **DoD:** سینک `IsBlocking` روی سرور • **AC:** Parry حریف را `0.6s` متوقف می‌کند | 8m | `Must` | `game-architecture-coding` | `✅ Done` |
| 15 | `AM-P3-T15` | ساخت `MeleeKnockback.cs` (پس زدن ایمن با چک دیوار روی ضربه و Heavy) | `AM-P3-T14` | `AM-P1-T19, AM-P3-T11` | `AM-P3-T16` | **DoD:** بیرون رفتن از دیوار غیرممکن • **AC:** ضربه Heavy `~2x` پس می‌زند | 6m | `Must` | `game-feel-juice` | `✅ Done` |
| 16 | `AM-P3-T16` | ساخت `ImpactCameraJuice.cs` (لرزش میکرو + `Weapon Hitstop 35ms` محلی) | `AM-P3-T15` | `AM-P3-T11, T13` | `AM-P3-T17` | **DoD:** بدون `Time.timeScale = 0`! • **AC:** ضربه Heavy/Parry حس سنگین دارد | 7m | `Must` | `game-feel-juice` | `✅ Done` |
| 17 | `AM-P3-T17` | ساخت `NetworkRemoteVisualSync.cs` (فلش آسیب / گارد / فلش طلایی Parry) | `AM-P3-T16` | `AM-P1-T20b, AM-P3-T07, T14` | `AM-P3-T18` | **DoD:** با `ClientRpc` سبک • **AC:** Parry برای مهاجم طلایی فلش می‌زند | 6m | `Must` | `game-feel-juice` | `✅ Done` |
| 18 | `AM-P3-T18` | ساخت `PlayerColorIdentity.cs` (`P1` سبز `#44FF1A` vs `P2` آبی `#00B4FF`) | `AM-P3-T17` | `KM-P1-T05, AM-P1-T22a` | `AM-P3-T19` | **DoD:** از متریال‌های `STYLE_BIBLE` • **AC:** تفکیک فوری در PvP | 4m | `Must` | `game-level-ui-design` | `✅ Done` |
| 19 | `AM-P3-T19` | ساخت `WaitingRoomDummy.cs` (دامی تمرینی نامیرا در زمان `WaitingForOpponent`) | `AM-P3-T18` | `AM-P1-T18, AM-P3-T02, KM-P1-T07` | `AM-P3-T20` | **DoD:** در `Waves`/`PvP` مخفی • **AC:** هنگام انتظار کامبو تمرین می‌شود | 5m | `Should` | `game-level-ui-design` | `✅ Done` |
| 20 | `AM-P3-T20` | تست نهایی آنلاین ۲ نفره فاز ۳ (`Track A`: Combo + Parry + PvP + `3× Rematch`) | `AM-P3-T19` | `AM-P3-T01..T19` | `SYNC-P3` | **DoD:** بدون `P0`/`P1` • **AC:** Editor + Build دوئل کامل آنلاین می‌زنند | 15m | `Must` | `game-qa-playtest` | `⏭️ Deferred` |

---

## بخش اول — ادامه (Track A): گانت‌چارت امیرمهدی — **فاز ۴ (Beta — است‌های 3D، VFX، صدا و بالانس)** (**۱۸ میکروتسک**)

> کارت‌های کامل (همراه **لینک مستقیم است‌های رایگان تأییدشده**، `Guide`، `SoD`، `DoD` و **`Acceptance Criteria`**): [PHASE_4_TASKS.md](./PHASE_4_TASKS.md)  
> *یادداشت:* قبل از شروع `AM-P4-T01`، ابتدا `AM-P3-T20` و `SYNC-P3` بسته می‌شوند تا پایه‌ی Alpha ۱۰۰٪ تثبیت باشد.

### نمودار وابستگی خطی امیرمهدی فاز ۴ (`AM-P4-T01` → `AM-P4-T18`)

```mermaid
flowchart TD
    S3["SYNC-P3"] --> A401["T01<br/>KayKit Adv"]
    A401 --> A402["T02<br/>Knight 3D"]
    A402 --> A403["T03<br/>Sword 3D"]
    A403 --> A404["T04<br/>FP Shield"]
    A404 --> A405["T05<br/>PvP Arena Art"]
    A405 --> A406["T06<br/>Arena A/B Art"]
    A406 --> A407["T07<br/>URP Volume"]
    A407 --> A408["T08<br/>VFX+SFX Packs"]
    A408 --> A409["T09<br/>Sword Trail+Glow"]
    A409 --> A410["T10<br/>CombatVfxSpawner"]
    A410 --> A411["T11<br/>CombatSfxPlayer"]
    A411 --> A412["T12<br/>FootstepSfx"]
    A412 --> A413["T13<br/>AudioMixer"]
    A413 --> A414["T14<br/>SecondWind VFX"]
    A414 --> A415["T15<br/>BALANCE_TABLE"]
    A415 --> A416["T16<br/>Tune Assets"]
    A416 --> A417["T17<br/>Perf Check"]
    A417 --> A418["T18<br/>Beta 2P Test"]
    A418 --> S4["SYNC-P4"]
```

### جدول گانت‌چارت امیرمهدی (Track A — Phase 4)

| # | ID | میکروتسک (دقیقاً ۱ خروجی) | Prev | Depends On | Unlocks | DoD / AC (خلاصه) | تخمین | اولویت | اسکیل | وضعیت |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | `AM-P4-T01` | ایمپورت `KayKit Adventurers` (`CC0`) + `Human Melee Anims` + `CREDITS.md` | `SYNC-P3` | `SYNC-P3` | `AM-P4-T02` | **DoD:** بدون ارور/متریال صورتی • **AC:** مقیاس `~1.8–2.0m` | 8m | `Must` | `game-assets-pipeline` | `✅ Done` |
| 2 | `AM-P4-T02` | جایگزینی `BodyVisual` در `Knight_FP.prefab` با مدل شوالیه ۳D | `AM-P4-T01` | `AM-P4-T01, AM-P3-T17, T18` | `AM-P4-T03` | **DoD:** بدون Collider اضافه • **AC:** رنگ P1/P2 و فلش Parry سالم | 8m | `Must` | `game-assets-pipeline` | `✅ Done` |
| 3 | `AM-P4-T03` | جایگزینی `SwordVisual` مکعبی با شمشیر ۳D در `SwordPivot` | `AM-P4-T02` | `AM-P4-T01, AM-P3-T12, T14` | `AM-P4-T04` | **DoD:** بدون Clip با دوربین • **AC:** ۳ قوس کامبو و گارد خوانا | 7m | `Must` | `game-feel-juice` | `✅ Done` |
| 4 | `AM-P4-T04` | ساخت `ShieldGuardVisual.cs` + سپر اول شخص هماهنگ با `Block/Parry` | `AM-P4-T03` | `AM-P4-T01, AM-P3-T13` | `AM-P4-T05` | **DoD:** دید کراس‌هیر باز • **AC:** راست‌کلیک سپر را نرم بالا می‌آورد | 8m | `Should` | `game-feel-juice` | `✅ Done` |
| 5 | `AM-P4-T05` | دکور `Center_PvP_Arena` با `Modular Arenas` (Loafbrr — URP رایگان) | `AM-P4-T04` | `AM-P4-T01, AM-P2-T11` | `AM-P4-T06` | **DoD:** خط دید مرکزی `16m` باز • **AC:** حس میدان دوئل حرفه‌ای | 10m | `Must` | `game-level-ui-design` | `✅ Done` |
| 6 | `AM-P4-T06` | دکور `Arena_A`/`Arena_B` + نشانه دروازه برای `EnemySpawn_01..04` (`Modular Arenas`) | `AM-P4-T05` | `AM-P4-T05, AM-P2-T13` | `AM-P4-T07` | **DoD:** خوانایی کف تیره حفظ • **AC:** تشخیص سریع محل اسپاون | 8m | `Should` | `game-level-ui-design` | `✅ Done` |
| 7 | `AM-P4-T07` | ساخت `URP Global Volume` (Bloom، ACES، Vignette ملایم) | `AM-P4-T06` | `AM-P4-T06, STYLE_BIBLE` | `AM-P4-T08` | **DoD:** FPS ثابت • **AC:** درخشش تمیز قوطی سبز و Parry طلایی | 7m | `Must` | `using-unity` | `✅ Done` |
| 8 | `AM-P4-T08` | ایمپورت `Hit Impact VFX` + `Kenney Impact/RPG Audio` (`CC0`) + `CREDITS.md` | `AM-P4-T07` | `AM-P4-T07` | `AM-P4-T09` | **DoD:** SFXها `Mono` • **AC:** ذرات URP سالم پخش می‌شوند | 8m | `Must` | `game-assets-pipeline` | `✅ Done` |
| 9 | `AM-P4-T09` | ساخت `SwordTrailAndGlow.cs` (رد شمشیر + فلش طلایی/گارد روی `SwordVisual`) | `AM-P4-T08` | `AM-P4-T03, AM-P3-T12, T13` | `AM-P4-T10` | **DoD:** صفر کپی متریال • **AC:** Parry روی شمشیر خودت در `Game View` می‌درخشد | 7m | `Must` | `game-feel-juice` | `✅ Done` |
| 10 | `AM-P4-T10` | ساخت `CombatVfxSpawner.cs` (جرقه ضربه، Heavy، Block و انفجار Parry) | `AM-P4-T09` | `AM-P4-T08, AM-P3-T07, T14` | `AM-P4-T11` | **DoD:** پاکسازی خودکار • **AC:** جرقه دقیق در `hitPoint` | 8m | `Must` | `game-feel-juice` | `✅ Done` |
| 11 | `AM-P4-T11` | ساخت `CombatSfxPlayer.cs` (صداهای مبارزه با تنوع Pitch `±8%`) | `AM-P4-T10` | `AM-P4-T08, AM-P2-T06, AM-P3-T11, T13` | `AM-P4-T12` | **DoD:** واریانت‌های `SerializeField` • **AC:** Swing/Hit/Parry/Dash همگی با صدا | 8m | `Must` | `game-feel-juice` | `✅ Done` |
| 12 | `AM-P4-T12` | ساخت `FootstepSfx.cs` (صدای قدم مبتنی بر مسافت روی کف آرنا) | `AM-P4-T11` | `AM-P4-T08, AM-P1-T16, AM-P2-T06` | `AM-P4-T13` | **DoD:** خاموش در UI/Dash/Countdown • **AC:** ریتم طبیعی `~3/s` | 5m | `Should` | `game-feel-juice` | `✅ Done` |
| 13 | `AM-P4-T13` | ساخت `MainAudioMixer.mixer` (`Master`/`SFX`/`Music`) و مسیریابی Track A | `AM-P4-T12` | `AM-P4-T11, T12` | `AM-P4-T14` | **DoD:** Exposed Params لگاریتمی • **AC:** `SfxVolume` مستقل کار می‌کند | 6m | `Must` | `using-unity` | `✅ Done` |
| 14 | `AM-P4-T14` | ساخت `SecondWindVfxAudio.cs` (حلقه موج پوش‌بک + صدای احیا) | `AM-P4-T13` | `AM-P2-T09, AM-P4-T08, T13` | `AM-P4-T15` | **DoD:** خاموش در PvP • **AC:** همزمان با پوش‌بک موج و صدا پخش می‌شود | 6m | `Should` | `game-feel-juice` | `✅ Done` |
| 15 | `AM-P4-T15` | ساخت `docs/BALANCE_TABLE.md` (فرمول `DPS` و هدف `TTK` دوئل `8–15s`) | `AM-P4-T14` | `AM-P3-T11, T13, GDD.md` | `AM-P4-T16` | **DoD:** ۳ بیلد مقایسه شده • **AC:** بدون Dominant Strategy | 8m | `Must` | `game-stats-balance` | `✅ Done` |
| 16 | `AM-P4-T16` | اعمال بالانس روی `DefaultKnightStats`, `Combo`, `BlockParry`, `Knockback` | `AM-P4-T15` | `AM-P4-T15` | `AM-P4-T17` | **DoD:** صفر هاردکد عددی • **AC:** TTK واقعی نزدیک جدول | 7m | `Must` | `game-stats-balance` | `✅ Done` |
| 17 | `AM-P4-T17` | چک پرفورمنس (`Draw Calls`, نشت Material/VFX/Audio در ۶۰ ثانیه) | `AM-P4-T16` | `AM-P4-T02..T14` | `AM-P4-T18` | **DoD:** صفر نشت آبجکت • **AC:** فریم روان در Heavy/Parry | 7m | `Should` | `game-qa-playtest` | `✅ Done` |
| 18 | `AM-P4-T18` | تست کامل آنلاین Beta شاخه امیرمهدی (`Editor + Windows Build`) | `AM-P4-T17` | `AM-P4-T01..T17` | `SYNC-P4` | **DoD:** صفر `P0/P1` • **AC:** مدل+VFX+صدا+`3× Rematch` سالم در بیلد | 12m | `Must` | `game-qa-playtest` | `✅ Done` |

---

## بخش دوم (Track B): گانت‌چارت کامران — فاز ۱ (**۲۰ میکروتسک — ۲۰/۲۰ انجام‌شده ✅**)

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
| 15 | `KM-P1-T15` | ساخت فقط اسکریپت `CurrencyWallet.cs` (`ClassicCans` + `Add` + `TrySpend` + `OnChanged`) | `KM-P1-T14` | `KM-P1-T03` | `KM-P1-T16` | **SoD:** پوشه Economy آماده • **DoD:** مستقل از UI | 5m | `Must` | `game-architecture-coding` | `✅ Done` |
| 16 | `KM-P1-T16` | ساخت فقط اسکریپت `LootDropper.cs` | `KM-P1-T15` | `KM-P1-T06, T13, T15` | `KM-P1-T17` | **SoD:** `Pickup` و `Wallet` آماده • **DoD:** مرگ دشمن قوطی می‌اندازد | 8m | `Must` | `game-architecture-coding` | `✅ Done` |
| 17 | `KM-P1-T17` | ساخت صحنه `UI_Sandbox.unity` + Canvas + Prefab `UpgradeCardView` | `KM-P1-T16` | `KM-P1-T03, T11` | `KM-P1-T18` | **SoD:** پوشه UI آماده • **DoD:** کارت تکی با جای عکس قوطی خوانا | 10m | `Must` | `game-level-ui-design` | `✅ Done` |
| 18 | `KM-P1-T18` | ساخت فقط اسکریپت `DraftPanelUI.cs` (۳ کارت + رویداد `OnCardSelected`) | `KM-P1-T17` | `KM-P1-T12, T17` | `KM-P1-T19` | **SoD:** ۵ کارت و Prefab آماده • **DoD:** کلیک نام کارت را لاگ می‌کند | 10m | `Must` | `game-level-ui-design` | `✅ Done` |
| 19 | `KM-P1-T19` | ساخت فقط اسکریپت `WaveSpawner.cs` | `KM-P1-T18` | `KM-P1-T08, T09, T10` | `KM-P1-T20` | **SoD:** `WaveConfig` آماده • **DoD:** یک ویو NPC روی صحنه ظاهر می‌شود | 10m | `Must` | `game-architecture-coding` | `✅ Done` |
| 20 | `KM-P1-T20` | افزودن حلقه ویو `1 → 2 → 3` + ایونت‌های `OnWaveCleared` / `OnAllWavesCleared` | `KM-P1-T19` | `KM-P1-T19` | `KM-P2-T01` | **SoD:** `WaveSpawner` آماده • **DoD:** هر ۳ ویو به ترتیب تمام می‌شوند *(مستقیم می‌رود به فاز ۲!)* | 8m | `Must` | `game-architecture-coding` | `✅ Done` |

---

## بخش دوم — ادامه (Track B): گانت‌چارت کامران — **فاز ۲** (**۱۴ میکروتسک — ✅ تکمیل**)

> کارت‌های کامل (همراه `Guide`، `SoD`، `DoD` و **`Acceptance Criteria`**): [PHASE_2_TASKS.md](./PHASE_2_TASKS.md)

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
| 1 | `KM-P2-T01` | افزودن `HealthComponent` و `HitFlashFeedback` روی `TrainingDummy` و `NPC_Basic` | `KM-P1-T20` | `KM-P1-T07, T08, AM-P1-T18, T20b` | `KM-P2-T02` | **DoD:** روی هر ۲ Prefab ذخیره • **AC:** ضربه شمشیر HP کم و فلش می‌زند | 5m | `Must` | `game-architecture-coding` | `✅ Done` |
| 2 | `KM-P2-T02` | ساخت `EnemyUnit.cs` (اتصال `EnemyStats` به `HealthComponent` و `OnEnemyDied`) | `KM-P2-T01` | `KM-P1-T06, KM-P2-T01` | `KM-P2-T03` | **DoD:** متد `ApplyStats` • **AC:** پس از ۳ ضربه `20` می‌میرد و حذف می‌شود | 7m | `Must` | `game-architecture-coding` | `✅ Done` |
| 3 | `KM-P2-T03` | ساخت `EnemyChaseAI.cs` (تعقیب روی صفحه `XZ` تا `attackRange`) | `KM-P2-T02` | `KM-P2-T02` | `KM-P2-T04` | **DoD:** بدون کج شدن/فرو رفتن • **AC:** در `1.8m` متوقف می‌شود | 8m | `Must` | `game-architecture-coding` | `✅ Done` |
| 4 | `KM-P2-T04` | ساخت `EnemyMeleeAttack.cs` (تلگراف `0.35s` + ضربه به `IDamageable`) | `KM-P2-T03` | `AM-P1-T17, KM-P2-T03` | `KM-P2-T05` | **DoD:** اعداد از `EnemyStats` • **AC:** با دش در تلگراف دمیج نمی‌خورد | 8m | `Must` | `game-feel-juice` | `✅ Done` |
| 5 | `KM-P2-T05` | اتصال ۴ اسکریپت روی `NPC_Basic.prefab` (`Unit`, `Chase`, `Attack`, `LootDropper`) | `KM-P2-T04` | `KM-P1-T16, KM-P2-T02..T04` | `KM-P2-T06` | **DoD:** هیچ فیلد خالی نیست • **AC:** چرخه کامل دشمن تا دراپ قوطی | 5m | `Must` | `game-architecture-coding` | `✅ Done` |
| 6 | `KM-P2-T06` | ساخت `CanPickupCollector.cs` + Magnet کوتاه روی `Pickup_MonsterCan_Classic` | `KM-P2-T05` | `KM-P1-T13, T15` | `KM-P2-T07` | **DoD:** محافظ double-collect • **AC:** دقیقاً `+1` به کیف پول اضافه می‌شود | 7m | `Must` | `game-architecture-coding` | `✅ Done` |
| 7 | `KM-P2-T07` | افزودن `ApplyDeathPenalty(float fraction)` به `CurrencyWallet.cs` | `KM-P2-T06` | `KM-P1-T15, AM-P1-T01` | `KM-P2-T08` | **DoD:** هرگز منفی نمی‌شود • **AC:** `12` با `0.25` می‌شود `9` | 4m | `Must` | `game-stats-balance` | `✅ Done` |
| 8 | `KM-P2-T08` | اتصال مستقیم `WaveSpawner.cs` به `EnemyUnit.OnEnemyDied` و `playerTarget` | `KM-P2-T07` | `KM-P1-T20, KM-P2-T02, T05` | `KM-P2-T09` | **DoD:** حذف وابستگی به دکمه تست • **AC:** با مرگ ۳ دشمن `OnWaveCleared(1)` | 7m | `Must` | `game-architecture-coding` | `✅ Done` |
| 9 | `KM-P2-T09` | ساخت `DraftCardSelector.cs` (انتخاب ۳ کارت غیرتکراری با `Fisher-Yates`) | `KM-P2-T08` | `KM-P1-T12` | `KM-P2-T10` | **DoD:** مستقل از UI • **AC:** در ۱۰۰ تست هیچ کارت تکراری نمی‌آید | 5m | `Must` | `game-stats-balance` | `✅ Done` |
| 10 | `KM-P2-T10` | اتصال `DraftPanelUI.cs` به `DraftCardSelector` + بونوس `+5 Classic Cans` اسلات رزرو | `KM-P2-T09` | `KM-P1-T18, KM-P2-T09` | `KM-P2-T11` | **DoD:** برچسب واضح روی اسلات رزرو • **AC:** کلیک پنل را بسته و رویداد می‌دهد | 7m | `Must` | `game-level-ui-design` | `✅ Done` |
| 11 | `KM-P2-T11` | ساخت `WaveDraftFlowController.cs` (`W1→D1→W2→D2→W3→D3→Complete`) | `KM-P2-T10` | `KM-P2-T08, KM-P2-T10` | `KM-P2-T12` | **DoD:** `ResetFlow()` تمیز • **AC:** بدون انتخاب کارت ویو بعدی شروع نمی‌شود | 8m | `Must` | `game-architecture-coding` | `✅ Done` |
| 12 | `KM-P2-T12` | ساخت `WaveHudUI.cs` و Prefab HUD (`HP`, `Wave X/3`, `Cans`, `Opponent Wave`) | `KM-P2-T11` | `KM-P1-T17, AM-P1-T18, KM-P1-T15` | `KM-P2-T13` | **DoD:** سازگار با `720p` و `1080p` • **AC:** هر ۴ مقدار دقیق آپدیت می‌شوند | 10m | `Must` | `game-level-ui-design` | `✅ Done` |
| 13 | `KM-P2-T13` | افزودن بنر شمارش معکوس `Second Wind` (`Respawning in 3...`) به `WaveHudUI` | `KM-P2-T12` | `KM-P2-T12, AM-P2-T09` | `KM-P2-T14` | **DoD:** در حالت عادی مخفی • **AC:** عدد صحیح رو به بالا (`CeilToInt`) نمایش داده می‌شود | 5m | `Must` | `game-level-ui-design` | `✅ Done` |
| 14 | `KM-P2-T14` | تست کامل مستقل Track B (`Wave 1→2→3` + AI + دراپ + Draft + HUD) | `KM-P2-T13` | `KM-P2-T01..T13` | `KM-P3-T01, SYNC-P2` | **DoD:** بدون Soft-Lock و `NullRef` • **AC:** رسیدن سالم به `OnAllWavesCompleted` | 10m | `Must` | `game-qa-playtest` | `✅ Done` |

---

## بخش دوم — ادامه (Track B): گانت‌چارت کامران — **فاز ۳ (Alpha + ۳ تایپ دشمن)** (**۲۲ میکروتسک — پیوسته پس از `KM-P2-T14`**)

> کارت‌های کامل (همراه `Guide`، `SoD`، `DoD` و **`Acceptance Criteria`**): [PHASE_3_TASKS.md](./PHASE_3_TASKS.md)  
> بلوک B1 (`T01–T16` — `Must`): منوی اصلی، لابی، **شاپ قبل دوئل**، انتظار، Pause، HUD دوئل، صفحه برنده.  
> بلوک B2 (`T17–T22` — `Should`): **۳ تایپ دشمن** طبق `GDD 3.G` (`Melee` + `Ranged Fireball` + `Horseman` دو فازی).

### نمودار وابستگی خطی کامران فاز ۳ (`KM-P2-T14` → `KM-P3-T01` → `KM-P3-T22`)

```mermaid
flowchart TD
    K214["P2-T14<br/>Track B E2E"] --> K301["P3-T01<br/>ShopItemData"]
    K301 --> K302["P3-T02<br/>5 Shop Assets"]
    K302 --> K303["P3-T03<br/>ShopItemView"]
    K303 --> K304["P3-T04<br/>ShopPanelUI"]
    K304 --> K305["P3-T05<br/>ShopTxCtrl"]
    K305 --> K306["P3-T06<br/>WaitingUI"]
    K306 --> K307["P3-T07<br/>MainMenuUI"]
    K307 --> K308["P3-T08<br/>LobbyRoomUI"]
    K308 --> K309["P3-T09<br/>PauseMenuUI"]
    K309 --> K310["P3-T10<br/>DuelHudUI"]
    K310 --> K311["P3-T11<br/>WinnerUI"]
    K311 --> K312["P3-T12<br/>AudioVolume"]
    K312 --> K313["P3-T13<br/>WaveHUD Toggle"]
    K313 --> K314["P3-T14<br/>UI Prefabs"]
    K314 --> K315["P3-T15<br/>720p/1080p Check"]
    K315 --> K316["P3-T16<br/>UI Solo Test"]
    K316 --> K317["P3-T17<br/>Multi-Enemy WaveCfg"]
    K317 --> K318["P3-T18<br/>Fireball+Deflect"]
    K318 --> K319["P3-T19<br/>NPC_Ranged"]
    K319 --> K320["P3-T20<br/>NPC_Horseman 2P"]
    K320 --> K321["P3-T21<br/>Rebalance W1-W3"]
    K321 --> K322["P3-T22<br/>3-Enemy Solo Test"]
    K322 --> S3["SYNC-P3"]
```

### جدول گانت‌چارت کامران (Track B — Phase 3)

| # | ID | میکروتسک (دقیقاً ۱ خروجی) | Prev | Depends On | Unlocks | DoD / AC (خلاصه) | تخمین | اولویت | اسکیل | وضعیت |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | `KM-P3-T01` | ساخت `ShopItemData.cs` (`ScriptableObject`) | `KM-P2-T14` | `KM-P1-T11` | `KM-P3-T02` | **DoD:** قابل ساخت از Create • **AC:** فیلد قیمت و سقف خرید کامل | 5m | `Must` | `game-stats-balance` | `✅ Done` |
| 2 | `KM-P3-T02` | ساخت ۵ فایل آیتم شاپ در `Data/Shop/` طبق `GDD 3.D` | `KM-P3-T01` | `KM-P3-T01, KM-P1-T02` | `KM-P3-T03` | **DoD:** ۵ فایل آماده • **AC:** قیمت‌ها با `GDD` دقیقاً یکسان | 6m | `Must` | `game-stats-balance` | `✅ Done` |
| 3 | `KM-P3-T03` | ساخت `ShopItemView.cs` و `ShopItemView.prefab` | `KM-P3-T02` | `KM-P3-T01` | `KM-P3-T04` | **DoD:** حالت `Affordable/SoldOut` • **AC:** وقتی پول کم است غیرفعال | 8m | `Must` | `game-level-ui-design` | `✅ Done` |
| 4 | `KM-P3-T04` | ساخت `ShopPanelUI.cs` (۵ آیتم + موجودی + `READY FOR DUEL`) | `KM-P3-T03` | `KM-P3-T02, T03` | `KM-P3-T05` | **DoD:** رویدادهای خرید و Ready • **AC:** کلیک تمیز | 8m | `Must` | `game-level-ui-design` | `✅ Done` |
| 5 | `KM-P3-T05` | ساخت `ShopTransactionController.cs` (خرید و تبدیل ارز) | `KM-P3-T04` | `KM-P1-T15, KM-P3-T04, AM-P2-T04` | `KM-P3-T06` | **DoD:** مستقل از UI • **AC:** خرید `Red 8` از `10` موجودی را `2` می‌کند | 7m | `Must` | `game-architecture-coding` | `✅ Done` |
| 6 | `KM-P3-T06` | ساخت `WaitingForOpponentUI.cs` (وضعیت زنده حریف) | `KM-P3-T05` | `KM-P3-T04` | `KM-P3-T07` | **DoD:** دید FPS را نمی‌گیرد • **AC:** تغییر وضعیت حریف فوری نمایش داده می‌شود | 5m | `Must` | `game-level-ui-design` | `✅ Done` |
| 7 | `KM-P3-T07` | ساخت `MainMenuUI.cs` (جایگزین نهایی `NetworkTestUI`) | `KM-P3-T06` | `KM-P1-T04, AM-P1-T21` | `KM-P3-T08` | **DoD:** بدون `OnGUI` • **AC:** محافظ کد خالی و دوبار کلیک | 10m | `Must` | `game-level-ui-design` | `✅ Done` |
| 8 | `KM-P3-T08` | ساخت `LobbyRoomUI.cs` (`Join Code` + `Copy` + ۲ اسلات + `Start`) | `KM-P3-T07` | `KM-P3-T07` | `KM-P3-T09` | **DoD:** کپی در کلیپ‌بورد • **AC:** `Start` فقط با ۲ بازیکن فعال | 7m | `Must` | `game-level-ui-design` | `✅` |
| 9 | `KM-P3-T09` | ساخت `PauseMenuUI.cs` (`Resume` / `Volume` / `Mute` / `Leave`) | `KM-P3-T08` | `AM-P1-T14` | `KM-P3-T10` | **DoD:** بدون `Time.timeScale` • **AC:** `Mute` برمی‌گردد به مقدار قبلی | 6m | `Must` | `game-level-ui-design` | `✅` |
| 10 | `KM-P3-T10` | ساخت `DuelHudUI.cs` (Crosshair + HP خود/حریف + Dash + `3-2-1`) | `KM-P3-T09` | `KM-P2-T12, AM-P3-T04, T05` | `KM-P3-T11` | **DoD:** خوانا در 720p/1080p • **AC:** درصد نوار حریف دقیق | 10m | `Must` | `game-level-ui-design` | `✅` |
| 11 | `KM-P3-T11` | ساخت `WinnerScreenUI.cs` (`VICTORY/DEFEAT/DRAW` + `Rematch` + `Menu`) | `KM-P3-T10` | `AM-P3-T08, T09` | `KM-P3-T12` | **DoD:** ۳ حالت نتیجه • **AC:** دکمه‌ها فوری قابل کلیک | 7m | `Must` | `game-level-ui-design` | `✅` |
| 12 | `KM-P3-T12` | ساخت `AudioVolumeController.cs` (ذخیره در `PlayerPrefs`) | `KM-P3-T11` | `KM-P3-T07, T09` | `KM-P3-T13` | **DoD:** همگام بین منو و Pause • **AC:** بعد ری‌استارت حفظ می‌شود | 4m | `Must` | `game-level-ui-design` | `✅` |
| 13 | `KM-P3-T13` | آپدیت `WaveHudUI.cs` (نمایش `Shop/Ready` + `SetVisible`) | `KM-P3-T12` | `KM-P2-T12, KM-P3-T10` | `KM-P3-T14` | **DoD:** بدون هم‌پوشانی ۲ HUD • **AC:** در PvP فقط `DuelHudUI` باز | 5m | `Must` | `game-level-ui-design` | `✅` |
| 14 | `KM-P3-T14` | ذخیره تمام ۷ پنل UI به‌صورت Prefab تمیز در `Prefabs/UI/` | `KM-P3-T13` | `KM-P3-T04..T13` | `KM-P3-T15` | **DoD:** بدون رفرنس شکسته • **AC:** مستقل در هر Canvas | 6m | `Must` | `game-architecture-coding` | `✅` |
| 15 | `KM-P3-T15` | تست رزولوشن واکنش‌گرا (`1280×720` و `1920×1080`) | `KM-P3-T14` | `KM-P3-T14` | `KM-P3-T16` | **DoD:** `CanvasScaler 1920×1080` • **AC:** بدون بریدگی متن | 6m | `Must` | `game-level-ui-design` | `✅` |
| 16 | `KM-P3-T16` | تست کامل جریان UI فاز ۳ در `UI_Sandbox.unity` | `KM-P3-T15` | `KM-P3-T01..T15` | `KM-P3-T17` | **DoD:** صفر `NullRef` • **AC:** گذار منو تا Rematch کامل | 8m | `Must` | `game-qa-playtest` | `✅` |
| 17 | `KM-P3-T17` | ارتقای `WaveConfig.cs` به لیست چند نوع دشمن (سازگار با قبل) | `KM-P3-T16` | `KM-P1-T09, KM-P2-T08` | `KM-P3-T18` | **DoD:** `Wave_01..03` قبلی سالم • **AC:** ویو ترکیبی کامل | 7m | `Should` | `game-architecture-coding` | `✅` |
| 18 | `KM-P3-T18` | ساخت `FireballProjectile.cs` + Prefab (با متد `Deflect`) | `KM-P3-T17` | `AM-P1-T17` | `KM-P3-T19` | **DoD:** تخریب با دیوار • **AC:** هوک برگرداندن فایربال سالم | 8m | `Should` | `game-feel-juice` | `✅` |
| 19 | `KM-P3-T19` | ساخت `EnemyRangedAI.cs` + `NPC_Ranged.prefab` (تلگراف `0.6s`) | `KM-P3-T18` | `KM-P2-T02, KM-P3-T18` | `KM-P3-T20` | **DoD:** ظاهر متمایز • **AC:** با دش جانبی جاخالی‌پذیر | 10m | `Should` | `game-feel-juice` | `✅` |
| 20 | `KM-P3-T20` | ساخت `HorsemanMount.cs` + `NPC_Horseman.prefab` (مینی‌باس ۲ فازی) | `KM-P3-T19` | `KM-P2-T05, T08` | `KM-P3-T21` | **DoD:** `WaveSpawner` مرگ Rider را می‌شمارد • **AC:** مرگ اسب → ۲ قوطی + پیاده شدن Rider | 10m | `Should` | `game-feel-juice` | `✅` |
| 21 | `KM-P3-T21` | بازبالانس `Wave_01..03` با هر ۳ نوع دشمن + `EnemyStats` جدید | `KM-P3-T20` | `KM-P3-T17, T19, T20` | `KM-P3-T22` | **DoD:** اقتصاد `18–26 Cans` • **AC:** `W1` Melee / `W2` +Ranged / `W3` +Horseman | 5m | `Should` | `game-stats-balance` | `✅` |
| 22 | `KM-P3-T22` | تست کامل ۳ تایپ دشمن در موج‌های ۱ تا ۳ (`Track B`) | `KM-P3-T21` | `KM-P3-T17..T21` | `SYNC-P3` | **DoD:** صفر Soft-Lock • **AC:** اتمام `Wave 3` فقط پس از مرگ `Rider` | 10m | `Should` | `game-qa-playtest` | `✅` |

---

## بخش دوم — ادامه (Track B): گانت‌چارت کامران — **فاز ۴ (Beta — قوطی ۳D، آیکون کارت، اسکلت/اسب، صدا و UI پولیش)** (**۱۸ میکروتسک — آماده شروع فوری!**)

> کارت‌های کامل (همراه **لینک مستقیم است‌های رایگان تأییدشده**، `Guide`، `SoD`، `DoD` و **`Acceptance Criteria`**): [PHASE_4_TASKS.md](./PHASE_4_TASKS.md)  
> چون **`KM-P3` (۲۲/۲۲ ✅)** تمام است، کامران می‌تواند همین الان از **`KM-P4-T01`** شروع کند!

### نمودار وابستگی خطی کامران فاز ۴ (`KM-P4-T01` → `KM-P4-T18`)

```mermaid
flowchart TD
    K322["KM-P3-T22 ✅"] --> K401["T01<br/>3D Can Import"]
    K401 --> K402["T02<br/>6 Can Colors"]
    K402 --> K403["T03<br/>Classic Pickup 3D"]
    K403 --> K404["T04<br/>4 Card Sprites"]
    K404 --> K405["T05<br/>Wire Card+Shop Icons"]
    K405 --> K406["T06<br/>Skeletons+Horse"]
    K406 --> K407["T07<br/>Basic+Ranged 3D"]
    K407 --> K408["T08<br/>Horseman 3D"]
    K408 --> K409["T09<br/>UI SFX+Music"]
    K409 --> K410["T10<br/>MusicManager"]
    K410 --> K411["T11<br/>UiSfxPlayer"]
    K411 --> K412["T12<br/>Pickup/NPC VFX"]
    K412 --> K413["T13<br/>Telegraph+Popup"]
    K413 --> K414["T14<br/>7-Panel UI Polish"]
    K414 --> K415["T15<br/>Mixer Volume"]
    K415 --> K416["T16<br/>Wave+Shop Balance"]
    K416 --> K417["T17<br/>CREDITS Audit"]
    K417 --> K418["T18<br/>Beta Track B Test"]
    K418 --> S4["SYNC-P4"]
```

### جدول گانت‌چارت کامران (Track B — Phase 4)

| # | ID | میکروتسک (دقیقاً ۱ خروجی) | Prev | Depends On | Unlocks | DoD / AC (خلاصه) | تخمین | اولویت | اسکیل | وضعیت |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | `KM-P4-T01` | ایمپورت مدل قوطی ۳D (`Poly Pizza`/`Sketchfab`) + `CREDITS.md` | `KM-P3-T22` | `KM-P1-T13` | `KM-P4-T02` | **DoD:** مقیاس `~0.5–0.7m` بدون Collider • **AC:** در URP سالم | 6m | `Must` | `game-assets-pipeline` | `✅ Done` |
| 2 | `KM-P4-T02` | ساخت ۶ متریال/مدل قوطی رنگی با `Emission` ملایم (`STYLE_BIBLE`) | `KM-P4-T01` | `KM-P4-T01, STYLE_BIBLE` | `KM-P4-T03` | **DoD:** ۶ رنگ قفل • **AC:** از فاصله `15m` متمایز | 8m | `Must` | `game-assets-pipeline` | `✅ Done` |
| 3 | `KM-P4-T03` | ارتقای `Pickup_MonsterCan_Classic.prefab` به مدل ۳D + هاله سبز نئون | `KM-P4-T02` | `KM-P4-T02, KM-P2-T06` | `KM-P4-T04` | **DoD:** `BobRotate` و `+1` سالم • **AC:** خوانا در `0.5s` | 6m | `Must` | `game-feel-juice` | `✅ Done` |
| 4 | `KM-P4-T04` | استانداردسازی و Rename ۴ آیکون `.png` داخل Unity به `spr_card_*.png` | `KM-P4-T03` | `STYLE_BIBLE (Sec 4)` | `KM-P4-T05` | **DoD:** GUID محفوظ، `Sprite (2D and UI)` • **AC:** شفافیت سالم | 6m | `Must` | `game-assets-pipeline` | `✅ Done` |
| 5 | `KM-P4-T05` | اتصال ۴ آیکون کارت و شاپ به `Card_*.asset` و `Shop_*.asset` | `KM-P4-T04` | `KM-P4-T04, KM-P3-T02, T03` | `KM-P4-T06` | **DoD:** `Preserve Aspect = true` • **AC:** بدون کشیدگی در `720p/1080p` | 6m | `Must` | `game-level-ui-design` | `✅ Done` |
| 6 | `KM-P4-T06` | ایمپورت `KayKit Skeletons` (`CC0`) + `Animals FREE` (اسب `ithappy`) | `KM-P4-T05` | `KM-P4-T05` | `KM-P4-T07` | **DoD:** ثبت در `CREDITS.md` • **AC:** متریال URP سالم | 8m | `Must` | `game-assets-pipeline` | `✅ Done` |
| 7 | `KM-P4-T07` | جایگزینی `NPC_Basic` و `NPC_Ranged` با اسکلت‌ها + `Animator` ساده | `KM-P4-T06` | `KM-P4-T06, KM-P3-T19` | `KM-P4-T08` | **DoD:** `HitFlash` متصل • **AC:** تفکیک فوری Warrior/Mage | 10m | `Must` | `game-assets-pipeline` | `✅ Done` |
| 8 | `KM-P4-T08` | جایگزینی `NPC_Horseman` با اسب واقعی `ithappy` + سوارکار اسکلت | `KM-P4-T07` | `KM-P4-T06, KM-P3-T20` | `KM-P4-T09` | **DoD:** اسپاون Rider سالم • **AC:** ۲ قوطی هنگام مرگ اسب | 10m | `Should` | `game-feel-juice` | `✅ Done` |
| 9 | `KM-P4-T09` | ایمپورت `Kenney UI Audio` + موسیقی Loop (`OpenGameArt CC0`) | `KM-P4-T08` | `KM-P4-T08` | `KM-P4-T10` | **DoD:** `Streaming` + `CREDITS.md` • **AC:** Loop بدون پرش | 8m | `Must` | `game-assets-pipeline` | `✅ Done` |
| 10 | `KM-P4-T10` | ساخت `MusicManager.cs` (Crossfade بین `Lobby/Waves/PvP/MatchOver`) | `KM-P4-T09` | `KM-P4-T09, AM-P3-T01, AM-P4-T13` | `KM-P4-T11` | **DoD:** متصل به `AudioMixer/Music` • **AC:** در `Rematch` دبل نمی‌شود | 8m | `Must` | `game-feel-juice` | `✅ Done` |
| 11 | `KM-P4-T11` | ساخت `UiSfxPlayer.cs` (کلیک، کارت، خرید، خطا، `3-2-1-FIGHT!`) | `KM-P4-T10` | `KM-P4-T09, KM-P3-T14, AM-P4-T13` | `KM-P4-T12` | **DoD:** متصل به `AudioMixer/SFX` • **AC:** خرید ناموفق بازخورد دارد | 7m | `Must` | `game-feel-juice` | `✅ Done` |
| 12 | `KM-P4-T12` | VFX پیکاپ قوطی، مرگ NPC، دنباله فایربال و انفجار مرگ اسب | `KM-P4-T11` | `AM-P4-T08, KM-P4-T03, T07, T08` | `KM-P4-T13` | **DoD:** پاکسازی خودکار • **AC:** مسیر فایربال کاملاً خوانا | 9m | `Should` | `game-feel-juice` | `✅ Done` |
| 13 | `KM-P4-T13` | پولیش تلگراف حملات دشمن + پاپ‌آپ دمیج/`PARRY!` (اختیاری) | `KM-P4-T12` | `KM-P4-T07, KM-P3-T19` | `KM-P4-T14` | **DoD:** هیت‌باکس کور نمی‌شود • **AC:** هشدار `0.2s` قابل درک | 8m | `Should` | `game-level-ui-design` | `✅ Done` |
| 14 | `KM-P4-T14` | پاس پولیش ظاهری ۷ پنل UI (تم Monster ذغالی + سبز نئون `#44FF1A`) | `KM-P4-T13` | `KM-P4-T05, KM-P3-T14` | `KM-P4-T15` | **DoD:** رنگ کادر مطابق قوطی • **AC:** بدون بریدگی در `720p/1080p` | 10m | `Must` | `game-level-ui-design` | `✅ Done` |
| 15 | `KM-P4-T15` | اتصال `AudioVolumeController` به `MainAudioMixer` (`Master/SFX/Music`) | `KM-P4-T14` | `AM-P4-T13, KM-P3-T12` | `KM-P4-T16` | **DoD:** تبدیل لگاریتمی `dB` • **AC:** `Mute` مقدار قبلی را نگه می‌دارد | 5m | `Must` | `using-unity` | `✅ Done` |
| 16 | `KM-P4-T16` | بالانس نهایی `Wave_01..03`, `EnemyStats` و شاپ (`18–26 Cans`) | `KM-P4-T15` | `AM-P4-T15, KM-P3-T21` | `KM-P4-T17` | **DoD:** بدون Bullet Sponge • **AC:** کافی برای خرید ۲ آیتم شاپ | 7m | `Must` | `game-stats-balance` | `✅ Done` |
| 17 | `KM-P4-T17` | ممیزی نهایی لایسنس‌ها در `CREDITS.md` (تطبیق ۱۰۰٪ با `ThirdParty/`) | `KM-P4-T16` | `AM-P4-T01, T08, KM-P4-T01, T06, T09` | `KM-P4-T18` | **DoD:** هیچ فایل بی‌منبع نماند • **AC:** URL و لایسنس کامل | 5m | `Must` | `game-assets-pipeline` | `✅ Done` |
| 18 | `KM-P4-T18` | تست کامل مستقل Beta Track B (۳D، آیکون، VFX، صدا، UI، `720p/1080p`) | `KM-P4-T17` | `KM-P4-T01..T17` | `SYNC-P4` | **DoD:** صفر `NullRef` و Placeholder `Must` • **AC:** چرخه کامل روان | 10m | `Must` | `game-qa-playtest` | `✅ Done` |

---

## گیت‌های ادغام مشترک (`SYNC-P1` / `SYNC-P2` / `SYNC-P3`)

| ID | مالک | تسک | Depends On | Unlocks | DoD / AC (خلاصه) | تخمین | اسکیل | وضعیت |
|---|---|---|---|---|---|---|---|---|
| `SYNC-P1` | **امیرمهدی + کامران** | *(اختیاری اگر جدا خواستی)* ادغام سریع فاز ۱ پس از `KM-P1-T20` | `AM-P1-T01..T22b`, `KM-P1-T01..T20` | *(اختیاری)* | قابل ادغام مستقیم داخل `SYNC-P2` تا کار امیرمهدی متوقف نشود | 15m | `game-critical-review` | `✅ Merged in SYNC-P2` |
| `SYNC-P2` | **امیرمهدی + کامران** | اتصال کامل Track A + Track B فاز ۲ در `Main_Game.unity` + نقد `Keep / Fix / Cut` | `AM-P2-T01..T14`, `KM-P2-T01..T14` | *(Alpha)* | **AC:** دو بازیکن آنلاین همزمان ۳ ویو مستقل می‌زنند، قوطی/آپگرید می‌گیرند، `Second Wind` کار می‌کند و `Opponent: Wave X/3` زنده است | 25m | `game-critical-review` | `🟡 Ready to Sync` |
| `SYNC-P3` | **امیرمهدی + کامران** | ادغام کامل **Alpha** در `Main_Game.unity` (حذف `NetworkTestUI`، اتصال منو+لابی+شاپ+دوئل+۳ دشمن) + نقد `Keep / Fix / Cut` | `AM-P3-T01..T20`, `KM-P3-T01..T22` | `Phase 4 (Beta)` | **AC:** چرخه کامل آنلاین ۲ PC (`Menu → Lobby → Waves → Shop → PvP → Winner → 3× Rematch`) بدون باگ `P0/P1` | 30m | `game-critical-review` | `🟡 Waiting AM-P3-T20 (KM ✅)` |
| `SYNC-P4` | **امیرمهدی + کامران** | ادغام کامل **Beta** در `Main_Game.unity` (مدل‌های ۳D، قوطی ۶ رنگ، آیکون کارت‌ها، VFX، `AudioMixer`، موسیقی و `BALANCE_TABLE.md`) + نقد `Keep / Fix / Cut` | `AM-P4-T01..T18`, `KM-P4-T01..T18` | `Phase 5` | **AC:** تجربه کامل آنلاین ۲ Build با آرت/صدا/بالانس واقعی و صفر باگ `P0/P1` | 30m | `game-critical-review` | `🟡 Ready to Sync` |

---

## نقشه فازهای ۳ تا ۶ (بازشدنی پس از `SYNC-P2`)

| فاز | عنوان | سهم امیرمهدی (Track A) | سهم کامران (Track B) | وضعیت |
|---|---|---|---|---|
| **Phase 3 (Alpha)** | Pre-Duel Shop + 1v1 PvP + Combat Upgrade + 3 Enemy Types | ۲۰ میکروتسک (`AM-P3-T01..T20`): هسته آنلاین PvP + `3-Hit Combo` + `Block/Parry` + `Juice` | ۲۲ میکروتسک (`KM-P3-T01..T22`): منوی اصلی + لابی + شاپ + HUD دوئل + `Ranged`/`Horseman` | `🔵 Active (AM: T20 \| KM: 22/22 ✅)` |
<<<<<<< HEAD
| **Phase 4 (Beta)** | Monster Assets, Viewmodel, VFX, Audio & Balance | ۱۸ میکروتسک (`AM-P4-T01..T18`): `KayKit` شوالیه/شمشیر/سپر/آرنا + URP Bloom + VFX/SFX + `AudioMixer` + `BALANCE_TABLE` | ۱۸ میکروتسک (`KM-P4-T01..T18`): قوطی ۶ رنگ + ۴ آیکون کارت + `Skeletons`/`Horse` + موسیقی/UI SFX + پولیش ۷ پنل | `🟡 Ready for SYNC-P4 (AM: 18/18 ✅ \| KM: 18/18 ✅)` |
| **Phase 5** | Capsule 2-Arm Rig + Procedural Anims + Sword Skills `1/2/3` | ۱۴ میکروتسک (`AM-P5-T01..T14`): کپسول ۲-دست + انیمیشن کدی + `Dash Thrust / Whirlwind Spin / Leap Slam` + سینک PvP + SFX + `Input Buffer` | ۸ میکروتسک (`KM-P5-T01..T08`): `SkillBarHud (1-2-3)` + `ControlsHintOverlay` + تست دشمنان + پولیش `720p/1080p` | `🟡 Planned (منتظر تأیید شروع)` |
=======
| **Phase 4 (Beta)** | Monster Assets, Viewmodel, VFX, Audio & Balance | ۱۸ میکروتسک (`AM-P4-T01..T18`): `KayKit` شوالیه/شمشیر/سپر/آرنا + URP Bloom + VFX/SFX + `AudioMixer` + `BALANCE_TABLE` | ۱۸ میکروتسک (`KM-P4-T01..T18`): قوطی ۶ رنگ + ۴ آیکون کارت + `Skeletons`/`Horse` + موسیقی/UI SFX + پولیش ۷ پنل | `🔵 Active (AM: T18 \| KM: 18/18 ✅)` |
| **Phase 5** | Abilities, Onboarding, Juice & Polish | ۱۴ میکروتسک (`AM-P5-T01..T14`): `Burn/Slow/Lifesteal/ShieldBreaker` + سینک PvP + `WeaponElementGlow` + `Input Buffer` + `FOV Kick` | ۱۴ میکروتسک (`KM-P5-T01..T14`): `Ability_*` Assets + جایگزینی `Placeholder` + `ControlsHintOverlay` + `StatusBadgeHud` + بالانس و پولیش UI | `🔵 Active (AM: Pending \| KM: T13)` |
>>>>>>> 55fc1c675499d947c95b4ba96a063fe255ee8c28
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
| `2026-12-25` | `KM-P1-T15` (CurrencyWallet) | `Keep` | `CurrencyWallet.cs` (`ClassicCans` + `Add` + `TrySpend` + `ResetWallet` + `OnChanged`) بدون وابستگی به UI ساخته و با تست ContextMenu (`5` و `2`) تأیید شد. |
| `2026-12-25` | `Phase 2 Expansion` (AM + KM) | `Keep` | **۲۸ میکروتسک فاز ۲** (`14` برای امیرمهدی `AM-P2-T01..T14` + `14` برای کامران `KM-P2-T01..T14` پیوسته بعد از `KM-P1-T20`) همراه با `Guide`، `SoD`، `DoD` و `Acceptance Criteria` در `docs/PHASE_2_TASKS.md` و `docs/PLAN_GANTT.md` اضافه شدند. `CURRENT_TASK_AMIRMAHDI` روی `AM-P2-T01` قرار گرفت و `CURRENT_TASK_KAMRAN` (`KM-P1-T15`) دست‌نخورده ماند. |
| `2026-12-25` | `AM-P2-T01` (RuntimePlayerStats) | `Keep` | `RuntimePlayerStats.cs` ساخته و روی `Knight_FP.prefab` با `DefaultKnightStats` تأیید شد؛ ایده ابیلیتی‌های خاص (`Burn`) در `GDD.md` بخش `3.F` ثبت شد. |
| `2026-12-25` | `AM-P2-T02` (Motor & Melee Runtime Stats) | `Keep` | `FirstPersonMotor` و `MeleeAttack` به `RuntimePlayerStats` (با Fallback به `stats`) متصل و تأیید شدند. |
| `2026-12-25` | `AM-P2-T03..T13` (Track A Phase 2) | `Keep` | `PlayerHealthSync`، `PlayerUpgradeReceiver` (تست ۵ کارت واقعی)، `PlayerDash`، `HealthComponent I-Frames`، `SecondWindRespawn` (درجا + پوش‌بک شعاعی)، پاک‌سازی `Center_PvP_Arena`، `PlayerMatchProgress` و `ArenaSpawnRig` همگی تأیید شدند. |
| `2026-12-25` | `AM-P2-T14` (UiFocusBridge & Self-Test) | `Keep` | **پایان کامل Phase 2 شاخه امیرمهدی (`Track A`):** `PlayerUiFocusBridge.cs` و کل چرخه فاز ۲ تأیید شدند. |
| `2026-12-26` | `Phase 3 Expansion` (AM + KM) | `Keep` | **۴۲ میکروتسک فاز ۳ (Alpha)** شامل ۲۰ تسک امیرمهدی (`AM-P3-T01..T20`: PvP آنلاین + `3-Hit Combo` + `Block/Parry` + `Knockback` + `Juice`) و ۲۲ تسک کامران (`KM-P3-T01..T22`: منوی اصلی + لابی + شاپ + HUD دوئل + ۳ تایپ دشمن `Melee/Ranged/Horseman`) در `docs/PHASE_3_TASKS.md` و `docs/PLAN_GANTT.md` اضافه شدند. `CURRENT_TASK_AMIRMAHDI` روی `AM-P3-T01` قرار گرفت. |
| `2026-12-26` | `AM-P3-T01` (MatchPhase Enum) | `Keep` | `Assets/_Project/Scripts/Match/MatchPhase.cs` با ۷ فاز صریح (`Lobby`, `Waves`, `Shop`, `WaitingForOpponent`, `DuelCountdown`, `PvP`, `MatchOver`) ساخته و DoD تأیید شد. آیکون‌های کارت‌ها در `Assets/_Project/media/pics/cards/` در `STYLE_BIBLE.md` و `CREDITS.md` ثبت شدند. |
| `2026-12-26` | `AM-P3-T02` (NetworkMatchManager) | `Keep` | `Assets/_Project/Scripts/Network/NetworkMatchManager.cs` با `CurrentPhase`, `WinnerClientId`, `IsDraw` (سرور-محور) و چک خودکار Ready ۲ نفره ساخته، روی `MatchManager` در `Arena_Combat.unity` اضافه و DoD تأیید شد. |
| `2026-12-26` | `AM-P3-T03` (PvPTeleportController) | `Keep` | `Assets/_Project/Scripts/Network/PvPTeleportController.cs` (با `Rpc(SendTo.Everyone, Server)`) ساخته، روی `MatchManager` وصل و تلپورت دوطرفه + ریست HP و خاموش کردن `SecondWind` تأیید شد. |
| `2026-12-26` | `AM-P3-T04` (PvPDuelCountdown) | `Keep` | `Assets/_Project/Scripts/Match/PvPDuelCountdown.cs` (شمارش معکوس سرور-محور `3-2-1-0` با قفل حرکت/دش/ضربه و آزاد ماندن موس) روی `MatchManager` اضافه و DoD تأیید شد. |
| `2026-12-26` | `AM-P3-T05` (NetworkPlayerHealth) | `Keep` | `Assets/_Project/Scripts/Network/NetworkPlayerHealth.cs` (`SyncedCurrentHp`, `SyncedMaxHp`, `OnSyncedHealthChanged`) روی `Knight_FP.prefab` ذخیره و با `Debug: Deal 20 Server Damage` (`100 -> 80`) تأیید شد. |
| `2026-12-26` | `AM-P3-T06` (NetworkPlayerStatsSync) | `Fix` | کاربر گزارش داد `Synced Max Hp View` تغییر نکرد؛ `AM-P3-T06` برای بررسی و تأیید مجدد به `🟡` برگشت. کشف مهم: `PlayerUpgradeReceiver.debugTestCard` روی `Card_SpecialAbility.asset` ست شده است (که HP را تغییر نمی‌دهد!). |
| `2026-12-26` | `AM-P3-T06` (Re-verify DoD) | `Keep` | پس از تست با کارت/استت واقعی، سینک `Auth Max Hp View` و `Synced Max Hp View` توسط کاربر تأیید شد (`✅ Done`). |
| `2026-12-26` | `AM-P3-T07` (NetworkPvPCombat) | `Keep` | فیلتر `ShouldApplyLocalDamage` در `MeleeAttack.cs` (بدون وابستگی به NGO) و `NetworkPvPCombat.cs` روی `Knight_FP.prefab` ذخیره و DoD تأیید شد. |
| `2026-12-26` | `AM-P3-T08` (NetworkDuelEndHandler) | `Keep` | `Assets/_Project/Scripts/Network/NetworkDuelEndHandler.cs` (تشخیص برنده/باخت/Draw در `LateUpdate` + `EnterUiMode(true)`) روی `MatchManager` اضافه و DoD تأیید شد. |
| `2026-12-26` | `AM-P3-T09` (NetworkRematchController) | `Keep` | **پایان کامل بلوک A1 (`T01..T09`)!** `NetworkRematchController.cs` (ریست کامل `RuntimeStats`، `100/100 HP`، کارت‌ها، `Progress`، `SecondWind`، بازگشت به آرنای موج و فاز `Waves`) روی `MatchManager` تأیید شد. |
| `2026-12-26` | `PLAN_GANTT Conflict Fix` | `Fix` | کانفلیکت Git در خطوط `19–29` فایل `PLAN_GANTT.md` بدون حذف هیچ تسکی برطرف شد (`AM-P3-T10`, `KM-P3-T05`, `SYNC-P1 ✅`, `SYNC-P2 🟡`). |
| `2026-12-26` | `AM-P3-T10` (Block Input Action) | `Keep` | اکشن `Block` (`<Mouse>/rightButton`, GUID یکتا) به `PlayerInputActions.inputactions` اضافه و تأیید شد (۶ اکشن سالم). |
| `2026-12-26` | `AM-P3-T11` (MeleeComboState) | `Keep` | `MeleeComboState.cs` (`1.0x → 1.0x → 1.4x`, `comboResetTime = 0.9s`) و اتصال اختیاری در `MeleeAttack.cs` روی `Knight_FP.prefab` تأیید شد. |
| `2026-12-26` | `AM-P3-T12` (3-Arc Sword Swing) | `Keep` | `SwordSwingFeedback.cs` به ۳ قوس متمایز (`Right→Left`, `Left→Right Back-Slash`, `Heavy Overhead Slam`) ارتقا یافت و DoD تأیید شد. |
| `2026-12-27` | `AM-P3-T13` (PlayerBlockParry) | `Keep` | `PlayerBlockParry.cs` (`Block -75%`, `Parry 0.22s = 0%`, ضداسپم `0.35s`, هوک `OnParryActiveChanged`) روی `Knight_FP.prefab` تأیید شد. |
| `2026-12-27` | `AM-P3-T14` (Wire Net Block/Parry) | `Keep` | `NetworkPvPCombat` (`SyncedIsBlocking` + `Parry` + `ApplyStaggerRpc 0.6s`)، `MeleeAttack` (گارد `IsBlocking`/`IsStaggered`)، `SwordSwingFeedback` (ژست گارد افقی) و `NetworkKnightOwner` تأیید شدند. |
| `2026-12-27` | `AM-P3-T15` (MeleeKnockback) | `Keep` | `MeleeKnockback.cs` (پس زدن ایمن `0.9m` عادی / `1.8m` Heavy با چک دیوار و سینک PvP روی `IsOwner`) روی `Knight_FP.prefab` تأیید شد. |
| `2026-12-27` | `AM-P3-T16` (ImpactCameraJuice) | `Keep` | **پایان کامل بلوک A2 (`T10..T16`)!** `ImpactCameraJuice.cs` (لرزش میکرو متناسب روی `PlayerCamera.localPosition` + `Weapon Hitstop 35ms/45ms` محلی بدون `Time.timeScale = 0`) تأیید شد. |
| `2026-12-27` | `AM-P3-T17` (NetworkRemoteVisualSync) | `Keep` | `NetworkRemoteVisualSync.cs` (فلش قرمز/آبی/طلایی Parry `#FFB800` + تنت گارد از `SyncedIsBlocking` با `MaterialPropertyBlock`) روی `Knight_FP.prefab` تأیید شد. |
| `2026-12-27` | `AM-P3-T18` (PlayerColorIdentity) | `Keep` | `PlayerColorIdentity.cs` (`P1 = Mat_Can_Classic #44FF1A`, `P2 = Mat_Can_Blue #00B4FF` با `sharedMaterial`) روی `Knight_FP.prefab` ذخیره و در Game View تأیید شد. |
| `2026-12-27` | `AM-P3-T19` (WaitingRoomDummy) | `Keep` | `WaitingRoomDummy.cs` روی `WaitingDummySlot_A`/`B` با نمونه `TrainingDummy.prefab` در `Arena_Combat.unity` ذخیره و DoD (ظاهر فقط در `WaitingForOpponent` + ریست ۱ ثانیه‌ای) تأیید شد. |
| `2026-12-27` | `Phase 4 Expansion` (AM + KM) | `Keep` | طبق درخواست کاربر، **۳۶ میکروتسک فاز ۴ (Beta)** (`18` AM + `18` KM + `SYNC-P4`) همراه کاتالوگ است‌های رایگان تأییدشده (`KayKit CC0`, `ithappy Horse`, `Poly Pizza`/`Sketchfab` Cans, `Kenney CC0 Audio`, `OpenGameArt CC0`, `Asset Store VFX/Anims`) در `docs/PHASE_4_TASKS.md` و `docs/PLAN_GANTT.md` اضافه شد. `CURRENT_TASK_AMIRMAHDI` همچنان روی `AM-P3-T20` باقی ماند. |
| `2026-12-27` | `NPC_Horseman.prefab Fix` | `Fix` | دو خط جاافتاده `m_GameObject` در `Transform &930301` (`HorseHead`) و `Transform &930501` (`RiderVisor`) داخل `NPC_Horseman.prefab` برطرف شد. |
| `2026-12-27` | `AM-P3-T20 Defer → AM-P4-T01` | `Fix` | طبق دستور صریح کاربر، `AM-P3-T20` موقتاً به `⏭️ Deferred` رفت (قبل از `SYNC-P3` اجرا خواهد شد) و `CURRENT_TASK_AMIRMAHDI` روی `AM-P4-T01` قرار گرفت. |
| `2026-12-27` | `AM-P4-T01` (KayKit Adventurers) | `Keep` | `KayKit_Adventurers_2.0_FREE` (`CC0 1.0`) در `Assets/_Project/ThirdParty/KayKit_Adventurers/` اکسترکت، در Unity 6 ایمپورت و در `CREDITS.md` ثبت شد. |
| `2026-12-28` | `AM-P4-T02` (3D Knight BodyVisual) | `Keep` | `Knight.fbx` جایگزین کپسول `BodyVisual` شد، `PlayerColorIdentity` با `Preserve Body Texture` و `TeamRing` (`Mat_Can_Classic #44FF1A` برای P1 و `Mat_Can_Blue #00B4FF` برای P2) اصلاح و DoD تأیید شد. |
| `2026-12-28` | `AM-P4-T03` (3D SwordVisual) | `Keep` | شمشیر سه‌بعدی `KayKit` داخل `SwordVisual` (`Scale 1,1,1`) جایگزین و DoD تأیید شد. یادداشت پولیش: موقع دفاع، `Guard Position Offset` جلوتر و کمی چپ‌تر تنظیم شود (`Z` مثبت، نه منفی). |
| `2026-12-28` | `AM-P4-T04` (ShieldGuardVisual) | `Keep` | `ShieldGuardVisual.cs` + `ShieldPivot` (سپر KayKit پایین-چپ با لگد و فلش طلایی Parry `#FFB800`) + اصلاح `Guard Position Offset` شمشیر تأیید شد. |
| `2026-12-28` | `AM-P4-T05` (Arena Asset Swap) | `Fix` | کاربر `KayKit Dungeon` را بیش از حد کارتونی دانست و **`Modular Arenas` (Loafbrr, ID `376424`, Free/URP)** را انتخاب کرد. `CREDITS.md`، `PHASE_4_TASKS.md` و `PLAN_GANTT.md` به‌روزرسانی شدند. |
| `2026-12-28` | `AM-P4-T05` (Center_PvP_Arena Decor) | `Keep` | `Modular Arenas` در `Assets/LoafbrrAssets/ModularArena/` ایمپورت، دکور `Center_PvP_Arena/Visuals` چیده و DoD تأیید شد. |
| `2026-12-28` | `AM-P4-T06` (Arena A/B Decor) | `Keep` | `Arena_A/Visuals` و `Arena_B/Visuals` با `Modular Arenas` و نشانه اسپاون‌ها دکور و در `Arena_Combat.unity` تأیید شدند. |
| `2026-12-29` | `AM-P4-T07` (URP Global Volume) | `Keep` | **پایان کامل بلوک A1 (`T01..T07`)!** تیک `Post Processing` روی `PlayerCamera` (`Knight_FP.prefab`) و `Global Volume` (`ACES`, `Bloom`, `Vignette`, `Color Adjustments`) تأیید شدند. |
| `2026-12-29` | `AM-P4-T08` (Combat SFX & VFX Packs) | `Keep` | `Kenney Impact Sounds`/`RPG Audio` (`CC0 1.0`) و بسته VFX مبارزه ایمپورت و DoD تأیید شد. |
| `2026-12-29` | `AM-P4-T09` (SwordTrailAndGlow) | `Keep` | `SwordTrailAndGlow.cs` (`TrailRenderer` سفید/آبی روی عادی، طلایی `#FFB800` پهن‌تر روی Heavy، و درخشش `Block/Parry` روی تیغه در Game View) تأیید شد. |
| `2026-12-29` | `3 Multiplayer Bugs Fix` | `Fix` | حذف ۷ فراخوانی `.action.Disable()` روی `InputActionReference` مشترک در ۶ اسکریپت (`CursorController`, `FirstPersonLook`, `FirstPersonMotor`, `PlayerDash`, `MeleeAttack`, `PlayerBlockParry`) + افزودن `EnsureLocalCursorLockedForDuel()` در `PvPDuelCountdown.cs` + اتصال شمشیر/سپر روی `BodyVisual` حریف تأیید شد. |
| `2026-12-29` | `AM-P4-T10` (CombatVfxSpawner) | `Keep` | `CombatVfxSpawner.cs` با ۴ Prefab واقعی `Travis Game Assets` (`Hit_01`, `Hit_02`, `Guard_01`, `Hit_04`) و پاکسازی خودکار روی `Knight_FP.prefab` تأیید شد. |
| `2026-12-29` | `AM-P4-T11` (CombatSfxPlayer) | `Keep` | `CombatSfxPlayer.cs` با ۲۵ کلیپ واقعی Kenney `CC0` متصل‌شده مستقیم روی `Knight_FP.prefab` (با تنوع Pitch `±8%`) تأیید شد. |
| `2026-12-29` | `AM-P4-T12` (Custom SFX & FootstepSfx) | `Keep` | ۲۳ فایل صوتی رئالیستیک اختصاصی (`44.1 kHz mono .wav`) در `Assets/_Project/Audio/Generated_SFX/` ساخته و جایگزین Kenney در `CombatSfxPlayer` شدند (صدای نرم بالا آوردن سپر جدا از کلنگ فلزی برخورد + whoosh بریدن هوا). `FootstepSfx.cs` ساخته و DoD تأیید شد. |
| `2026-12-29` | `AM-P4-T13` (MainAudioMixer & Track A Routing) | `Keep` | `MainAudioMixer.mixer` (`Master`/`SFX`/`Music` + `MasterVolume`/`SfxVolume`/`MusicVolume`) ساخته شد و `outputMixerGroup`/`SetMixerGroup` روی `CombatSfxPlayer.cs` و `FootstepSfx.cs` اضافه و DoD تأیید شد. |
| `2026-12-29` | `AM-P4-T14` (SecondWindVfxAudio) | `Keep` | **پایان کامل بلوک A2 (`T08..T14`)!** `SecondWindVfxAudio.cs` (موج شعاعی `#44FF1A` با متریال مشترک + گارد PvP) و صدای اختصاصی `sfx_second_wind_revive.wav` ساخته و DoD تأیید شد. |
| `2026-12-29` | `AM-P4-T15` (BALANCE_TABLE.md) | `Keep` | ممیزی ریاضی `DPS`/`TTK` با اعداد واقعی Assetها در `docs/BALANCE_TABLE.md` ثبت و DoD تأیید شد. کشف کلیدی: `Aggro` فعلی در `0.93s` (`3 hits`) ذوب می‌کند؛ پیشنهاد `maxHp 100→150`, `attackDamage 20→18`, `attackSpeed 1.5→1.35`, `combo[2] 1.4→1.35`. |
| `2026-12-29` | `AM-P4-T16` (Apply Balance Data) | `Keep` | اعداد بالانس بدون دستکاری کد C# روی `DefaultKnightStats.asset` (`150 / 18 / 1.35`) و `Knight_FP.prefab` (`comboMultipliers[2] = 1.35` + هم‌ترازی پیش‌فرض‌های `HealthComponent`/`RuntimePlayerStats`) اعمال و DoD تأیید شد. |
| `2026-12-29` | `AM-P4-T17` (Perf Audit + Audio Polish) | `Keep` | تبدیل `line.material` → `line.sharedMaterial` در `SecondWindVfxAudio.cs` (صفر نشت VFX/Material/AudioSource) + بازسازی گرم ۱۲ کلیپ صوتی با Pink Noise/Biquad Sweep (`Footsteps` نرم `225Hz/-18dB`, `Light Swings` بدون صدای کاغذ `642Hz/-10.5dB`, `Heavy` پرحجم‌تر `520Hz/-5dB`, `Dash` موج هوا `427Hz/-8.5dB`) + تفکیک `heavySwingVolume` و اصلاح `FootstepSfx.volume` (`0.884 → 0.35`) تأیید شد. |
| `2026-12-29` | `Phase 5 Planning` (AM + KM) | `Keep` | طبق درخواست صریح کاربر، **۲۸ میکروتسک فاز ۵** (`14` AM + `14` KM + `SYNC-P5`) شامل ابیلیتی‌های خاص مانستر (`Burn`, `Slow`, `Lifesteal`, `ShieldBreaker` از `GDD 3.F`)، آموزش بدون متن، `Input Buffer`، `StatusBadgeHud` و Cut-Line در `docs/PHASE_5_TASKS.md` ثبت شد (`CURRENT_TASK_AMIRMAHDI` همچنان `AM-P4-T18`). |
| `2026-12-29` | `AM-P4-T18` (Track A Phase 4 Beta End) | `Keep` | **پایان کامل Phase 4 شاخه امیرمهدی (`Track A` — ۱۸/۱۸ ✅)!** تست آنلاین ۲ نفره (`Editor + Windows Build`) با مدل‌های `KayKit`، دکور `Modular Arenas`، Post-Processing، VFX، صداهای گرم بازسازی‌شده، بالانس `150/18/1.35` و `3× Rematch` تأیید شد. هر دو Track A و Track B آماده **`SYNC-P4`** هستند. |
| `2026-12-29` | `Phase 5 Pivot` (Capsule 2-Arm + Skills `1/2/3`) | `Fix` | طبق درخواست صریح کاربر، فاز ۵ بازنویسی شد: حذف مش بی‌انیمیشن `KayKit Knight` و بازگشت به **کپسول تمیز رنگی با ۲ دست مفصلی و انیمیشن کدی** + **۳ مهارت فعال روی کلیدهای `1/2/3`** (`Dash Thrust`, `Whirlwind Spin`, `Leap Slam`) با اعداد پایدار در `docs/BALANCE_TABLE.md` بخش ۸ و نقشه `docs/PHASE_5_TASKS.md`. |
| `2026-12-29` | `AM-P5-T01` (KnightCapsuleRigBuilder) | `Keep` | `KnightCapsuleRigBuilder.cs` (کپسول رنگی + `Visor` + `Crest` + ۲ دست مفصلی + شمشیر و سپر کدی + `SpinPivot` بدون Collider) و `SetTargetRenderers` در `PlayerColorIdentity`/`NetworkRemoteVisualSync` تأیید شدند. |
| `2026-12-29` | `AM-P5-T02` (KnightProceduralAnimator + Saved Rig Fix) | `Keep` | `KnightProceduralAnimator.cs` ساخته شد؛ `KnightCapsuleRigBuilder.cs` اصلاح شد تا `buildOnAwake = false` باشد و از متریال‌های واقعی `Assets/_Project/Materials/` استفاده کند (حفظ دائمی تغییرات دستی دست‌ها داخل Prefab). DoD تأیید شد. |
| `2026-12-29` | `AM-P5-T03/T04` (Skill1/2/3 Inputs + SwordSkillSpec) | `Keep` | اکشن‌های `Skill1/2/3` (`1`/`2`/`3`) در `PlayerInputActions.inputactions` و `SwordSkillSpec.cs` (اعداد کامل `BALANCE_TABLE.md` بخش ۸ + ۶ افکت شمشیر) ساخته و DoD تأیید شدند. |
| `2026-12-29` | `Match Format Lock (Best-of-3 / Max 9 Waves)` | `Keep` | ساختار مچ قفل شد: **بعد از هر ویو کارت رایگان استت (`HP/DMG/AS/MS`)** → بعد از هر ۳ ویو **شاپ امن بدون دمیج PvP** (خرید اسپشیال ابیلیتی `1/2/3` و افکت‌های شمشیر با قوطی کلاسیک) → دوئل **`First to 2 Points`** (**حداکثر ۹ ویو**). |
| `2026-12-29` | `Phase 5 Core Code Complete` | `Keep` | هر ۵ سیستم کلیدی فاز ۵ ساخته و با نام متد/namespace واقعی چک شدند: `SwordEnchantSystem.cs` (۶ افکت + هاله تیغه + VFX اختیاری)، `NetworkSkillSync.cs` (سینک آنلاین `1/2/3` و افکت‌ها + گارد ضددمیج منطقه امن)، `SkillCooldownHud.cs` (نوار HUD بدون است خارجی)، `PreDuelSafeShopZone.cs` (دکه امن `[E]` خرید مهارت/افکت با قوطی کلاسیک)، و `BestOfThreeMatchTracker.cs` (۲ از ۳ / سقف ۹ ویو). |
| `2026-12-29` | `ShopkeeperNpc + PreDuelSafeHub (60s)` | `Keep` | `ShopkeeperNpc.cs` (چرخش به سمت بازیکن + لیست عمودی کامل ۹ آیتم با توضیحات، کول‌داون و وضعیت خرید) و `PreDuelSafeHubController.cs` (اتاق امن بدون امکان حمله + تایمر `60s` + تلپورت خودکار به `Center_PvP_Arena`) ساخته و DoD تأیید شد. |
| `2026-12-25` | `KM-P1-T16..T20` (Track B Phase 1 End) | `Keep` | **پایان کامل Phase 1 شاخه کامران (`Track B` — ۲۰/۲۰):** `LootDropper`، `UI_Sandbox` + `UpgradeCardView`، `DraftPanelUI`، و `WaveSpawner` (حلقه ۱→۲→۳ + ایونت‌ها) همگی تأیید شدند. |
| `2026-12-26` | `KM-P2-T01` (Health + Flash on NPCs) | `Keep` | کامپوننت‌های `HealthComponent` (`100`/`60`) و `HitFlashFeedback` (`80ms` سفید) روی `TrainingDummy.prefab` و `NPC_Basic.prefab` وصل و تأیید شدند. |
| `2026-12-26` | `KM-P2-T02` (EnemyUnit) | `Keep` | `EnemyUnit.cs` (`ApplyStats`, `OnEnemyDied`, اتصال `HealthComponent` و `LootDropper`) ساخته و با تست ۳ ضربه‌ای روی `NPC_Basic` تأیید شد. |
| `2026-12-26` | `KM-P2-T03` (EnemyChaseAI) | `Keep` | `EnemyChaseAI.cs` (تعقیب روی صفحه `XZ`، چرخش حول `Y`، توقف در `attackRange` و تراز ارتفاع کف) ساخته و تأیید شد. |
| `2026-12-26` | `KM-P2-T04` (EnemyMeleeAttack) | `Keep` | `EnemyMeleeAttack.cs` (تلگراف `0.35s` + ضربه `IDamageable` + کول‌داون `AttackInterval`) ساخته و با تست اصابت (`12` دمیج روی `TrainingDummy`) و جاخالی حین تلگراف تأیید شد؛ همچنین مارجین توقف `0.02m` در `EnemyChaseAI.cs` برای جلوگیری از قفل اعشار `float32` اعمال شد. |
| `2026-12-26` | `KM-P2-T05` (NPC_Basic Wiring) | `Keep` | ۴ کامپوننت `EnemyUnit`، `EnemyChaseAI`، `EnemyMeleeAttack` و `LootDropper` روی `NPC_Basic.prefab` متصل و ذخیره شدند و چرخه کامل تعقیب تا مرگ و دراپ ۲ قوطی کلاسیک تأیید شد. |
| `2026-12-26` | `KM-P2-T06` (CanPickupCollector) | `Keep` | `CanPickupCollector.cs` (جلوگیری از double-collect، فیلتر فقط دارندگان `CurrencyWallet` و Magnet `2.5m`) ساخته و روی ریشه `Pickup_MonsterCan_Classic.prefab` ذخیره و تأیید شد. |
| `2026-12-26` | `KM-P2-T07` (CurrencyWallet Death Penalty) | `Keep` | متد `ApplyDeathPenalty(float fraction)` به `CurrencyWallet.cs` اضافه و با تست `12 → 9` (کسر `3` قوطی) تأیید شد. |
| `2026-12-26` | `KM-P2-T08` (WaveSpawner OnEnemyDied) | `Keep` | `WaveSpawner.cs` به `playerTarget`، `ApplyStats` و `EnemyUnit.OnEnemyDied` متصل شد و اسپاون ۳ دشمن، حرکت به سمت هدف و شروع موج بعدی پس از مرگ هر ۳ دشمن تأیید شد. |
| `2026-12-26` | `KM-P2-T09` (DraftCardSelector) | `Keep` | `DraftCardSelector.cs` (انتخاب ۳ کارت غیرتکراری با `Fisher-Yates` و مستقل از UI) ساخته و با تست ۱۰۰ باره روی ۵ کارت واقعی تأیید شد. |
| `2026-12-26` | `KM-P2-T10` (DraftPanelUI + Placeholder) | `Keep` | `DraftPanelUI.cs` به `DraftCardSelector` متصل شد، برچسب `+5 Classic Cans (Placeholder)` روی `UpgradeCardView`/`Card_SpecialAbility` تنظیم شد و چیدمان پنل در `UI_Sandbox.unity` با ۵ کارت تست و تأیید شد. |
| `2026-12-26` | `KM-P2-T11` (WaveDraftFlowController) | `Keep` | `WaveDraftFlowController.cs` (ماشین وضعیت `W1→D1→W2→D2→W3→D3→OnAllWavesCompleted` + `OnDraftOpened`/`OnDraftClosed` + `ResetFlow`) ساخته و کل چرخه در `UI_Sandbox.unity` تأیید شد. |
| `2026-12-26` | `KM-P2-T12` (WaveHudUI + Prefab) | `Keep` | `WaveHudUI.cs` و `WaveHudUI.prefab` (`HP`، `Wave X/3`، `Cans` و `Opponent Wave`) ساخته، در `UI_Sandbox.unity` چیدمانشان در `720p`/`1080p` بررسی و با تست نمونه AC تأیید شد. |
| `2026-12-26` | `KM-P2-T13` (Second Wind Banner) | `Keep` | بنر نیمه‌شفاف `RespawnBannerPanel` (`Respawning in 3...` + `-25% Cans`) و متدهای `ShowRespawnCountdown`/`HideRespawnCountdown` به `WaveHudUI` اضافه و تأیید شدند. |
| `2026-12-26` | `KM-P2-T14` (Track B Phase 2 End) | `Keep` | **پایان کامل Phase 2 شاخه کامران (`Track B` — ۱۴/۱۴):** `WaveHudBinder.cs` ساخته شد و کل چرخه واقعی `Wave 1→2→3` + AI + دراپ قوطی + جمع‌آوری + Draft + HUD زنده در `UI_Sandbox.unity` بدون خطا و با رسیدن به `OnAllWavesCompleted` تأیید شد. |
| `2026-12-26` | `KM-P3-T01` (ShopItemData SO) | `Keep` | `ShopItemData.cs` با قیمت، سقف خرید، `UpgradeStatType`، `MonsterCanColor` و `CreateAssetMenu` ساخته و در Unity تأیید شد. |
| `2026-12-26` | `KM-P3-T02` (5 Shop Item Assets) | `Keep` | ۵ فایل آیتم شاپ در `Assets/_Project/Data/Shop/` (`Red 8`، `Gold 10`، `Blue 10`، `Silver 8`، `Purple 15`) مطابق `GDD 3.D` و رنگ‌های `STYLE_BIBLE.md` ساخته و تأیید شدند. |
| `2026-12-26` | `KM-P3-T03` (ShopItemView) | `Keep` | `ShopItemView.cs` و `ShopItemView.prefab` ساخته شدند و هر ۳ حالت `Affordable`، `CannotAfford (5 Cans)` و `SoldOut` در `UI_Sandbox.unity` تأیید شدند. |
| `2026-12-26` | `KM-P3-T04` (ShopPanelUI) | `Keep` | `ShopPanelUI.cs` و چیدمان ۵ آیتم شاپ با موجودی و دکمه `READY FOR DUEL` در `UI_Sandbox.unity` در هر دو رزولوشن `720p`/`1080p` تست و تأیید شدند. |
| `2026-12-27` | `KM-P3-T05` (ShopTransactionController) | `Keep` | `ShopTransactionController.cs` (اعتبارسنجی Stock، کسر قوطی با `TrySpend`، اعمال بونوس روی `RuntimePlayerStats` و `ResetShopStock`) ساخته و با خرید `Red 8` از `10` (`→ 2` قوطی و `100 → 130` HP) تأیید شد. |
| `2026-12-27` | `KM-P3-T06` (WaitingForOpponentUI) | `Keep` | `WaitingForOpponentUI.cs` و بنر جمع‌وجور بالا-وسط صفحه در `UI_Sandbox.unity` ساخته و با تست‌های وضعیت حریف (`Wave 2/3` → `In Shop` → `READY!`) تأیید شدند. |
| `2026-12-27` | `KM-P3-T07` (MainMenuUI) | `Keep` | `MainMenuUI.cs` (کاملاً Canvas-محور بدون `OnGUI`) و `MainMenuPanel` در `UI_Sandbox.unity` ساخته و با تست کد خالی، ضد دوبار کلیک (`Busy`)، `Mute` و `Quit` تأیید شدند. |
| `2026-12-27` | `KM-P3-T08` (LobbyRoomUI) | `Keep` | `LobbyRoomUI.cs` و `LobbyRoomPanel` در `UI_Sandbox.unity` ساخته و با تست کپی کلیپ‌بورد (`MK7X92`)، فعال شدن `START MATCH` با ۲ بازیکن برای هاست و مخفی شدن در نمای کلاینت تأیید شدند. |
| `2026-12-27` | `KM-P3-T09` (PauseMenuUI) | `Keep` | `PauseMenuUI.cs` (بدون دستکاری `Time.timeScale`) و `PauseMenuPanel` در `UI_Sandbox.unity` ساخته و با اسلایدر `Volume`، بازگشت دقیق صدا بعد از `Mute/Unmute` و `Resume/Esc/Leave` تأیید شدند. |
| `2026-12-27` | `KM-P3-T10` (DuelHudUI) | `Keep` | `DuelHudUI.cs` (۵ عنصر: Crosshair، `MY HP`، `OPPONENT HP` با نشانگر رنگ حریف، `DASH` و `3-2-1-FIGHT!`) و `DuelHudPanel` در `UI_Sandbox.unity` ساخته و در `720p`/`1080p` به همراه `SetOpponentHp(60, 125) -> 48%` تأیید شدند. |
| `2026-12-27` | `KM-P3-T11` (WinnerScreenUI) | `Keep` | `WinnerScreenUI.cs` و `WinnerScreenPanel` در `UI_Sandbox.unity` ساخته و هر ۳ حالت `VICTORY`/`DEFEAT`/`DRAW` به همراه وضعیت انتظار `REMATCH` و دکمه `MAIN MENU` تأیید شدند. |
| `2026-12-27` | `KM-P3-T12` (AudioVolumeController) | `Keep` | `AudioVolumeController.cs` (ذخیره `MasterVolume` با پیش‌فرض `0.8f` و `IsMuted` در `PlayerPrefs`) روی `Canvas` اضافه و همگام‌سازی بین `MainMenuUI`/`PauseMenuUI` به همراه حفظ مقدار `0.4` بعد از خروج و اجرای مجدد Play Mode تأیید شد. |
| `2026-12-27` | `KM-P3-T13` (WaveHudUI Phase Switch) | `Keep` | متدهای `SetOpponentStatusText`، `SetVisible` و جابه‌جایی بدون هم‌پوشانی با `DuelHudUI` (`ApplyMatchPhase`) به `WaveHudUI.cs` اضافه و در `UI_Sandbox.unity` با تست وضعیت `In Shop`/`Ready!` و سوئیچ به `PvP` تأیید شدند. |
| `2026-12-27` | `KM-P3-T14` (7 Phase 3 UI Prefabs) | `Keep` | هر ۷ پنل UI فاز ۳ (`MainMenuUI`, `LobbyRoomUI`, `ShopPanelUI`, `WaitingForOpponentUI`, `PauseMenuUI`, `DuelHudUI`, `WinnerScreenUI`) به‌صورت Prefab مستقل و بدون هیچ رفرنس `Missing` در `Assets/_Project/Prefabs/UI/` ساخته و در `UI_Sandbox.unity` + Canvas خالی تأیید شدند. |
| `2026-12-27` | `KM-P3-T15` (Responsive 720p/1080p) | `Keep` | هر ۷ Prefab روی `CanvasScaler (1920×1080, Match 0.5)` در هر دو رزولوشن `1280×720` و `1920×1080` تست و با حفظ تناسب و بدون بریدگی متن یا هم‌پوشانی دکمه تأیید شدند. |
| `2026-12-27` | `KM-P3-T16` (Phase 3 UI E2E Flow) | `Keep` | **پایان کامل بخش `Must` بلوک B1:** `Phase3UiFlowTester.cs` به `UI_Sandbox.unity` اضافه و کل چرخه واقعی `MainMenu → Lobby → WaveHUD (20 Cans) → Shop (خرید ارتقا) → Waiting → DuelHUD (3-2-1-FIGHT!) → VICTORY → Rematch` بدون حتی یک `NullRef` تأیید شد. |
| `2026-12-27` | `KM-P3-T17` (Multi-Enemy WaveConfig) | `Keep` | `WaveConfig.cs` (`WaveEnemyEntry` با حفظ سازگاری عقب‌رو) و `WaveSpawner.cs` ارتقا یافتند و هر دو تست `Wave_01` قبلی و ویو ترکیبی `2 + 1` با صدور `OnWaveCleared` پس از مرگ هر ۳ دشمن تأیید شدند. |
| `2026-12-27` | `KM-P3-T18` (FireballProjectile) | `Keep` | `FireballProjectile.cs` (`9 m/s`, `4s`, تخریب با مانع، دمیج تک‌باره و متد `Deflect` + اتصال خودکار به `Perfect Parry`)، `Mat_Fireball.mat` و `Projectile_Fireball.prefab` ساخته و تست شدند (`Deflected=True`, `21.0 dmg`). |
| `2026-12-27` | `KM-P3-T19` (EnemyRangedAI) | `Keep` | `EnemyRangedAI.cs` (فاصله `6–10m`، تلگراف `0.6s`، کایت/عقب‌رفتن حین شارژ و قفل جهت برای جاخالی با Dash)، `EnemyStats_Ranged.asset` و `NPC_Ranged.prefab` ساخته و تأیید شدند. |
| `2026-12-27` | `KM-P3-T20` (Horseman 2-Phase) | `Keep` | `HorsemanMount.cs`، `NPC_Horseman.prefab`، `EnemyStats_Horse.asset` و `EnemyStats_Rider.asset` ساخته و با `WaveSpawner` تأیید شدند: مرگ اسب ۲ قوطی کلاسیک می‌اندازد، `NPC_Rider` روی زمین ظاهر می‌شود و `OnWaveCleared` فقط پس از مرگ `Rider` شلیک می‌شود. |
| `2026-12-27` | `KM-P3-T21` (Wave_01..03 Balance) | `Keep` | `Wave_01..03.asset` با چیدمان ۳ تایپ دشمن (`W1: 3 Basic`, `W2: 3 Basic + 2 Ranged`, `W3: 1 Horseman + 2 Basic + 1 Ranged`) و مجموع اقتصاد `26 Cans` در Inspector تأیید شدند. |
| `2026-12-27` | `KM-P3-T22` (Track B Phase 3 End) | `Keep` | **پایان کامل Phase 3 شاخه کامران (`Track B` — ۲۲/۲۲):** تست کامل موج‌های ۱ تا ۳ با هر ۳ تایپ دشمن (`Basic`, `Ranged`, `Horseman` دو فازی)، دراپ و جذب ۲۶ قوطی، `DraftPanelUI` و شلیک `OnAllWavesCompleted` فقط پس از مرگ `NPC_Rider` در `UI_Sandbox.unity` بدون هیچ `NullRef` یا Soft-Lock تأیید شد. |
| `2026-12-28` | `KM-P4-T01` (3D Soda Can Import) | `Keep` | مدل سه‌بعدی `Soda Can` اثر `jeremy` از Poly Pizza (`CC-BY`) با مقیاس `0.6035m` (`312` مثلث، بدون Collider) و ۳ متریال URP (`Rim`, `Body`, `Stripe`) در `Assets/_Project/ThirdParty/MonsterCan/` ایمپورت و در `CREDITS.md` ثبت و در Unity تأیید شد. |
| `2026-12-28` | `KM-P4-T02` (6 Can Color Variants) | `Keep` | ۶ متریال `Mat_CanModel_*` با پالت `STYLE_BIBLE.md` و Emission ارتقایافته (`~0.62–1.10`) به همراه `CanModelVariantBuilder.cs` و ۶ پریفب `CanModel_Classic..Purple.prefab` (با حفظ `Rim` و `Stripe` و بدون Collider) ساخته و در تست فاصله `15m` تأیید شدند. |
| `2026-12-28` | `KM-P4-T03` (3D Classic Pickup + Neon Aura) | `Keep` | `Pickup_MonsterCan_Classic.prefab` با مدل سه‌بعدی `CanModel_Classic` و هاله نئون سبز (`HaloRing`, `GlowLight`, `Sparkles` بدون `Collider` اضافه) ارتقا یافت و چرخش/شناوری + جذب و دریافت `+1 Classic Can` در `UI_Sandbox.unity` تأیید شد. |
| `2026-12-28` | `KM-P4-T04` (Card & Currency Sprites) | `Keep` | ۶ تصویر قوطی با شفاف‌سازی پس‌زمینه و یکسان‌سازی ابعاد (`768×1024`) در پوشه‌های `Assets/_Project/media/pics/cards/` به نام‌های `spr_card_attack_power.png`، `spr_card_attack_speed.png`، `spr_card_max_health.png`، `spr_card_move_speed.png`، `spr_card_special.png` و `spr_can_classic.png` با نوع `Sprite (2D and UI)` استانداردسازی و در Unity تأیید شدند. |
| `2026-12-28` | `KM-P4-T05` (Wire Card & Shop Icons) | `Keep` | هر ۶ اسپرِایت هم‌ست‌شده (شامل نسخه جدید `spr_card_max_health.png` بدون متن) به ۵ کارت `Card_*.asset`، ۵ آیتم `Shop_*.asset`، `ShopItemView` (`CanIcon` و `PriceCanIcon`)، `UpgradeCardView` و `WaveHudUI` با `Preserve Aspect = true` متصل و در `720p/1080p` تأیید شدند. |
| `2026-12-28` | `KM-P4-T06` (Skeletons & Horse Import) | `Keep` | بسته `KayKit Skeletons` (`CC0`) با `KayKitSkeletonUrpImporter.cs` + `Animals FREE` (`ithappy`) ایمپورت، هر دو در `CREDITS.md` ثبت و متریال URP آن‌ها بدون خطا تأیید شد (یادداشت مقیاس: اسکلت‌ها در `T07`/`T08` نسبت به اسب هم‌مقیاس می‌شوند). |
| `2026-12-28` | `KM-P4-T07` (Skeleton Minion & Mage NPCs) | `Keep` | `NPC_Basic.prefab` به `Skeleton_Minion` (+ `Skeleton_Blade`) و `NPC_Ranged.prefab` به `Skeleton_Mage` (+ `Skeleton_Staff`) با قد `1.90m`، `AC_SkeletonMinion`/`AC_SkeletonMage` (`Idle`/`Run`/`Attack`) و فلش قرمز `HitFlashFeedback` ارتقا یافتند و `Skeleton_Warrior` برای `T08` نگه داشته شد. |
| `2026-12-28` | `KM-P4-T08` (3D Horseman + Warrior Rider) | `Keep` | `NPC_Horseman.prefab` به اسب واقعی `ithappy` (`Horse_001` با `AC_HorseMount`) + سوارکار ثابت `Skeleton_Warrior` روی زین (`Y=1.34, Z=-0.08`) و فاز دوم `NPC_Rider.prefab` (`Skeleton_Warrior` با شمشیر و سپر) ارتقا و با رفع باگ کارت قرمز `PlayerUpgradeReceiver` و عبور فایربال `FireballProjectile` در Unity تأیید شدند. |
| `2026-12-28` | `KM-P4-T09` (UI SFX & Loop Music Import) | `Keep` | ۱۰۰ افکت `Kenney Interface Sounds (CC0)` (`DecompressOnLoad`, `ForceToMono`) و ۳ ترک موسیقی Loopable (`CC0` Juhani Junkala: `bgm_lobby_title_loop`, `bgm_waves_loop`, `bgm_pvp_boss_loop` با `Streaming` و `Vorbis 70%`) در `ThirdParty/Audio/` ایمپورت، در `CREDITS.md` ثبت و در Unity تأیید شدند. |
| `2026-12-28` | `KM-P4-T10` (MusicManager Crossfade) | `Keep` | `MusicManager.cs` و `MusicManager.prefab` با ۲ `AudioSource`، Crossfade نرم `0.8s` بین فازهای `MatchPhase`، Singleton ایمن در `Rematch` و اتصال به `WaveDraftFlowController` و `Phase3UiFlowTester` در `UI_Sandbox.unity` ساخته و تأیید شدند. |
| `2026-12-28` | `KM-P4-T11` (UiSfxPlayer & UI Sound Mix) | `Keep` | `UiSfxPlayer.cs` و `UiSfxPlayer.prefab` (پشتیبانی `PlayClick`, `PlayCardPick`, `PlayShopBuy`, `PlayErrorBuzz`, `PlayCountdownTick`, `PlayFightHorn`, `PlayVictory/Defeat/Draw`) به تمام پنل‌های UI و دکمه‌های غیرفعال شاپ متصل، و بالانس ولوم شمارش معکوس/خطا با موسیقی در Unity تأیید شدند. |
| `2026-12-28` | `KM-P4-T12` (Pickup, Death, Fireball & Horse VFX) | `Keep` | ۴ پریفب ذره‌ای URP (`VFX_CanPickup_Green`, `VFX_EnemyDeath_Bones`, `VFX_Fireball_Impact`, `VFX_HorseDeath_Dust`) با `VfxAutoDestroy.cs` و دنباله آتش `FireTrailVfx` روی `Projectile_Fireball` ساخته و در Unity تأیید شدند. |
| `2026-12-28` | `KM-P4-T13` (Telegraph & Floating Text Polish) | `Keep` | تلگراف هشدار نارنجی-قرمز با `MaterialPropertyBlock` در `EnemyMeleeAttack`، نور و پالس شارژ فایربال در `EnemyRangedAI`، و پاپ‌آپ سه‌بعدی `FloatingTextPopup.cs` (`-DMG` و `PARRY!` طلایی) در Unity تأیید شدند. |
| `2026-12-28` | `KM-P4-T14` (Monster Dark UI Polish Pass) | `Keep` | `Phase4UiPolishBuilder.cs` و رنگ‌بندی یکپارچه Monster Dark (`#0D0F0E`/`#131715`) + نئون سبز (`#44FF1A`) روی ۱۰ پریفب UI و `DraftPanel`، به‌همراه کادر رنگی پویا (`cardOutline`) در `UpgradeCardView`/`ShopItemView`/`WinnerScreenUI` در `720p`/`1080p` تأیید شدند. |
| `2026-12-28` | `KM-P4-T15` (AudioVolumeController Mixer & dB) | `Keep` | `AudioVolumeController.cs` به تبدیل لگاریتمی `20 * log10(max(0.0001, v))`، ذخیره/همگام‌سازی `Master/SFX/Music` در `PlayerPrefs`، پشتیبانی اختیاری از `MainAudioMixer` (تا زمان آماده شدن `AM-P4-T13`) + Fallback ایمن روی `MusicManager`/`UiSfxPlayer` ارتقا و با تست `Mute/Unmute Roundtrip` و `0.4` (`-8.0 dB`) تأیید شد. |
| `2026-12-28` | `KM-P4-T16` (Wave/Enemy/Shop Balance) | `Keep` | `EnemyStats_Rider.maxHp` از `90` به `60` (`3 hits`) تنظیم شد و ممیزی `Phase4BalanceAudit` در Unity با `TotalDrops=26 Cans` (`W1=6`, `W2=10`, `W3=10`) و خرید استاندارد ۲ آیتم شاپ (`Red+Gold=18`, `Gold+Blue=20`) تأیید شد. |
| `2026-12-28` | `KM-P4-T17` (CREDITS.md 100% License Audit) | `Keep` | تطبیق کامل ۱۰۰٪ پوشه‌های `Assets/_Project/ThirdParty/` (`MonsterCan` CC-BY، `KayKit_Skeletons` CC0، `100` فایل `UI_SFX` CC0، `3` ترک `Music` CC0)، `Assets/ithappy/Animals_FREE/` (Asset Store EULA) و `6` آیکون کارت (`media/pics/cards/`) در `CREDITS.md` با صفر فایل خارجی بی‌منبع تأیید شد. |
| `2026-12-28` | `KM-P4-T18` (Track B Phase 4 Beta End) | `Keep` | **پایان کامل Phase 4 شاخه کامران (`Track B` — ۱۸/۱۸):** ممیزی `Phase4BetaQaValidator` (`MissingScripts=0`, `AssetErrors=0`) به‌همراه تست کامل چرخه ۳ موج (`Skeleton_Minion`, `Skeleton_Mage`, `NPC_Horseman` دو فازی)، قوطی‌های ۳D با هاله سبز، آیکون کارت‌ها، VFX، موسیقی/UI SFX، بالانس و UI با تم Monster Dark در `720p`/`1080p` بدون باگ `P0`/`P1` تأیید شدند. |
| `2026-12-29` | `KM-P5-T01` (4 Special Ability Assets) | `Keep` | قرارداد پایه `SpecialAbilityType.cs` و `SpecialAbilitySpec.cs` در `Scripts/Core/` و ۴ فایل داده `Ability_Burn`، `Ability_Slow`، `Ability_Lifesteal` و `Ability_ShieldBreaker` در `Assets/_Project/Data/Abilities/` ساخته و در Unity Inspector تأیید شدند. |
| `2026-12-29` | `KM-P5-T02` (Draft Real Ability Cards + 1-Purple Rule) | `Keep` | فیلد `specialAbilitySpec` به `UpgradeCardData.cs` اضافه شد، `Card_SpecialAbility.asset` از `Placeholder` به `Monster Burn` تبدیل شد، ۳ کارت `Slow`/`Lifesteal`/`ShieldBreaker` ساخته و در `UI_Sandbox.unity` وصل شدند و `DraftCardSelector` برای نمایش تضمینی **۱ کارت بنفش تصادفی + ۲ کارت استاندارد** در `100/100` تست تأیید شد. |
| `2026-12-29` | `KM-P5-T03` (Purple Shop Item Real Burn) | `Keep` | فیلد `specialAbilitySpec` به `ShopItemData.cs` اضافه شد و `Shop_Purple_Special.asset` (`15 Cans`, سقف `1`) از `Placeholder` به `Purple Monster (Burn)` (`Burn: 8 DMG / 2s`) متصل به `Ability_Burn` ارتقا و در `UI_Sandbox.unity` تأیید شد. |
| `2026-12-29` | `KM-P5-T04` (Style Bible Ability Palette) | `Keep` | بخش ۵ در `docs/STYLE_BIBLE.md` (`v1.1`) با کد هگز ۴ ابیلیتی (`#FF5A1F`، `#33D6FF`، `#00FF88`، `#9D4EDD`)، رنگ هاله‌های سلاح/وضعیت و قانون کنتراست بج UI روی تم `Monster Dark` ثبت و تأیید شد. |
| `2026-12-29` | `KM-P5-T05` (Ability Badges on Card & Shop UI) | `Keep` | `AbilityBadgeStyleHelper.cs` ساخته و به `UpgradeCardView` و `ShopItemView` متصل شد؛ کپسول رنگی ابیلیتی (`BURN`/`SLOW`/`LEECH`/`BREAK`) با کنتراست خودکار متن و نوار رنگی در Draft و Shop در Unity تأیید شد. |
| `2026-12-29` | `KM-P5-T06` (ControlsHintOverlay Zero-Text Onboarding) | `Keep` | `ControlsHintOverlay.cs` و `ControlsHintOverlay.prefab` با ۴ چیپ (`WASD`/`LMB`/`RMB`/`SHIFT`) در پایین-وسط صفحه و محو خودکار پس از انجام هر ورودی + مخفی‌شدن آنی حین باز بودن منوها/Pause در `720p`/`1080p` در `UI_Sandbox.unity` تأیید شد. |
| `2026-12-29` | `KM-P5-T07` (Wave 1-3 Signposting & Spawn Beacon) | `Keep` | رویداد `OnWaveStarted` در `WaveSpawner`، لیست `ActivePickups` در `CanPickupCollector`، `UiModalGuard.cs` مشترک و `WaveSignpostUI.cs` (بنر کوتاه موج، حلقه راهنمای زمینی اولین اسپاون و فلش لبه صفحه) در `UI_Sandbox.unity` تأیید شدند. |
| `2026-12-29` | `KM-P5-T08` (StatusBadgeHud Active Ability & Debuffs) | `Keep` | `StatusBadgeHud.cs` ساخته و روی `WaveHudUI.prefab` و `DuelHudUI.prefab` متصل شد؛ همگام‌سازی خودکار ابیلیتی از Draft و Shop (`BURN`/`SLOW`/`LEECH`/`BREAK`) و پیش‌نمایش تایمر `Burn`/`Slow` برای خودت و حریف در Unity تأیید شدند. |
| `2026-12-29` | `KM-P5-T09` (Winner Shortcut R/Enter & Waiting Summary) | `Keep` | میانبر کیبورد `R`/`Enter` و برچسب `REMATCH [R]` در `WinnerScreenUI.cs` به همراه خلاصه زنده `Waves` و `Cans Left` در `WaitingForOpponentUI.cs` در `UI_Sandbox.unity` تأیید شدند. |
| `2026-12-29` | `KM-P5-T10` (UI Micro-Tween Juice) | `Keep` | `UiTweenJuice.cs` ساخته و به `DraftPanelUI`/`UpgradeCardView` (پاپ پله‌ای کارت‌ها)، `ShopItemView` (پالس خرید + لرزش افقی مجزا و رله کلیک روی دکمه‌های غیرفعال `NEED X`/`SOLD OUT`) و `DuelHudUI` (پالس `3-2-1-FIGHT!`) در `UI_Sandbox.unity` متصل و تأیید شد. |
| `2026-12-29` | `KM-P5-T11` (Balance Table Sec 8 — Special Abilities) | `Keep` | بخش ۸ در `docs/BALANCE_TABLE.md` با محاسبات دقیق `Burn`, `Slow`, `Lifesteal`, `ShieldBreaker` روی `DefaultKnightStats` (`150 HP`, `18 DMG`, `1.35 AS`, کامبو `1.0/1.0/1.35`) و تأیید نبود `Dominant Strategy` ثبت و تأیید شد. |
| `2026-12-29` | `KM-P5-T12` (NPC StatusEffectReceiver Burn & Slow) | `Keep` | `StatusEffectReceiver.cs` (`Burn` 2 DMG/0.5s + `Slow` 0.7× + رنگ `MaterialPropertyBlock`) ساخته و روی `NPC_Basic`, `NPC_Ranged`, `NPC_Horseman`, `NPC_Rider` و `TrainingDummy` نصب، و `Slow` به `EnemyChaseAI`/`EnemyRangedAI`/`EnemyAnimatorDriver` متصل شد؛ رفع تداخل مرج `NPC_Horseman.prefab` و پاس `Phase4BetaQaValidator` (`MissingScripts=0`, `AssetErrors=0`) + تست `Slow`/`Burn` در Unity تأیید شدند. |
| `2026-12-29` | `KM-P5-T13` (UI Contrast, BestFit & 720p/1080p Fit) | `Keep` | `BestFit` روی `ShopItemView`, `UpgradeCardView`, `WaitingForOpponentUI`, `StatusBadgeHud` و `WaveSignpostUI` + کلمپ پویا در `WaveSignpostUI.UpdateEdgeIndicator` تنظیم شد؛ پاک‌سازی تداخل قدیمی `ThirdParty.meta` (`CONFLICT_MARKERS=0`) و تست بدون بریدگی و تداخل در `1280×720` و `1920×1080` در Unity تأیید شد. |
| `2026-12-29` | `KM-P5-T14` (Track B Phase 5 End) | `Keep` | **پایان کامل Phase 5 شاخه کامران (`Track B` — ۱۴/۱۴):** ساخت `Phase5TrackBQaValidator.cs` (ممیزی استاتیک + تست زنده Play Mode با `MissingScripts=0` و `Errors=0`)، رفع تداخل فریم کلیک `DisabledButtonClickRelay` هنگام آخرین خرید شاپ در `ShopItemView.cs`، و تأیید چرخه کامل `ControlsHint → WaveSignpost → Draft → Shop → NPC Burn/Slow → StatusBadgeHud → Winner → Rematch` بدون `NullRef` در Unity. |
