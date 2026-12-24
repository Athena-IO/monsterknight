# گانت‌چارت خطی دوتیمی پروژه `MonsterKnight` (3D FPS — Online 2P)

این فایل **تنها منبع حقیقت (Single Source of Truth)** برای ترتیب اجرای تسک‌ها، وابستگی‌ها و تقسیم کار بین **امیرمهدی** و **کامران** است.
- سند طراحی بازی (v2.0): [GDD.md](./GDD.md)
- قالب استاندارد کارت تسک: [TASK_TEMPLATE.md](./TASK_TEMPLATE.md)
- قانون اجرای تک‌به‌تک: [AGENTS.md](../AGENTS.md)
- مشخصات قفل‌شده: **Unity 6 (`6000.5.2f1`)** | **PC (Windows)** | **3D First-Person** | **Online 2P رایگان (NGO + Unity Relay Join Code)** | **۲ آرنای مجزا → شاپ → دوئل 1v1 PvP مرکزی**
- **قاعده میکرو بودن (Atomic):** هر تسک دقیقاً **۱ خروجی مشخص** (۱ تصمیم / ۱ پکیج / ۱ اسکریپت / ۱ Prefab / ۱ تنظیم) است و معمولاً **۳ تا ۱۰ دقیقه** طول می‌کشد.

---

## نشانگر تسک‌های فعال (Active Task Pointers)

| مالک | تسک فعال فعلی | وضعیت |
|---|---|---|
| **امیرمهدی (Track A — FPS Controller / Combat / Online NGO+Relay / PvP)** | `COMPLETED (منتظر KM-P1-T20 برای SYNC-P1)` | `✅ Phase 1 Done` |
| **کامران (Track B — Waves / 3D NPCs / Monster Cans / Draft Cards / Shop UI)** | `CURRENT_TASK_KAMRAN: KM-P1-T15` | `🟡 Waiting Approval (Pre-Gate)` |
| **گیت مشترک (Integration Gate)** | `SYNC-P1` | `⬜ Locked (منتظر AM-P1-T22 و KM-P1-T20)` |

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
    P1["Phase 1<br/>3D FPS Core + NGO Relay Test<br/>22 AM + 20 KM + SYNC-P1"] --> P2["Phase 2<br/>3 Separate Waves + Drops + Draft"]
    P2 --> P3["Phase 3 (Alpha)<br/>Pre-Duel Shop + 1v1 PvP + Rematch"]
    P3 --> P4["Phase 4 (Beta)<br/>Monster Can Art, Viewmodel & Balance"]
    P4 --> P5["Phase 5<br/>Abilities, Juice & Polish"]
    P5 --> P6["Phase 6<br/>Online QA, Freeze & PC Build"]
```

---

## بخش اول (Track A): گانت‌چارت امیرمهدی — فاز ۱ (**۲۲ میکروتسک واقعی**)

### نمودار وابستگی خطی امیرمهدی (`AM-P1-T01` → `AM-P1-T22`)

```mermaid
flowchart TD
    A01["T01<br/>Death Rule"] --> A02["T02<br/>Folders"]
    A02 --> A03["T03<br/>Input Pkg"]
    A03 --> A04["T04<br/>NGO Pkg"]
    A04 --> A05["T05<br/>Relay Pkg"]
    A05 --> A06["T06<br/>UGS Link"]
    A06 --> A07["T07<br/>Input Asset"]
    A07 --> A08["T08<br/>PlayerStats"]
    A08 --> A09["T09<br/>Arena_A Floor"]
    A09 --> A10["T10<br/>Arena_A/B Walls"]
    A10 --> A11["T11<br/>Center PvP Arena"]
    A11 --> A12["T12<br/>Knight_FP Root"]
    A12 --> A13["T13<br/>FP Cam + Sword"]
    A13 --> A14["T14<br/>CursorController"]
    A14 --> A15["T15<br/>Mouse Look"]
    A15 --> A16["T16<br/>FP Motor"]
    A16 --> A17["T17<br/>IDamageable"]
    A17 --> A18["T18<br/>HealthComponent"]
    A18 --> A19["T19<br/>MeleeAttack"]
    A19 --> A20["T20<br/>Hit Feedback"]
    A20 --> A21["T21<br/>RelayHostJoin"]
    A21 --> A22["T22<br/>NetTest UI & 2P Check"]
    A22 --> S1["SYNC-P1"]
```

### جدول گانت‌چارت امیرمهدی (Track A — Phase 1)

| # | ID | میکروتسک (دقیقاً ۱ خروجی) | Prev | Depends On | Unlocks | SoD / DoD (خلاصه) | تخمین | اولویت | اسکیل | وضعیت |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | `AM-P1-T01` | نهایی کردن قاعده مرگ وسط ویو در `GDD.md` | `NONE` | `NONE` | `AM-P1-T02` | **SoD:** `GDD v2.0` • **DoD:** یک گزینه قطعی ثبت و از سؤالات باز خارج شده | 5m | `Must` | `game-ideation-pitch` | `✅ Done` |
| 2 | `AM-P1-T02` | ساخت فقط پوشه‌های Track A و `Core` داخل `Assets/_Project/` | `AM-P1-T01` | `AM-P1-T01` | `AM-P1-T03` | **SoD:** Unity باز • **DoD:** پوشه‌های `Player/Combat/Network/Match/Core/Prefabs/Player/Scenes` ساخته شده | 3m | `Must` | `game-architecture-coding` | `✅ Done` |
| 3 | `AM-P1-T03` | بررسی/نصب فقط پکیج `Input System` + تنظیم Active Input Handling | `AM-P1-T02` | `AM-P1-T02` | `AM-P1-T04` | **SoD:** Package Manager • **DoD:** `Input System` بدون ارور نصب و فعال است | 5m | `Must` | `game-architecture-coding` | `✅ Done` |
| 4 | `AM-P1-T04` | نصب فقط پکیج `Netcode for GameObjects (NGO)` | `AM-P1-T03` | `AM-P1-T02` | `AM-P1-T05` | **SoD:** بدون نوشتن کد • **DoD:** پکیج NGO بدون خطای کامپایل نصب شده | 5m | `Must` | `game-architecture-coding` | `✅ Done` |
| 5 | `AM-P1-T05` | نصب فقط پکیج `Unity Multiplayer Services` (یا `Relay` رایگان) | `AM-P1-T04` | `AM-P1-T04` | `AM-P1-T06` | **SoD:** NGO نصب شده • **DoD:** پکیج Relay بدون ارور کامپایل نصب شده | 5m | `Must` | `game-architecture-coding` | `✅ Done` |
| 6 | `AM-P1-T06` | اتصال پروژه Unity به Unity Cloud (Free) و فعال‌سازی Relay در Dashboard | `AM-P1-T05` | `AM-P1-T05` | `AM-P1-T07` | **SoD:** اکانت Unity • **DoD:** Project ID متصل و سرویس Relay روی `ON` است | 10m | `Must` | `game-architecture-coding` | `✅ Done` |
| 7 | `AM-P1-T07` | ساخت فقط فایل `PlayerInputActions` (`Move`, `Look`, `Attack`, `Dash`, `Pause`) | `AM-P1-T06` | `AM-P1-T03` | `AM-P1-T08` | **SoD:** Input System فعال • **DoD:** اکشن‌های کیبورد+موس بدون تداخل ثبت و ذخیره شده | 7m | `Must` | `game-architecture-coding` | `✅ Done` |
| 8 | `AM-P1-T08` | ساخت فقط `PlayerStats.cs` (`ScriptableObject`) + نمونه `DefaultKnightStats` | `AM-P1-T07` | `AM-P1-T02` | `AM-P1-T09` | **SoD:** بدون هاردکد اعداد • **DoD:** فایل داده با فیلدهای HP، سرعت، دمیج، سرعت حمله، دش و حساسیت موس ساخته شده | 7m | `Must` | `game-stats-balance` | `✅ Done` |
| 9 | `AM-P1-T09` | ساخت صحنه `Arena_Combat.unity` + نور + کف ساده `Arena_A` | `AM-P1-T08` | `AM-P1-T02` | `AM-P1-T10` | **SoD:** پوشه Scenes آماده • **DoD:** صحنه ذخیره شده و یک کف با Collider در مرکز دید دارد | 5m | `Must` | `game-level-ui-design` | `✅ Done` |
| 10 | `AM-P1-T10` | افزودن دیوارها و `SpawnPoint_P1` به `Arena_A` + ساخت `Arena_B` و `SpawnPoint_P2` | `AM-P1-T09` | `AM-P1-T09` | `AM-P1-T11` | **SoD:** `Arena_A` آماده • **DoD:** دو آرنای جدا با فاصله و Spawn Point مشخص وجود دارند | 7m | `Must` | `game-level-ui-design` | `✅ Done` |
| 11 | `AM-P1-T11` | ساخت کف، دیوارها و دو Spawn Point روبه‌روی هم برای `Center_PvP_Arena` | `AM-P1-T10` | `AM-P1-T10` | `AM-P1-T12` | **SoD:** آرنا A/B آماده • **DoD:** آرنای مرکزی PvP مستقل و آماده تلپورت است | 7m | `Must` | `game-level-ui-design` | `✅ Done` |
| 12 | `AM-P1-T12` | ساخت Prefab پایه `Knight_FP` (فقط `CharacterController` + کپسول + `NetworkObject`) | `AM-P1-T11` | `AM-P1-T04, AM-P1-T09` | `AM-P1-T13` | **SoD:** NGO نصب • **DoD:** Prefab داخل `Prefabs/Player/` ذخیره و بدون ارور روی `Arena_A` می‌ایستد | 7m | `Must` | `game-architecture-coding` | `✅ Done` |
| 13 | `AM-P1-T13` | افزودن Pivot دوربین اول شخص + Camera + مکعب شمشیر موقت (Viewmodel) به `Knight_FP` | `AM-P1-T12` | `AM-P1-T12` | `AM-P1-T14` | **SoD:** `Knight_FP` موجود • **DoD:** در نمای Game، شمشیر پایین-راست جلوی دوربین دیده می‌شود | 7m | `Must` | `game-architecture-coding` | `✅ Done` |
| 14 | `AM-P1-T14` | ساخت فقط اسکریپت `CursorController.cs` (متد `SetGameplayInputActive(bool)`) | `AM-P1-T13` | `AM-P1-T07` | `AM-P1-T15` | **SoD:** Input Asset آماده • **DoD:** با کلید `Esc` قفل/آزاد شدن موس سالم تست می‌شود | 5m | `Must` | `game-architecture-coding` | `✅ Done` |
| 15 | `AM-P1-T15` | ساخت فقط اسکریپت `FirstPersonLook.cs` (چرخش چپ/راست و بالا/پایین محدودشده) | `AM-P1-T14` | `AM-P1-T07, AM-P1-T08, AM-P1-T13, AM-P1-T14` | `AM-P1-T16` | **SoD:** دوربین و CursorController آماده • **DoD:** چرخش موس نرم است و دوربین نمی‌چرخد پشت سر | 8m | `Must` | `game-architecture-coding` | `✅ Done` |
| 16 | `AM-P1-T16` | ساخت فقط اسکریپت `FirstPersonMotor.cs` (حرکت WASD + جاذبه روی `CharacterController`) | `AM-P1-T15` | `AM-P1-T07, AM-P1-T08, AM-P1-T12` | `AM-P1-T17` | **SoD:** `PlayerStats` و Prefab آماده • **DoD:** بازیکن راه می‌رود و از دیوار رد نمی‌شود | 8m | `Must` | `game-architecture-coding` | `✅ Done` |
| 17 | `AM-P1-T17` | ساخت فقط اینترفیس مشترک `IDamageable.cs` در `Assets/_Project/Scripts/Core/` | `AM-P1-T16` | `AM-P1-T02` | `AM-P1-T18` | **SoD:** پوشه `Core` آماده • **DoD:** متد `TakeDamage(float amount, Vector3 hitPoint)` بدون ارور کامپایل می‌شود | 3m | `Must` | `game-architecture-coding` | `✅ Done` |
| 18 | `AM-P1-T18` | ساخت فقط اسکریپت `HealthComponent.cs` (پیاده‌سازی `IDamageable` + ایونت `OnDamaged`/`OnDied`) | `AM-P1-T17` | `AM-P1-T08, AM-P1-T17` | `AM-P1-T19` | **SoD:** `IDamageable` موجود • **DoD:** کاهش HP و رسیدن به صفر ایونت درست شلیک می‌کند | 7m | `Must` | `game-architecture-coding` | `✅ Done` |
| 19 | `AM-P1-T19` | ساخت فقط اسکریپت `MeleeAttack.cs` (کول‌داون + Input Buffer + `OverlapBox` جلوی دوربین) | `AM-P1-T18` | `AM-P1-T07, AM-P1-T08, AM-P1-T13, AM-P1-T17` | `AM-P1-T20` | **SoD:** کنترل FPS و `IDamageable` آماده • **DoD:** کلیک چپ هدف دارای `IDamageable` جلوی دید را می‌زند | 10m | `Must` | `game-architecture-coding` | `✅ Done` |
| 20a | `AM-P1-T20a` | ساخت فقط `SwordSwingFeedback.cs` (چرخش ۳ فازی شمشیر روی `SwordPivot` با `OnAttackStarted`) | `AM-P1-T19` | `AM-P1-T19` | `AM-P1-T20b` | **SoD:** `MeleeAttack` فعال • **DoD:** هر کلیک چپ حرکت سریع و نرم شمشیر را نشان می‌دهد | 5m | `Must` | `game-feel-juice` | `✅ Done` |
| 20b | `AM-P1-T20b` | ساخت فقط `HitFlashFeedback.cs` (فلش کوتاه `80ms` با `MaterialPropertyBlock` روی `OnDamaged`) | `AM-P1-T20a` | `AM-P1-T18` | `AM-P1-T21` | **SoD:** `HealthComponent` آماده • **DoD:** مکعب تست موقع ضربه خوردن یک لحظه سفید/قرمز فلش می‌زند | 5m | `Must` | `game-feel-juice` | `✅ Done` |
| 21 | `AM-P1-T21` | ساخت فقط اسکریپت `RelayHostJoin.cs` (ساخت Allocation و Join Code ۶ رقمی / ورود کلاینت) | `AM-P1-T20b` | `AM-P1-T04, AM-P1-T05, AM-P1-T06` | `AM-P1-T22` | **SoD:** Relay فعال • **DoD:** اسکریپت بدون ارور کامپایل می‌شود و متد Host/Join آماده است | 10m | `Must` | `game-architecture-coding` | `✅ Done` |
| 22a | `AM-P1-T22a` | ساخت فقط `NetworkKnightOwner.cs` (جدا کردن کنترل/دوربین مالک از حریف + اسپاون در `Arena_A` یا `Arena_B`) | `AM-P1-T21` | `AM-P1-T10, AM-P1-T12, AM-P1-T16, AM-P1-T21` | `AM-P1-T22b` | **SoD:** `RelayHostJoin` آماده • **DoD:** اسکریپت روی `Knight_FP.prefab` به‌همراه `NetworkTransform` و `HealthComponent` ذخیره شده | 8m | `Must` | `game-architecture-coding` | `✅ Done` |
| 22b | `AM-P1-T22b` | ساخت `NetworkTestUI.cs` (دکمه Host / فیلد کد / Client) + تنظیم `NetworkManager` و تست واقعی ۲ بازیکن آنلاین | `AM-P1-T22a` | `AM-P1-T21, AM-P1-T22a` | `SYNC-P1` | **SoD:** `Knight_FP` آماده شبکه • **DoD:** Editor + Build (یا MPPM) با Join Code وصل و مستقل حرکت می‌کنند | 10m | `Must` | `game-architecture-coding` | `✅ Done` |

---

## بخش دوم (Track B): گانت‌چارت کامران — فاز ۱ (**۲۰ میکروتسک واقعی**)

### نمودار وابستگی خطی کامران (`KM-P1-T01` → `KM-P1-T20`)

```mermaid
flowchart TD
    K01["T01<br/>Color Map"] --> K02["T02<br/>Shop Prices"]
    K02 --> K03["T03<br/>Folders"]
    K03 --> K04["T04<br/>Style Bible"]
    K04 --> K05["T05<br/>Materials"]
    K05 --> K06["T06<br/>EnemyStats"]
    K06 --> K07["T07<br/>Dummy Prefab"]
    K07 --> K08["T08<br/>NPC_Basic"]
    K08 --> K09["T09<br/>WaveConfig"]
    K09 --> K10["T10<br/>3 Wave Assets"]
    K10 --> K11["T11<br/>UpgradeCardData"]
    K11 --> K12["T12<br/>5 Card Assets"]
    K12 --> K13["T13<br/>Can Pickup"]
    K13 --> K14["T14<br/>Bob/Rotate"]
    K14 --> K15["T15<br/>CurrencyWallet"]
    K15 --> K16["T16<br/>LootDropper"]
    K16 --> K17["T17<br/>UI_Sandbox+Card"]
    K17 --> K18["T18<br/>DraftPanelUI"]
    K18 --> K19["T19<br/>WaveSpawner"]
    K19 --> K20["T20<br/>Wave 1->3 Events"]
    K20 --> S1["SYNC-P1"]
```

### جدول گانت‌چارت کامران (Track B — Phase 1)

| # | ID | میکروتسک (دقیقاً ۱ خروجی) | Prev | Depends On | Unlocks | SoD / DoD (خلاصه) | تخمین | اولویت | اسکیل | وضعیت |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | `KM-P1-T01` | نهایی کردن جدول نگاشت رنگ/طعم قوطی مانستر ← اثر بازی در `GDD.md` | `NONE` | `NONE` | `KM-P1-T02` | **SoD:** `GDD v2.0` • **DoD:** رنگ هر استت (مثلاً کلاسیک=ارز، قرمز=HP) قفل شده | 5m | `Must` | `game-ideation-pitch` | `✅ Done` |
| 2 | `KM-P1-T02` | ثبت اعداد پایه (مقدار بونوس هر کارت + قیمت اولیه آیتم‌های شاپ) در `GDD.md` | `KM-P1-T01` | `KM-P1-T01` | `KM-P1-T03` | **SoD:** جدول رنگ قفل • **DoD:** اعداد اولیه بدون ابهام ثبت شده‌اند | 7m | `Must` | `game-stats-balance` | `✅ Done` |
| 3 | `KM-P1-T03` | ساخت فقط پوشه‌های Track B داخل `Assets/_Project/` | `KM-P1-T02` | `KM-P1-T01` | `KM-P1-T04` | **SoD:** Unity باز • **DoD:** پوشه‌های `Enemies/Economy/Upgrades/UI/Data/Prefabs/Enemies/Prefabs/Pickups` ساخته شده | 3m | `Must` | `game-architecture-coding` | `✅ Done` |
| 4 | `KM-P1-T04` | ساخت `docs/STYLE_BIBLE.md` (پالت هگز برند) و `CREDITS.md` | `KM-P1-T03` | `KM-P1-T01` | `KM-P1-T05` | **SoD:** جدول رنگ قفل • **DoD:** پالت رنگی آرنا و قوطی‌ها در یک فایل کوتاه ثبت شده | 5m | `Must` | `game-assets-pipeline` | `✅ Done` |
| 5 | `KM-P1-T05` | ساخت Materialهای ساده Greybox داخل Unity (`Mat_Arena_Dark`, `Mat_Can_Classic`, `Mat_Can_Red` و بقیه رنگ‌ها) | `KM-P1-T04` | `KM-P1-T03, KM-P1-T04` | `KM-P1-T06` | **SoD:** Style Bible آماده • **DoD:** متریال‌های رنگی آماده استفاده در Prefabها هستند | 7m | `Must` | `game-assets-pipeline` | `✅ Done` |
| 6 | `KM-P1-T06` | ساخت فقط `EnemyStats.cs` (`ScriptableObject`) + نمونه `EnemyStats_Basic` | `KM-P1-T05` | `KM-P1-T03` | `KM-P1-T07` | **SoD:** پوشه Data آماده • **DoD:** فایل داده با HP، سرعت، دمیج، برد و تعداد دراپ قوطی کلاسیک آماده است | 7m | `Must` | `game-stats-balance` | `✅ Done` |
| 7 | `KM-P1-T07` | ساخت فقط Prefab سه‌بعدی `TrainingDummy` (کپسول + Collider + لایه `Enemy`) | `KM-P1-T06` | `KM-P1-T03` | `KM-P1-T08` | **SoD:** پوشه Enemies آماده • **DoD:** دامی داخل `Prefabs/Enemies/` ذخیره شده | 5m | `Must` | `game-architecture-coding` | `✅ Done` |
| 8 | `KM-P1-T08` | ساخت فقط Prefab سه‌بعدی `NPC_Basic` (مدل کپسولی متمایز + Collider + لایه `Enemy`) | `KM-P1-T07` | `KM-P1-T06, KM-P1-T07` | `KM-P1-T09` | **SoD:** `EnemyStats` آماده • **DoD:** `NPC_Basic` مجزا از دامی ساخته شده | 5m | `Must` | `game-architecture-coding` | `✅ Done` |
| 9 | `KM-P1-T09` | ساخت فقط اسکریپت `WaveConfig.cs` (`ScriptableObject`: دشمن، تعداد، فاصله اسپاون) | `KM-P1-T08` | `KM-P1-T06, KM-P1-T08` | `KM-P1-T10` | **SoD:** `NPC_Basic` آماده • **DoD:** کلاس بدون خطا کامپایل و از منوی Create قابل ساخت است | 5m | `Must` | `game-stats-balance` | `✅ Done` |
| 10 | `KM-P1-T10` | ساخت ۳ فایل داده `Wave_01`، `Wave_02` و `Wave_03` با تعداد افزایشی | `KM-P1-T09` | `KM-P1-T09` | `KM-P1-T11` | **SoD:** `WaveConfig` موجود • **DoD:** هر ۳ ویو در `Data/Waves/` ساخته و مقداردهی شده‌اند | 5m | `Must` | `game-stats-balance` | `✅ Done` |
| 11 | `KM-P1-T11` | ساخت فقط `UpgradeCardData.cs` (`ScriptableObject`: نوع استت، مقدار، عنوان، آیکون و رنگ/آیکون قوطی مانستر) | `KM-P1-T10` | `KM-P1-T01, KM-P1-T03` | `KM-P1-T12` | **SoD:** نگاشت رنگ قفل • **DoD:** کلاس بدون خطا کامپایل می‌شود | 7m | `Must` | `game-stats-balance` | `✅ Done` |
| 12 | `KM-P1-T12` | ساخت ۵ فایل نمونه کارت (۴ استت + ۱ اسلات رزرو ابیلیتی) با رنگ قوطی متناظر | `KM-P1-T11` | `KM-P1-T11` | `KM-P1-T13` | **SoD:** `UpgradeCardData` موجود • **DoD:** ۵ کارت در `Data/Upgrades/` ساخته شده‌اند | 7m | `Must` | `game-stats-balance` | `✅ Done` |
| 13 | `KM-P1-T13` | ساخت فقط Prefab سه‌بعدی `Pickup_MonsterCan_Classic` (استوانه + `Mat_Can_Classic` + Trigger) | `KM-P1-T12` | `KM-P1-T05` | `KM-P1-T14` | **SoD:** متریال کلاسیک آماده • **DoD:** قوطی در صحنه واضح و دارای Collider Trigger است | 5m | `Must` | `game-assets-pipeline` | `✅ Done` |
| 14 | `KM-P1-T14` | ساخت فقط اسکریپت `PickupBobRotate.cs` (شناوری و چرخش آرام قوطی) | `KM-P1-T13` | `KM-P1-T13` | `KM-P1-T15` | **SoD:** Prefab قوطی آماده • **DoD:** قوطی در حالت Play به‌آرامی می‌چرخد و بالا/پایین می‌شود | 5m | `Must` | `game-feel-juice` | `✅ Done` |
| 15 | `KM-P1-T15` | ساخت فقط اسکریپت `CurrencyWallet.cs` (`ClassicCans` + `Add` + `TrySpend` + `OnChanged`) | `KM-P1-T14` | `KM-P1-T03` | `KM-P1-T16` | **SoD:** پوشه Economy آماده • **DoD:** منطق موجودی بدون وابستگی به UI کار می‌کند | 5m | `Must` | `game-architecture-coding` | `🟡` |
| 16 | `KM-P1-T16` | ساخت فقط اسکریپت `LootDropper.cs` (اسپاون قوطی کلاسیک بر اساس `EnemyStats` در موقعیت مرگ) | `KM-P1-T15` | `KM-P1-T06, KM-P1-T13, KM-P1-T15` | `KM-P1-T17` | **SoD:** `Pickup` و `Wallet` آماده • **DoD:** با تست دستی/مرگ دشمن، قوطی روی زمین می‌افتد | 8m | `Must` | `game-architecture-coding` | `⬜` |
| 17 | `KM-P1-T17` | ساخت صحنه `UI_Sandbox.unity` + Canvas + ساخت ۱ Prefab `UpgradeCardView` (عنوان + عدد + عکس قوطی) | `KM-P1-T16` | `KM-P1-T03, KM-P1-T11` | `KM-P1-T18` | **SoD:** پوشه UI آماده • **DoD:** یک کارت تکی خوانا با جای عکس قوطی در صحنه تست نمایش داده می‌شود | 10m | `Must` | `game-level-ui-design` | `⬜` |
| 18 | `KM-P1-T18` | ساخت فقط اسکریپت `DraftPanelUI.cs` (پر کردن ۳ کارت تصادفی + رویداد `OnCardSelected`) | `KM-P1-T17` | `KM-P1-T12, KM-P1-T17` | `KM-P1-T19` | **SoD:** ۵ کارت و Prefab آماده • **DoD:** کلیک روی هر یک از ۳ کارت نام کارت را لاگ می‌کند | 10m | `Must` | `game-level-ui-design` | `⬜` |
| 19 | `KM-P1-T19` | ساخت فقط اسکریپت `WaveSpawner.cs` (اسپاون دشمن‌های یک ویو روی Spawn Pointها + شمارش زنده) | `KM-P1-T18` | `KM-P1-T08, KM-P1-T09, KM-P1-T10` | `KM-P1-T20` | **SoD:** `WaveConfig` آماده • **DoD:** یک ویو کامل از `NPC_Basic` روی صحنه ظاهر می‌شود | 10m | `Must` | `game-architecture-coding` | `⬜` |
| 20 | `KM-P1-T20` | افزودن حلقه ویو `1 → 2 → 3` + ایونت‌های `OnWaveCleared` / `OnAllWavesCleared` + دکمه تست حذف NPC | `KM-P1-T19` | `KM-P1-T19` | `SYNC-P1` | **SoD:** `WaveSpawner` آماده • **DoD:** با شبیه‌سازی مرگ NPCها، هر ۳ ویو به ترتیب تمام می‌شوند | 8m | `Must` | `game-architecture-coding` | `⬜` |

---

## گیت ادغام و نقد انتقادی مشترک (`SYNC-P1`)

| ID | مالک | تسک | Depends On | Unlocks | SoD / DoD (خلاصه) | تخمین | اسکیل | وضعیت |
|---|---|---|---|---|---|---|---|---|
| `SYNC-P1` | **امیرمهدی + کامران** | اتصال ۲ شاخه در `Main_Game` (`IDamageable` + `WaveSpawner` + `LootDropper` + `DraftPanelUI` + `CursorController` + NGO Relay) + نقد `Keep / Fix / Cut` | `AM-P1-T01..T22` و `KM-P1-T01..T20` | `Phase 2` | **SoD:** هر ۲ شاخه مرج شده • **DoD:** چرخه پایه FPS آنلاین در ۲ آرنای مجزا اجرا می‌شود و فاز ۲ باز می‌شود | 25m | `game-critical-review` | `⬜ Locked` |

---

## نقشه فازهای ۲ تا ۶ (بازشدنی به‌صورت میکروتسک پس از `SYNC-P1`)

| فاز | عنوان | سهم امیرمهدی (Track A) | سهم کامران (Track B) | وضعیت |
|---|---|---|---|---|
| **Phase 2** | 3 Separate Waves + Drops + Draft | اتصال `ApplyUpgrade`، `Dash`، منطق مرگ وسط ویو | AI تعقیب و حمله NPCهای سه‌بعدی، اتصال کامل `Wave 1→2→3` به `3-Card Draft` و ارز کلاسیک | `⬜ Locked` |
| **Phase 3 (Alpha)** | Pre-Duel Shop + 1v1 PvP + Full Loop | سینک `Ready` دو بازیکن، تلپورت به آرنای مرکزی، مبارزه زنده PvP، صفحه برنده و `Rematch` | UI شاپ قبل دوئل، HUD حداقلی (`HP / Wave / Cans / Opponent`)، منوی شروع | `⬜ Locked` |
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
| `2026-12-24` | `KM-P1-T03` (Track B Folders) | `Keep` | پوشه‌های Track B در `Assets/_Project/` (`Scripts/{Enemies,Economy,Upgrades,UI}`، `Data/{Enemies,Waves,Upgrades}`، `Prefabs/{Enemies,Pickups}`) ساخته و پس از پاک‌سازی کش قدیمی `Library\PackageManager` در Unity 6 تأیید شدند. |
| `2026-12-24` | `KM-P1-T04` (Style Bible & Credits) | `Keep` | `docs/STYLE_BIBLE.md` با پالت ۱۰ رنگ (کف `#3F240C`، دیوار `#5C6A65`، دشمن و ۶ قوطی) و `CREDITS.md` ساخته و تأیید شدند. |
| `2026-12-24` | `KM-P1-T05` (Greybox Materials) | `Keep` | ۹ متریال URP Lit در `Assets/_Project/Materials/` مطابق `STYLE_BIBLE.md` ساخته و در Unity تأیید شدند (امکان تیون رنگ در تست گیم‌پلی باز است). |
| `2026-12-24` | `KM-P1-T06` (EnemyStats SO) | `Keep` | `EnemyStats.cs` (`MonsterKnight.Enemies`) و فایل نمونه `EnemyStats_Basic.asset` در `Assets/_Project/Data/Enemies/` ساخته و تأیید شدند. |
| `2026-12-24` | `KM-P1-T07` (TrainingDummy Prefab) | `Keep` | لایه `Enemy` (Layer 6) و Prefab `TrainingDummy.prefab` با Pivot کف پا و `Mat_Enemy_Basic` در `Assets/_Project/Prefabs/Enemies/` تأیید شدند. |
| `2026-12-24` | `KM-P1-T08` (NPC_Basic Prefab) | `Keep` | `NPC_Basic.prefab` با مدل متمایز (`Visual` + `Visor` رو به `+Z`)، `CapsuleCollider` و لایه `Enemy` ساخته و تأیید شد. |
| `2026-12-24` | `KM-P1-T09` (WaveConfig SO) | `Keep` | `WaveConfig.cs` (`MonsterKnight.Enemies`) بدون خطا کامپایل و در منوی Create Unity تأیید شد. |
| `2026-12-24` | `KM-P1-T10` (3 Wave Assets) | `Keep` | فایل‌های `Wave_01` (`3`)، `Wave_02` (`5`) و `Wave_03` (`7`) در `Assets/_Project/Data/Waves/` با ارجاع به `NPC_Basic` و `EnemyStats_Basic` تأیید شدند. |
| `2026-12-24` | `KM-P1-T11` (UpgradeCardData SO) | `Keep` | `UpgradeCardData.cs` (`MonsterKnight.Upgrades`) با `UpgradeStatType` و `MonsterCanColor` بدون خطا کامپایل و تأیید شد. |
| `2026-12-24` | `KM-P1-T12` (5 Upgrade Card Assets) | `Keep` | ۵ کارت نمونه (`MaxHealth`, `AttackDamage`, `AttackSpeed`, `MoveSpeed`, `SpecialAbility`) در `Assets/_Project/Data/Upgrades/` با مقادیر و رنگ‌های متناظر تأیید شدند. |
| `2026-12-24` | `KM-P1-T13` (Can Pickup Prefab) | `Keep` | `Pickup_MonsterCan_Classic.prefab` با استوانه `Mat_Can_Classic` و `SphereCollider (Is Trigger)` در `Assets/_Project/Prefabs/Pickups/` تأیید شد. |
| `2026-12-24` | `KM-P1-T14` (PickupBobRotate) | `Keep` | `PickupBobRotate.cs` روی `Visual` در `Pickup_MonsterCan_Classic.prefab` وصل و حرکت چرخش + شناوری در حالت Play تأیید شد. |
