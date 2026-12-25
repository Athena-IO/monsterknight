# جزئیات میکروتسک‌های فاز ۲ — `MonsterKnight` (Guide + SoD + DoD + Acceptance Criteria)

این فایل مرجع کامل کارت‌های فاز ۲ است (هم‌راستا با جدول گانت در [PLAN_GANTT.md](./PLAN_GANTT.md)، طراحی در [GDD.md](./GDD.md) و قالب در [TASK_TEMPLATE.md](./TASK_TEMPLATE.md)).

- **امیرمهدی (`Track A`):** `AM-P2-T01` تا `AM-P2-T14` *(۱۴ میکروتسک — همگی بدون معطلی روی `KM-P1` قابل اجرا از همین الان!)*
- **کامران (`Track B`):** `KM-P2-T01` تا `KM-P2-T14` *(۱۴ میکروتسک — دقیقاً بعد از پایان `KM-P1-T20` ادامه می‌یابد!)*
- **گیت ادغام فاز ۲:** `SYNC-P2` *(اتصال کامل دو شاخه + نقد انتقادی `Keep / Fix / Cut` قبل از ورود به فاز ۳ Alpha)*

> **یادآوری مهم:** همچنان در زمان اجرا، طبق قانون [AGENTS.md](../AGENTS.md)، **هر بار فقط یک میکروتسک** باز می‌شود، تأیید شروع (`Pre-Gate`) گرفته می‌شود، پیاده‌سازی و توضیح داده می‌شود و پس از تأیید `DoD`/`AC` به تسک بعدی می‌رویم.

---

## بخش اول (Track A — امیرمهدی): کارت‌های `AM-P2-T01` تا `AM-P2-T14`

### [AM-P2-T01] ساخت `RuntimePlayerStats.cs` (کپی زمان اجرای `PlayerStats`)
- **پوشه/فایل:** `Assets/_Project/Scripts/Player/RuntimePlayerStats.cs`
- **Prev:** `AM-P1-T22b` (`✅ Done`) | **Depends On:** `AM-P1-T08` (`✅ Done`) | **Unlocks:** `AM-P2-T02`
- **تخمین:** `7 min` | **اولویت:** `Must` | **اسکیل:** `game-architecture-coding`, `game-stats-balance`
- **SoD:**
  - *داخل دامنه:* یک `MonoBehaviour` که در `Awake()` مقادیر `baseStats` (`PlayerStats`) را در فیلدهای Runtime کپی می‌کند تا ارتقای کارت‌های Draft و خریدهای شاپ **هرگز فایل `DefaultKnightStats.asset` را خراب/تغییر ندهند**. شامل `ResetToBase()`، متدهای `AddMaxHp(float)`، `AddAttackDamage(float)`، `AddAttackSpeed(float)`، `AddMoveSpeed(float)`، `AttackInterval` ایمن و رویداد `OnStatsChanged` / `OnMaxHpIncreased(float delta)`.
  - *خارج از دامنه:* تغییر `FirstPersonMotor` یا `MeleeAttack` (`T02`) یا اعمال کارت (`T04`).
- **راهنما (Guide):**
  1. اسکریپت `RuntimePlayerStats.cs` را داخل `Assets/_Project/Scripts/Player/` بساز.
  2. روی `Knight_FP.prefab` اضافه‌اش کن و `Base Stats` را به `DefaultKnightStats` وصل کن.
- **DoD:**
  - [ ] `RuntimePlayerStats.cs` بدون Error کامپایل می‌شود.
  - [ ] روی `Knight_FP.prefab` ذخیره شده و `Base Stats = DefaultKnightStats` وصل است.
  - [ ] متد `ResetToBase()` همه مقادیر را دقیقاً به `DefaultKnightStats` برمی‌گرداند.
- **Acceptance Criteria (AC):**
  - **Given** بازی در حالت `Play` است و `AddAttackDamage(5)` صدا زده می‌شود → **When** `Play` متوقف می‌شود → **Then** `DefaultKnightStats.attackDamage` همچنان **`20`** باقی مانده و تغییر نکرده است.
  - **Given** `AddAttackSpeed(0.3f)` روی مقدار پایه `1.5f` اعمال می‌شود → **Then** مقدار Runtime برابر `1.8f` و `AttackInterval` برابر `1 / 1.8 ≈ 0.555s` است.

---

### [AM-P2-T02] اتصال `FirstPersonMotor.cs` و `MeleeAttack.cs` به `RuntimePlayerStats`
- **پوشه/فایل:** `Assets/_Project/Scripts/Player/FirstPersonMotor.cs` و `Assets/_Project/Scripts/Combat/MeleeAttack.cs`
- **Prev:** `AM-P2-T01` | **Depends On:** `AM-P2-T01` | **Unlocks:** `AM-P2-T03`
- **تخمین:** `8 min` | **اولویت:** `Must` | **اسکیل:** `game-architecture-coding`
- **SoD:**
  - *داخل دامنه:* اضافه کردن فیلد اختیاری `RuntimePlayerStats runtimeStats` به هر دو اسکریپت تا `moveSpeed`، `attackDamage`، `attackRange` و `AttackInterval` را از مقادیر زنده بخوانند (با Fallback خودکار به `stats` پایه اگر `runtimeStats` خالی بود!).
  - *خارج از دامنه:* تغییر منطق فیزیک حرکت یا `OverlapBox`؛ دست زدن به `FirstPersonLook` (حساسیت موس آپگرید نمی‌شود).
- **راهنما (Guide):**
  1. هر دو فایل را با کمترین تغییر (فقط Property کمکی برای خواندن از `runtimeStats ?? stats`) به‌روز کن.
  2. در `Knight_FP.prefab` فیلد `Runtime Stats` را در هر دو کامپوننت به `RuntimePlayerStats` روی همان `Knight_FP` وصل کن و `Save` بزن.
- **DoD:**
  - [ ] هر دو اسکریپت بدون ارور کامپایل می‌شوند و فیلد `Runtime Stats` روی `Knight_FP.prefab` متصل است.
  - [ ] حرکت و حمله قبلی بدون افت یا باگ همچنان کار می‌کنند.
- **Acceptance Criteria (AC):**
  - **Given** `runtimeStats` متصل است → **When** در `Play` مقدار `MoveSpeed` یا `AttackDamage` در Runtime تغییر کند → **Then** بلافاصله از همان فریم/ضربه بعدی سرعت راه رفتن یا دمیج شمشیر تغییر می‌کند.
  - **Given** `runtimeStats` عمداً خالی (`None`) است → **Then** سیستم بدون `NullReferenceException` از `DefaultKnightStats` می‌خواند.

---

### [AM-P2-T03] اتصال `RuntimePlayerStats` به `HealthComponent` (همگام‌سازی `MaxHp` و `Heal`)
- **پوشه/فایل:** `Assets/_Project/Scripts/Combat/HealthComponent.cs` + `Assets/_Project/Scripts/Player/PlayerHealthSync.cs`
- **Prev:** `AM-P2-T02` | **Depends On:** `AM-P1-T18`, `AM-P2-T01` | **Unlocks:** `AM-P2-T04`
- **تخمین:** `7 min` | **اولویت:** `Must` | **اسکیل:** `game-architecture-coding`
- **SoD:**
  - *داخل دامنه:* افزودن متد `IncreaseMaxHp(float delta, bool healAddedAmount)` به `HealthComponent.cs` (چون `HealthComponent` مشترک با NPC است و نباید به `PlayerStats` وابسته شود!) + یک اسکریپت چسب بسیار کوچک `PlayerHealthSync.cs` روی `Knight_FP` که در `Start()` مقدار `Initialize(runtimeStats.MaxHp)` را صدا می‌زند و به `OnMaxHpIncreased` گوش می‌دهد (مطابق `GDD 3.C`: کارت `Max Health` مقدار `+25 Max HP` و **`+25 HP` فوری** می‌دهد!).
  - *خارج از دامنه:* اضافه کردن منطق `I-Frames` (`T08`) یا `Second Wind` (`T09`).
- **راهنما (Guide):**
  1. متد `IncreaseMaxHp` را به `HealthComponent.cs` اضافه کن.
  2. `PlayerHealthSync.cs` را در `Scripts/Player/` بساز و روی `Knight_FP.prefab` اضافه و Save کن.
- **DoD:**
  - [ ] `HealthComponent` همچنان مستقل از `PlayerStats`/`EnemyStats` است.
  - [ ] `PlayerHealthSync` روی `Knight_FP.prefab` متصل است و `Console` خطا ندارد.
- **Acceptance Criteria (AC):**
  - **Given** بازیکن `CurrentHp = 70 / 100` دارد → **When** `runtimeStats.AddMaxHp(25)` صدا زده می‌شود → **Then** `MaxHp` می‌شود `125` و `CurrentHp` فوراً می‌شود `95` (`+25`).
  - **Given** بازیکن `OnDied` نشده (`IsAlive == true`) → **Then** پس از افزایش `MaxHp` رویداد `OnHealthChanged(95, 125)` منتشر می‌شود.

---

### [AM-P2-T04] ساخت `PlayerUpgradeReceiver.cs` (`ApplyUpgrade(UpgradeCardData)`)
- **پوشه/فایل:** `Assets/_Project/Scripts/Player/PlayerUpgradeReceiver.cs`
- **Prev:** `AM-P2-T03` | **Depends On:** `KM-P1-T11` (`✅ Done`), `AM-P2-T01`, `AM-P2-T03` | **Unlocks:** `AM-P2-T05`
- **تخمین:** `7 min` | **اولویت:** `Must` | **اسکیل:** `game-architecture-coding`
- **SoD:**
  - *داخل دامنه:* دریافت مستقیم `MonsterKnight.Upgrades.UpgradeCardData` (ساخته‌شده توسط کامران!) و نگاشت تمام مقادیر `UpgradeStatType`:
    - `MaxHealth` → `runtimeStats.AddMaxHp(card.upgradeAmount)`
    - `AttackDamage` → `runtimeStats.AddAttackDamage(card.upgradeAmount)`
    - `AttackSpeed` → `runtimeStats.AddAttackSpeed(card.upgradeAmount)`
    - `MoveSpeed` → `runtimeStats.AddMoveSpeed(card.upgradeAmount)`
    - `SpecialAbility` → انتشار رویداد `OnSpecialAbilityCardPicked(UpgradeCardData)` *(تا در فاز ۲/۵ بدون دست زدن به این کلاس به `+5 Classic Cans` یا ابیلیتی واقعی وصل شود!)*
  - ذخیره لیست کارت‌های گرفته‌شده (`AppliedCards`) برای دیباگ و UI/PvP آینده.
  - *خارج از دامنه:* نمایش UI سه‌کارت (`KM-P1-T18`) یا شاپ (فاز ۳).
- **راهنما (Guide):**
  1. `PlayerUpgradeReceiver.cs` را در `Assets/_Project/Scripts/Player/` بساز.
  2. روی `Knight_FP.prefab` اضافه کن و `Runtime Stats` را وصل کن و Save بزن.
- **DoD:**
  - [ ] از `UpgradeCardData` واقعی کامران (`MonsterKnight.Upgrades`) بدون هیچ کپی‌کاری استفاده شده است.
  - [ ] تمام ۵ نوع `UpgradeStatType` در `switch` پوشش داده شده‌اند و `Console` خطا ندارد.
- **Acceptance Criteria (AC):**
  - **Given** یک `UpgradeCardData` از نوع `AttackDamage` با مقدار `5` پاس داده می‌شود → **Then** دمیج بازیکن `20 → 25` می‌شود و کارت در `AppliedCards` ثبت می‌گردد.
  - **Given** یک کارت `SpecialAbility` پاس داده می‌شود → **Then** هیچ خطایی رخ نمی‌دهد و رویداد `OnSpecialAbilityCardPicked` دقیقاً یک‌بار شلیک می‌شود.

---

### [AM-P2-T05] تست عملی اعمال کارت‌های واقعی `Data/Upgrades/` روی `Knight_FP`
- **پوشه/فایل:** بدون فایل کد دائمی (استفاده از Inspector یا یک `[ContextMenu]` کوچک تست داخل `PlayerUpgradeReceiver`)
- **Prev:** `AM-P2-T04` | **Depends On:** `KM-P1-T12` (`✅ Done`), `AM-P2-T04` | **Unlocks:** `AM-P2-T06`
- **تخمین:** `5 min` | **اولویت:** `Must` | **اسکیل:** `game-qa-playtest`
- **SoD:**
  - *داخل دامنه:* گذاشتن ۱ فیلد تست موقت/اختیاری `debugTestCard` + `[ContextMenu("Apply Debug Test Card")]` در `PlayerUpgradeReceiver` و تست واقعی فایل‌های کارت ساخته‌شده توسط کامران (`MaxHealth`, `AttackDamage`, `AttackSpeed`, `MoveSpeed`, `SpecialAbility`) روی شوالیه داخل `Arena_Combat`.
  - *خارج از دامنه:* ساخت UI جدید یا تغییر فایل‌های کامران در `Data/Upgrades/`.
- **راهنما (Guide):**
  1. در `Play` روی `Knight_FP` کلیک کن و یکی از ۵ کارت `Assets/_Project/Data/Upgrades/` را در `Debug Test Card` بگذار.
  2. از منوی سه‌نقطه کامپوننت **`Apply Debug Test Card`** را بزن و اثرش را در سرعت/دمیج/سرعت حمله/HP تست کن.
- **DoD:**
  - [ ] هر ۴ کارت استت اثر واقعی و محسوس داخل `Play` دارند.
  - [ ] کارت `SpecialAbility` بدون ارور رویداد خودش را ثبت می‌کند.
  - [ ] `DefaultKnightStats.asset` پس از خروج از `Play` بدون تغییر مانده است.
- **Acceptance Criteria (AC):**
  - **Given** کارت `MoveSpeed` (`+1.0`) روی بازیکن اعمال می‌شود → **Then** سرعت حرکت محسوساً بالاتر می‌رود و با توقف `Play` دوباره به `6` برمی‌گردد.
  - **Given** کارت `AttackDamage` (`+5`) روی بازیکن اعمال می‌شود → **Then** مکعب `100 HP` به‌جای `5` ضربه با **`4` ضربه (`25 × 4 = 100`)** می‌میرد!

---

### [AM-P2-T06] ساخت `PlayerDash.cs` (دش با `Left Shift` و `RuntimePlayerStats`)
- **پوشه/فایل:** `Assets/_Project/Scripts/Player/PlayerDash.cs`
- **Prev:** `AM-P2-T05` | **Depends On:** `AM-P1-T07` (`✅ Done`), `AM-P2-T01` | **Unlocks:** `AM-P2-T07`
- **تخمین:** `8 min` | **اولویت:** `Must` | **اسکیل:** `game-architecture-coding`, `game-feel-juice`
- **SoD:**
  - *داخل دامنه:* خواندن `Player/Dash` (`Left Shift`) و `Player/Move` با `InputActionReference`، خواندن `dashSpeed` (`14`), `dashDuration` (`0.2s`), `dashCooldown` (`1.5s`) از `RuntimePlayerStats`، اعمال جهش با همان `CharacterController` (جهت دش = جهت `WASD` فعلی، و اگر هیچ جهتی نگرفته بود = `transform.forward`)، احترام به `CursorController.IsGameplayInputActive`، و رویداد `OnDashStarted` / `OnDashCooldownChanged(remaining, total)` برای HUD/VFX آینده.
  - *خارج از دامنه:* FOV Kick، ذرات یا صدا (فاز ۵).
- **راهنما (Guide):**
  1. `PlayerDash.cs` را در `Assets/_Project/Scripts/Player/` بساز.
  2. منطق `Input Buffer` کوچک (`0.1s`) بگذار تا دش در آستانه پایان کول‌داون حس خشکی نداشته باشد.
- **DoD:**
  - [ ] `PlayerDash.cs` بدون خطای کامپایل ساخته شده است.
  - [ ] هنگام دش از `CharacterController.Move` استفاده می‌شود تا هیچ‌وقت از دیوار آرنا رد نشود.
- **Acceptance Criteria (AC):**
  - **Given** بازیکن `A` را نگه داشته و `Left Shift` می‌زند → **Then** به سمت **چپ** حدود `2.8m` سریع حرکت می‌کند و برای `1.5s` نمی‌تواند دوباره دش بزند.
  - **Given** بازیکن نزدیک دیوار است و رو به دیوار دش می‌زند → **Then** دقیقاً به دیوار می‌خورد و از آرنا بیرون نمی‌افتد.

---

### [AM-P2-T07] اتصال و تست `PlayerDash` روی `Knight_FP.prefab`
- **پوشه/فایل:** [Knight_FP.prefab](file:///d:/gamejam/monsterknight/Assets/_Project/Prefabs/Player/Knight_FP.prefab) و [NetworkKnightOwner.cs](file:///d:/gamejam/monsterknight/Assets/_Project/Scripts/Network/NetworkKnightOwner.cs)
- **Prev:** `AM-P2-T06` | **Depends On:** `AM-P2-T06`, `AM-P1-T22a` (`✅ Done`) | **Unlocks:** `AM-P2-T08`
- **تخمین:** `5 min` | **اولویت:** `Must` | **اسکیل:** `game-feel-juice`
- **SoD:**
  - *داخل دامنه:* اضافه کردن `PlayerDash` روی `Knight_FP.prefab`، اتصال `Dash Action` (`Player/Dash`)، `Move Action` (`Player/Move`)، `Runtime Stats` و `Cursor Controller`، و غیرفعال کردن `PlayerDash` روی کلاینت `!IsOwner` داخل `NetworkKnightOwner.cs` (تا `Left Shift` تو باعث دش شدن حریف نشود!).
  - *خارج از دامنه:* تغییر سرعت/کول‌داون دش (مگر بعد از تست خودت بخواهی).
- **راهنما (Guide):**
  1. در `NetworkKnightOwner.cs` فقط رفرنس `playerDash` اضافه و بر اساس `isLocalOwner` روشن/خاموش شود.
  2. روی `Knight_FP.prefab` کامپوننت `Player Dash` را اضافه و فیلدها را وصل و Save کن.
- **DoD:**
  - [ ] روی `Knight_FP.prefab` تمام فیلدهای `Player Dash` وصل و Save شده‌اند.
  - [ ] در `NetworkKnightOwner` فقط بازیکن مالک (`IsOwner`) دش فعال دارد.
- **Acceptance Criteria (AC):**
  - **Given** بازیکن در `Arena_Combat` بازی می‌کند → **When** در حال حرکت به هر سمتی `Left Shift` می‌زند → **Then** دش نرم و روان اجرا می‌شود و وقتی `Esc` زده (منو باز)، `Left Shift` هیچ حرکتی ایجاد نمی‌کند.

---

### [AM-P2-T08] افزودن سیستم شکست‌ناپذیری (`I-Frames`) به `HealthComponent.cs`
- **پوشه/فایل:** `Assets/_Project/Scripts/Combat/HealthComponent.cs`
- **Prev:** `AM-P2-T07` | **Depends On:** `AM-P1-T18` (`✅ Done`) | **Unlocks:** `AM-P2-T09`
- **تخمین:** `5 min` | **اولویت:** `Must` | **اسکیل:** `game-architecture-coding`, `game-feel-juice`
- **SoD:**
  - *داخل دامنه:* افزودن `IsInvulnerable` (`bool`)، تایمر داخلی، متد `SetInvulnerable(float duration)` (با نگه داشتن `Mathf.Max` اگر تایمر قبلی بلندتر بود!) و نادیده گرفتن `TakeDamage` وقتی `IsInvulnerable == true` (تا برای **`2s` ضدضربه `Second Wind`** آماده باشد!).
  - *خارج از دامنه:* افکت چشمک زدن یا شیلد گرافیکی (فاز ۵).
- **راهنما (Guide):**
  1. منطق تایمر ضدضربه را مستقیم با حداقل خط به `HealthComponent.cs` اضافه کن (در `ResetHealth()` تایمر ریست شود تا موقع Rematch ضدضربه باقی نماند!).
- **DoD:**
  - [ ] `HealthComponent.cs` بدون خطا کامپایل می‌شود و رفتار قبلی روی هدف‌های عادی تغییر نکرده است.
  - [ ] `ResetHealth()` وضعیت `IsInvulnerable` را هم صفر/ریست می‌کند.
- **Acceptance Criteria (AC):**
  - **Given** `SetInvulnerable(2f)` صدا زده شده → **When** در بازه `0..2s` ضربه‌ای با `TakeDamage(20)` می‌خورد → **Then** `CurrentHp` تغییری نمی‌کند و `OnDamaged` شلیک نمی‌شود.
  - **Given** `2.1s` گذشته → **When** دوباره `TakeDamage(20)` می‌خورد → **Then** دقیقاً `20` تا از `CurrentHp` کم می‌شود.

---

### [AM-P2-T09] ساخت `SecondWindRespawn.cs` (منطق مرگ وسط ویو طبق `GDD` بخش ۴)
- **پوشه/فایل:** `Assets/_Project/Scripts/Player/SecondWindRespawn.cs`
- **Prev:** `AM-P2-T08` | **Depends On:** `AM-P1-T01` (`✅ Done`), `AM-P2-T08` | **Unlocks:** `AM-P2-T10`
- **تخمین:** `8 min` | **اولویت:** `Must` | **اسکیل:** `game-architecture-coding`
- **SoD:**
  - *داخل دامنه:* پیاده‌سازی دقیق قانون تأییدشده **`Second Wind`** در [GDD.md](./GDD.md):
    1. وقتی `HealthComponent.OnDied` شلیک شد (و فقط وقتی `isWavePhaseActive == true` باشد — در PvP نهایی نباید ری‌اسپاون کند!)
    2. کنترل‌ها (`FirstPersonLook`، `FirstPersonMotor`، `MeleeAttack`، `PlayerDash`) برای **`3s`** متوقف می‌شوند (با رویداد `OnRespawnTick(float remainingSeconds)` برای UI کامران در `KM-P2-T13`!).
    3. **بدون تلپورت به Spawn** — بازیکن در همان جایی که افتاده زنده می‌شود (`teleportToSpawn = false` پیش‌فرض).
    4. **موج پوش‌بک شعاعی (Radial Pushback Pulse):** با `Physics.OverlapSphere` (مثلاً شعاع `5m`، قدرت/فاصله قابل تنظیم از Inspector) تمام دشمنان نزدیک (لایه `Enemy`) را روی صفحه `XZ` به بیرون هل می‌دهد تا موقع زنده شدن محاصره نشود! *(اگر `CharacterController` داشتند از `Move` استفاده می‌کند تا از دیوار بیرون نروند!)*
    5. بازگردانی HP به **`50% MaxHp`** + **`SetInvulnerable(2f)`**.
    6. انتشار رویداد **`OnCanPenaltyRequested(0.25f)`** تا در `SYNC-P2` مستقیماً به `CurrencyWallet.ApplyDeathPenalty(0.25f)` کامران وصل شود!
  - *خارج از دامنه:* نمایش متن شمارش معکوس (`KM-P2-T13`) یا کم کردن مستقیم از `CurrencyWallet` (`SYNC-P2`).
- **راهنما (Guide):**
  1. `SecondWindRespawn.cs` را در `Assets/_Project/Scripts/Player/` بساز (با فیلدهای قابل تغییر `respawnDelay = 3f`، `respawnHpFraction = 0.5f`، `invulnerableDuration = 2f`، `canPenaltyFraction = 0.25f`).
- **DoD:**
  - [ ] هیچ عددی داخل متدها هاردکد نشده (همگی `SerializeField` با پیش‌فرض‌های قفل‌شده `GDD`).
  - [ ] در فاز PvP (`isWavePhaseActive == false`) هیچ ری‌اسپاونی انجام نمی‌شود.
- **Acceptance Criteria (AC):**
  - **Given** `isWavePhaseActive = true` و بازیکن می‌میرد (`HP = 0`) → **Then** به مدت `3s` نمی‌تواند حرکت/حمله کند و `OnRespawnTick` مقدار را از `3` تا `0` می‌فرستد.
  - **Given** `3s` تمام شد → **Then** بازیکن روی Spawn آرنای خودش با **`50% MaxHp`** و **`2s` ضدضربه** ظاهر می‌شود و `OnCanPenaltyRequested(0.25f)` دقیقاً یک‌بار شلیک می‌شود.

---

### [AM-P2-T10] اتصال و تست `SecondWindRespawn` روی `Knight_FP.prefab`
- **پوشه/فایل:** [Knight_FP.prefab](file:///d:/gamejam/monsterknight/Assets/_Project/Prefabs/Player/Knight_FP.prefab) و `NetworkKnightOwner.cs`
- **Prev:** `AM-P2-T09` | **Depends On:** `AM-P2-T09` | **Unlocks:** `AM-P2-T11`
- **تخمین:** `5 min` | **اولویت:** `Must` | **اسکیل:** `game-qa-playtest`
- **SoD:**
  - *داخل دامنه:* اضافه کردن `SecondWindRespawn` روی `Knight_FP.prefab`، اتصال رفرنس‌ها و خاموش نگه‌داشتنش برای `!IsOwner` در `NetworkKnightOwner.cs` + تست دستی کشتن بازیکن با `[ContextMenu("Test Kill Player")]` یا `TakeDamage(999)` در `Play`.
  - *خارج از دامنه:* UI شمارش معکوس روی صفحه (`KM-P2-T13`).
- **راهنما (Guide):**
  1. روی `Knight_FP.prefab` کامپوننت `Second Wind Respawn` را اضافه و Save کن.
  2. در `Play` مرگ بازیکن را شبیه‌سازی کن و کل چرخه ۳ ثانیه + ری‌اسپاون + `50% HP` + `2s` ضدضربه را ببین.
- **DoD:**
  - [ ] روی `Knight_FP.prefab` ذخیره شده و برای بازیکن غیرمالک غیرفعال است.
  - [ ] تست مرگ وسط ویو بدون Error و با خروج سالم از `Play` تأیید شده است.
- **Acceptance Criteria (AC):**
  - **Given** بازیکن در `Arena_A` با `MaxHp = 100` کشته می‌شود → **Then** بعد از `3s` روی `SpawnPoint_P1` با `CurrentHp = 50` ظاهر می‌شود، `2s` دمیج نمی‌گیرد و دوباره می‌تواند حرکت/حمله/دش کند.

---

### [AM-P2-T11] مرتب‌سازی نام‌گذاری و Spawn Pointهای `Center_PvP_Arena` در `Arena_Combat.unity`
- **پوشه/فایل:** [Arena_Combat.unity](file:///d:/gamejam/monsterknight/Assets/_Project/Scenes/Arena_Combat.unity)
- **Prev:** `AM-P2-T10` | **Depends On:** `AM-P1-T11` (`✅ Done`) | **Unlocks:** `AM-P2-T12`
- **تخمین:** `4 min` | **اولویت:** `Must` | **اسکیل:** `game-level-ui-design`
- **SoD:**
  - *داخل دامنه:* رفع بدهی کوچکی که آخر فاز ۱ دیدیم! داخل `Center_PvP_Arena`:
    - تغییر نام `Floor_Arena_A` ← **`Floor_PvP`**
    - تغییر نام `SpawnPoint_P1` ← **`PvP_Spawn_P1`** در `Local Position = (0, 1, -8)`، `Rotation = (0, 0, 0)`
    - افزودن **`PvP_Spawn_P2`** در `Local Position = (0, 1, 8)`، `Rotation = (0, 180, 0)`
  - *خارج از دامنه:* تغییر ساختار `Arena_A`/`Arena_B` یا افزودن متریال‌های کامران (`SYNC-P2`).
- **راهنما (Guide):**
  1. `Arena_Combat.unity` را باز کن و زیر `Center_PvP_Arena` سه تغییر بالا را اعمال کن و `Ctrl+S` بزن.
- **DoD:**
  - [ ] داخل `Center_PvP_Arena` نام‌ها دقیقاً `Floor_PvP`، `PvP_Spawn_P1` و `PvP_Spawn_P2` هستند.
  - [ ] هیچ نام تکراری `SpawnPoint_P1` یا `Floor_Arena_A` داخل `Center_PvP_Arena` باقی نمانده است.
- **Acceptance Criteria (AC):**
  - **Given** یک اسکریپت با `GameObject.Find("Center_PvP_Arena/PvP_Spawn_P1")` و `PvP_Spawn_P2` جستجو می‌کند → **Then** هر دو نقطه با فاصله `16m` و روبه‌روی هم پیدا می‌شوند.

---

### [AM-P2-T12] ساخت `PlayerMatchProgress.cs` (`NetworkBehaviour` پیشرفت ویو و وضعیت آمادگی)
- **پوشه/فایل:** `Assets/_Project/Scripts/Network/PlayerMatchProgress.cs`
- **Prev:** `AM-P2-T11` | **Depends On:** `AM-P1-T22a` (`✅ Done`) | **Unlocks:** `AM-P2-T13`
- **تخمین:** `8 min` | **اولویت:** `Must` | **اسکیل:** `game-architecture-coding`, `using-unity` (`build-multiplayer-game`)
- **SoD:**
  - *داخل دامنه:* یک `NetworkBehaviour` بسیار سبک روی `Knight_FP.prefab` با دقیقاً ۳ `NetworkVariable` (با مجوز نوشتن `Owner` برای سادگی پروتوتایپ فاز ۲؛ اعتبارسنجی سرور در فاز ۳ PvP):
    - `CurrentWave` (`int`, مقدار اولیه `1`) — برای نمایش **`Opponent: Wave X/3`** روی HUD کامران!
    - `ClassicCans` (`int`, مقدار اولیه `0`) — خلاصه ارز فعلی برای UI/دیباگ
    - `IsReadyForPvP` (`bool`, مقدار اولیه `false`) — آماده برای گیت شروع دوئل فاز ۳!
  - متدهای عمومی `SetCurrentWave(int)`, `SetClassicCans(int)`, `SetReadyForPvP(bool)`, `ResetForRematch()` + رویدادهای `OnProgressChanged`.
  - *خارج از دامنه:* تلپورت PvP، شاپ یا سینک زنده NPCها (فاز ۳).
- **راهنما (Guide):**
  1. `PlayerMatchProgress.cs` را در `Assets/_Project/Scripts/Network/` بساز.
  2. روی `Knight_FP.prefab` اضافه‌اش کن و Save بزن.
- **DoD:**
  - [ ] کامپوننت بدون ارور کامپایل می‌شود و روی `Knight_FP.prefab` ذخیره شده است.
  - [ ] تمام `NetworkVariable`ها در `OnNetworkSpawn`/`OnNetworkDespawn` تمیز Subscribe/Unsubscribe می‌شوند.
- **Acceptance Criteria (AC):**
  - **Given** دو بازیکن آنلاین وصل هستند → **When** Client متد `SetCurrentWave(2)` را صدا می‌زند → **Then** در سمت Host مقدار `CurrentWave` همان بازیکن برابر **`2`** خوانده می‌شود (و برعکس).

---

### [AM-P2-T13] افزودن نقاط اسپاون NPC (`WaveSpawnPoints`) داخل `Arena_A` و `Arena_B`
- **پوشه/فایل:** `Assets/_Project/Scripts/Match/ArenaSpawnRig.cs` • [Arena_Combat.unity](file:///d:/gamejam/monsterknight/Assets/_Project/Scenes/Arena_Combat.unity)
- **Prev:** `AM-P2-T12` | **Depends On:** `AM-P1-T10` (`✅ Done`) | **Unlocks:** `AM-P2-T14`
- **تخمین:** `6 min` | **اولویت:** `Must` | **اسکیل:** `game-level-ui-design`
- **SoD:**
  - *داخل دامنه:* افزودن ۴ نقطه Empty (`EnemySpawn_01..04`) نزدیک ۴ گوشه داخلی هر آرنا (مثلاً `(±7, 1, ±7)` — فاصله ایمن از مرکز `~9.9m` تا NPC هیچ‌وقت روی سر بازیکن اسپاون نشود!) + یک اسکریپت بسیار ساده `ArenaSpawnRig.cs` که `PlayerSpawn` و `Transform[] EnemySpawnPoints` را در دسترس `WaveSpawner` کامران می‌گذارد.
  - *خارج از دامنه:* خود `WaveSpawner` (`KM-P1-T19` و `KM-P2-T08`).
- **راهنما (Guide):**
  1. `ArenaSpawnRig.cs` را بساز و روی `Arena_A` و `Arena_B` اضافه کن.
  2. در هر آرنا یک والد `EnemySpawns` با ۴ فرزند `(7,1,7)`, `(-7,1,7)`, `(7,1,-7)`, `(-7,1,-7)` بساز و به `ArenaSpawnRig` وصل کن.
- **DoD:**
  - [ ] هر دو آرنا (`Arena_A` و `Arena_B`) دارای ۴ نقطه اسپاون دشمن با فاصله ایمن از دیوار (`3m`) و از بازیکن (`~9.9m`) هستند.
  - [ ] `ArenaSpawnRig` روی هر دو آرنا کامل پر و صحنه Save شده است.
- **Acceptance Criteria (AC):**
  - **Given** بازیکن وسط آرنا روی `SpawnPoint_P1`/`P2` ایستاده → **Then** هر ۴ نقطه `EnemySpawn` حداقل `8m` از بازیکن فاصله دارند و داخل محدوده دیوارهای `20m × 20m` هستند.

---

### [AM-P2-T14] ساخت `PlayerUiFocusBridge.cs` + خودآزمایی کامل Track A فاز ۲
- **پوشه/فایل:** `Assets/_Project/Scripts/Player/PlayerUiFocusBridge.cs`
- **Prev:** `AM-P2-T13` | **Depends On:** `AM-P1-T14`, `AM-P2-T04`, `AM-P2-T07`, `AM-P2-T10`, `AM-P2-T12`, `AM-P2-T13` | **Unlocks:** `SYNC-P2`
- **تخمین:** `8 min` | **اولویت:** `Must` | **اسکیل:** `game-qa-playtest`
- **SoD:**
  - *داخل دامنه:* یک پل بسیار کوچک روی `Knight_FP` که با متدهای صریح `EnterUiMode()` (آزاد کردن موس + جلوگیری از Pause/حمله ناخواسته هنگام باز بودن Draft/Shop) و `ExitUiMode()` (برگشت به FPS) وضعیت `CursorController` و `SecondWindRespawn.SetWavePhaseActive(bool)` را هماهنگ می‌کند + **تست کامل یکپارچگی تمام اجزای Track A** روی `Arena_Combat.unity` (حرکت + Mouse Look + دش + ضربه + فلش + آپگرید کارت + مرگ/ری‌اسپاون `Second Wind` + `PlayerMatchProgress`).
  - *خارج از دامنه:* اتصال مستقیم به `DraftPanelUI` یا `WaveSpawner` کامران (این کار داخل `SYNC-P2` انجام می‌شود).
- **راهنما (Guide):**
  1. `PlayerUiFocusBridge.cs` را بساز و روی `Knight_FP.prefab` اضافه کن.
  2. تست کامل تک‌به‌تک: حرکت → دش → زدن مکعب → اعمال ۲ کارت (`Damage` و `MaxHealth`) → شبیه‌سازی مرگ `Second Wind` → `EnterUiMode()` / `ExitUiMode()` → چک `Console`.
- **DoD:**
  - [ ] `PlayerUiFocusBridge.cs` بدون Error کامپایل و روی `Knight_FP.prefab` ذخیره شده است.
  - [ ] چک‌لیست تست کامل Track A فاز ۲ با `Console` تمیز پاس شده است.
- **Acceptance Criteria (AC):**
  - **Given** `EnterUiMode()` صدا زده می‌شود (مثل باز شدن ۳ کارت آپگرید) → **Then** موس فوراً آزاد می‌شود و کلیک چپ روی کارت هیچ ضربه شمشیری نمی‌زند.
  - **Given** `ExitUiMode()` صدا زده می‌شود → **Then** موس دوباره قفل می‌شود و کنترل/دش/مبارزه FPS بدون نیاز به کلیک اضافه فوراً برمی‌گردند.

---

## بخش دوم (Track B — کامران): کارت‌های `KM-P2-T01` تا `KM-P2-T14`

> این بخش دقیقاً بعد از اتمام **`KM-P1-T20`** شروع می‌شود تا کامران بتواند پس از فاز ۱، یکسره فاز ۲ خودش را هم تکمیل کند.

### [KM-P2-T01] اتصال `HealthComponent` و `HitFlashFeedback` روی `TrainingDummy` و `NPC_Basic`
- **پوشه/فایل:** `Assets/_Project/Prefabs/Enemies/TrainingDummy.prefab` و `NPC_Basic.prefab`
- **Prev:** `KM-P1-T20` | **Depends On:** `KM-P1-T07`, `KM-P1-T08`, `AM-P1-T18` (`✅ Done`), `AM-P1-T20b` (`✅ Done`) | **Unlocks:** `KM-P2-T02`
- **تخمین:** `5 min` | **اولویت:** `Must` | **اسکیل:** `game-architecture-coding`
- **SoD:**
  - *داخل دامنه:* افزودن `HealthComponent` و `HitFlashFeedback` امیرمهدی روی هر دو Prefab دشمن (`TrainingDummy` و `NPC_Basic`) تا با شمشیر بازیکن ضربه و فلش بخورند.
  - *خارج از دامنه:* هوش مصنوعی حرکت/حمله (`T02`/`T04`).
- **راهنما (Guide):**
  1. هر دو Prefab را در Prefab Mode باز کن و دو کامپوننت بالا را اضافه و Save کن.
- **DoD:**
  - [ ] هر دو Prefab دارای `HealthComponent` و `HitFlashFeedback` ذخیره شده هستند.
  - [ ] `Console` خطا ندارد.
- **Acceptance Criteria (AC):**
  - **Given** `TrainingDummy` یا `NPC_Basic` جلوی `Knight_FP` قرار دارد → **When** بازیکن ضربه شمشیر می‌زند → **Then** هدف `80ms` فلش می‌زند و `CurrentHp` کم می‌شود.

---

### [KM-P2-T02] ساخت `EnemyUnit.cs` (اتصال `EnemyStats` به `HealthComponent` و مرگ)
- **پوشه/فایل:** `Assets/_Project/Scripts/Enemies/EnemyUnit.cs`
- **Prev:** `KM-P2-T01` | **Depends On:** `KM-P1-T06`, `KM-P2-T01` | **Unlocks:** `KM-P2-T03`
- **تخمین:** `7 min` | **اولویت:** `Must` | **اسکیل:** `game-architecture-coding`
- **SoD:**
  - *داخل دامنه:* اسکریپت مرکزی هر دشمن که `EnemyStats` را می‌گیرد (`ApplyStats(EnemyStats)` برای استفاده از `WaveSpawner`!)، `HealthComponent.Initialize(stats.maxHp)` را صدا می‌زند، هنگام `OnDied` یک رویداد `OnEnemyDied(EnemyUnit)` منتشر می‌کند و پس از فراخوانی دراپ لوت، آبجکت را حذف (`Destroy`) می‌کند.
  - *خارج از دامنه:* منطق حرکت (`T03`) یا حمله (`T04`).
- **راهنما (Guide):**
  1. `EnemyUnit.cs` را در `Scripts/Enemies/` بساز و در `OnEnable`/`OnDisable` به `HealthComponent.OnDied` وصل/قطع شو.
- **DoD:**
  - [ ] `EnemyUnit.cs` بدون Error کامپایل می‌شود و متد `ApplyStats(EnemyStats)` دارد.
- **Acceptance Criteria (AC):**
  - **Given** `EnemyStats_Basic` (`maxHp = 60`) به `NPC_Basic` داده می‌شود → **When** `3` ضربه `20` دمیجی می‌خورد → **Then** دقیقاً بعد از ضربه سوم `OnEnemyDied` شلیک شده و دشمن از صحنه حذف می‌شود.

---

### [KM-P2-T03] ساخت `EnemyChaseAI.cs` (تعقیب بازیکن در آرنای مجزا)
- **پوشه/فایل:** `Assets/_Project/Scripts/Enemies/EnemyChaseAI.cs`
- **Prev:** `KM-P2-T02` | **Depends On:** `KM-P2-T02` | **Unlocks:** `KM-P2-T04`
- **تخمین:** `8 min` | **اولویت:** `Must` | **اسکیل:** `game-architecture-coding`
- **SoD:**
  - *داخل دامنه:* حرکت ساده و قابل اعتماد دشمن به سمت `Transform target` با سرعت `stats.moveSpeed` و توقف در `stats.attackRange` (استفاده از `CharacterController` یا حرکت مسطح `XZ` روی کف `Y = 0` — چون آرناهای Greybox باز هستند و نیاز به NavMesh جداگانه برای دو آرنا نیست! *Fallback سریع و بی‌دردسر؛ اگر بعداً مانع اضافه شد NavMesh با `com.unity.ai.navigation` آماده است*).
  - *خارج از دامنه:* حمله (`T04`) یا Pathfinding بین چند اتاق.
- **راهنما (Guide):**
  1. `EnemyChaseAI.cs` را در `Scripts/Enemies/` بساز و متد `SetTarget(Transform)` و `IsInAttackRange` را عمومی بگذار.
- **DoD:**
  - [ ] دشمن فقط روی صفحه `XZ` می‌چرخد و حرکت می‌کند (کج نمی‌شود و داخل زمین فرو نمی‌رود).
  - [ ] وقتی به فاصله `attackRange` رسید، متوقف می‌شود و `IsInAttackRange == true` برمی‌گرداند.
- **Acceptance Criteria (AC):**
  - **Given** بازیکن در فاصله `8m` از `NPC_Basic` ایستاده → **Then** دشمن با سرعت `EnemyStats.moveSpeed` مستقیم به سمتش می‌آید و در فاصله `~1.8m` می‌ایستد.

---

### [KM-P2-T04] ساخت `EnemyMeleeAttack.cs` (تلگراف `0.35s` + ضربه به `IDamageable`)
- **پوشه/فایل:** `Assets/_Project/Scripts/Enemies/EnemyMeleeAttack.cs`
- **Prev:** `KM-P2-T03` | **Depends On:** `AM-P1-T17` (`✅ Done`), `KM-P2-T03` | **Unlocks:** `KM-P2-T05`
- **تخمین:** `8 min` | **اولویت:** `Must` | **اسکیل:** `game-architecture-coding`, `game-feel-juice`
- **SoD:**
  - *داخل دامنه:* چرخه ۳ فازی حمله دشمن مطابق `game-feel-juice`:
    1. وقتی `IsInAttackRange` و کول‌داون صفر است → **تلگراف (`0.35s`):** بزرگ شدن خفیف (`Scale Punch`) / جلو آمدن `Visor` قبل از ضربه تا بازیکن بتواند جاخالی (`Dash`) بدهد!
    2. بررسی مجدد فاصله پس از تلگراف → اگر بازیکن هنوز داخل برد بود، `IDamageable.TakeDamage(stats.attackDamage, hitPoint)` را روی بازیکن صدا می‌زند.
    3. کول‌داون بر اساس `stats.AttackInterval`.
  - *خارج از دامنه:* ذرات یا SFX (فاز ۴/۵).
- **راهنما (Guide):**
  1. `EnemyMeleeAttack.cs` را در `Scripts/Enemies/` بساز و هنگام `OnDisable` اگر وسط حمله بود Coroutine را متوقف و Scale را ریست کن.
- **DoD:**
  - [ ] بدون هاردکد دمیج و کول‌داون (همه از `EnemyStats`).
  - [ ] تلگراف واضح قبل از اعمال دمیج وجود دارد.
- **Acceptance Criteria (AC):**
  - **Given** دشمن وارد برد حمله می‌شود → **When** بازیکن در طول `0.35s` تلگراف با **`Dash`** عقب می‌پرد → **Then** **هیچ دمیجی نمی‌خورد**!
  - **Given** بازیکن جلوی دشمن می‌ماند → **Then** پس از `0.35s` دقیقاً `stats.attackDamage` (`12`) از جان بازیکن کم می‌شود.

---

### [KM-P2-T05] اتصال کامل اجزای `NPC_Basic.prefab`
- **پوشه/فایل:** `Assets/_Project/Prefabs/Enemies/NPC_Basic.prefab`
- **Prev:** `KM-P2-T04` | **Depends On:** `KM-P1-T16`, `KM-P2-T02`, `KM-P2-T03`, `KM-P2-T04` | **Unlocks:** `KM-P2-T06`
- **تخمین:** `5 min` | **اولویت:** `Must` | **اسکیل:** `game-architecture-coding`
- **SoD:**
  - *داخل دامنه:* وصل کردن `EnemyUnit`، `EnemyChaseAI`، `EnemyMeleeAttack` و `LootDropper` روی `NPC_Basic.prefab` (همراه با `EnemyStats_Basic` و `Pickup_MonsterCan_Classic`).
  - *خارج از دامنه:* ساخت نوع دشمن دوم (فقط اگر بعد از Alpha فرصت بود).
- **راهنما (Guide):**
  1. `NPC_Basic.prefab` را در Prefab Mode باز کن، همه فیلدهای ۴ اسکریپت را وصل کن و Save بزن.
- **DoD:**
  - [ ] روی `NPC_Basic.prefab` هیچ فیلد اجباری خالی (`None`) نمانده است.
  - [ ] در صحنه تست، با مرگ NPC، قوطی سبز کلاسیک دراپ می‌شود.
- **Acceptance Criteria (AC):**
  - **Given** `NPC_Basic` در صحنه با هدف `Player` قرار دارد → **Then** تعقیب می‌کند → تلگراف می‌زند → دمیج می‌زند → با ضربات بازیکن فلش می‌زند و می‌میرد → قوطی مانستر سبز می‌اندازد.

---

### [KM-P2-T06] ساخت `CanPickupCollector.cs` (جمع‌آوری قوطی کلاسیک با Trigger)
- **پوشه/فایل:** `Assets/_Project/Scripts/Economy/CanPickupCollector.cs` • `Pickup_MonsterCan_Classic.prefab`
- **Prev:** `KM-P2-T05` | **Depends On:** `KM-P1-T13`, `KM-P1-T15` | **Unlocks:** `KM-P2-T07`
- **تخمین:** `7 min` | **اولویت:** `Must` | **اسکیل:** `game-architecture-coding`
- **SoD:**
  - *داخل دامنه:* وقتی `Player` (یا آبجکت دارای `CurrencyWallet`) وارد `Trigger` قوطی می‌شود، `wallet.Add(value)` (پیش‌فرض `1`) صدا زده شده و قوطی از صحنه حذف می‌شود. شامل یک شعاع **Magnet Pull** کوتاه (`2.5m`، قابل خاموش کردن با `0`) برای حس جمع‌آوری رضایت‌بخش در FPS!
  - *خارج از دامنه:* صدای جمع‌آوری یا ذرات (فاز ۴/۵).
- **راهنما (Guide):**
  1. `CanPickupCollector.cs` را بساز و روی ریشه `Pickup_MonsterCan_Classic.prefab` (نه فرزند `Visual`) اضافه و Save کن.
- **DoD:**
  - [ ] جمع‌آوری دوگانه (double-collect در یک فریم) با بولین `_collected` جلوگیری شده است.
  - [ ] NPCها یا دیوارها نمی‌توانند قوطی را جمع کنند!
- **Acceptance Criteria (AC):**
  - **Given** `CurrencyWallet` مقدار `0` دارد → **When** بازیکن از کنار قوطی رد می‌شود → **Then** قوطی ناپدید می‌شود و موجودی دقیقاً `+1` می‌شود (نه `+2`).

---

### [KM-P2-T07] افزودن `ApplyDeathPenalty(float fraction)` به `CurrencyWallet.cs`
- **پوشه/فایل:** `Assets/_Project/Scripts/Economy/CurrencyWallet.cs`
- **Prev:** `KM-P2-T06` | **Depends On:** `KM-P1-T15`, `AM-P1-T01` (`✅ Done`) | **Unlocks:** `KM-P2-T08`
- **تخمین:** `4 min` | **اولویت:** `Must` | **اسکیل:** `game-stats-balance`
- **SoD:**
  - *داخل دامنه:* افزودن متد **`int ApplyDeathPenalty(float fraction)`** به `CurrencyWallet.cs` (جفت مستقیم رویداد `SecondWindRespawn.OnCanPenaltyRequested(0.25f)`!) که `Mathf.RoundToInt(ClassicCans * fraction)` را کسر کرده و `OnChanged` را منتشر می‌کند (هرگز منفی نمی‌شود!).
  - *خارج از دامنه:* تغییر در `SecondWindRespawn.cs` (اتصالشان در `SYNC-P2` است).
- **راهنما (Guide):**
  1. فقط همین متد کوچک را به `CurrencyWallet.cs` اضافه کن و با یک عدد نمونه چک کن.
- **DoD:**
  - [ ] موجودی هیچ‌وقت منفی نمی‌شود و رویداد `OnChanged` پس از کسر شلیک می‌شود.
- **Acceptance Criteria (AC):**
  - **Given** موجودی `12` قوطی کلاسیک است → **When** `ApplyDeathPenalty(0.25f)` صدا زده می‌شود → **Then** `3` قوطی کسر شده، مقدار باقی‌مانده `9` است و مقدار برگشتی متد `3` است.

---

### [KM-P2-T08] اتصال مستقیم `WaveSpawner` به `EnemyUnit.OnEnemyDied`
- **پوشه/فایل:** `Assets/_Project/Scripts/Enemies/WaveSpawner.cs`
- **Prev:** `KM-P2-T07` | **Depends On:** `KM-P1-T20`, `KM-P2-T02`, `KM-P2-T05` | **Unlocks:** `KM-P2-T09`
- **تخمین:** `7 min` | **اولویت:** `Must` | **اسکیل:** `game-architecture-coding`
- **SoD:**
  - *داخل دامنه:* هنگام اسپاون هر `NPC_Basic` در `WaveSpawner`، خودش `enemyUnit.ApplyStats(wave.enemyStats)` و `chaseAI.SetTarget(playerTarget)` را صدا می‌زند و به `enemyUnit.OnEnemyDied` گوش می‌دهد تا شمارنده `AliveCount` کم شود (بدون نیاز به دکمه تست دستی فاز ۱!).
  - *خارج از دامنه:* نمایش `DraftPanelUI` (`T11`).
- **راهنما (Guide):**
  1. `WaveSpawner.cs` را به‌روز کن و فیلد `Transform playerTarget` اضافه کن.
- **DoD:**
  - [ ] `AliveCount` دقیقاً با مرگ واقعی هر دشمن کم می‌شود.
  - [ ] وقتی `AliveCount == 0` و همه دشمن‌های آن ویو اسپاون شده‌اند، `OnWaveCleared` دقیقاً یک‌بار شلیک می‌شود.
- **Acceptance Criteria (AC):**
  - **Given** `Wave_01` شامل `3` دشمن است → **When** بازیکن هر ۳ را می‌کشد → **Then** `OnWaveCleared(1)` دقیقاً یک‌بار اجرا می‌شود (حتی قبل از پایان کامل ویو شلیک نمی‌شود).

---

### [KM-P2-T09] ساخت `DraftCardSelector.cs` (انتخاب تصادفی ۳ کارت غیرتکراری)
- **پوشه/فایل:** `Assets/_Project/Scripts/Upgrades/DraftCardSelector.cs`
- **Prev:** `KM-P2-T08` | **Depends On:** `KM-P1-T12` (`✅ Done`) | **Unlocks:** `KM-P2-T10`
- **تخمین:** `5 min` | **اولویت:** `Must` | **اسکیل:** `game-stats-balance`
- **SoD:**
  - *داخل دامنه:* یک کلاس کمکی کوچک که از لیست `UpgradeCardData[] cardPool` (مثلاً ۵ کارت ساخته‌شده در `Data/Upgrades/`) دقیقاً **`3` کارت غیرتکراری** به شکل تصادفی (`Fisher-Yates shuffle`) برمی‌گرداند. اگر استخر کمتر از ۳ کارت داشت، بدون کرش همه موجودی را برمی‌گرداند.
  - *خارج از دامنه:* وزن‌دهی یا Rare Drop (فاز ۴/۵).
- **راهنما (Guide):**
  1. `DraftCardSelector.cs` را در `Scripts/Upgrades/` بساز.
- **DoD:**
  - [ ] `DraftCardSelector.cs` بدون وابستگی به UI و قابل تست سریع است.
- **Acceptance Criteria (AC):**
  - **Given** استخر شامل ۵ کارت است → **When** `PickUniqueCards(pool, 3)` صد بار صدا زده می‌شود → **Then** در همه دفعات دقیقاً ۳ کارت متمایز (بدون کارت تکراری) برگردانده می‌شود.

---

### [KM-P2-T10] به‌روزرسانی `DraftPanelUI.cs` برای استفاده از `DraftCardSelector` و بونوس جایگزین `SpecialAbility`
- **پوشه/فایل:** `Assets/_Project/Scripts/UI/DraftPanelUI.cs`
- **Prev:** `KM-P2-T09` | **Depends On:** `KM-P1-T18`, `KM-P2-T09` | **Unlocks:** `KM-P2-T11`
- **تخمین:** `7 min` | **اولویت:** `Must` | **اسکیل:** `game-level-ui-design`
- **SoD:**
  - *داخل دامنه:* اتصال `DraftPanelUI` به `DraftCardSelector` برای نمایش ۳ کارت غیرتکراری هنگام `ShowDraft()`، بستن پنل پس از انتخاب، و نمایش واضح برچسب **`+5 Classic Cans (Placeholder)`** وقتی `card.isReservedPlaceholder == true` (مطابق `GDD 3.C`).
  - *خارج از دامنه:* انیمیشن یا افکت گرافیکی کارت (فاز ۵).
- **راهنما (Guide):**
  1. `DraftPanelUI.cs` را به‌روز کن و در `UI_Sandbox.unity` با ۵ کارت واقعی تست کن.
- **DoD:**
  - [ ] در هر بار `ShowDraft()` دقیقاً ۳ کارت متفاوت و رنگ قوطی متناظرشان دیده می‌شود.
  - [ ] بعد از کلیک روی کارت، پنل بسته شده و `OnCardSelected` شلیک می‌شود.
- **Acceptance Criteria (AC):**
  - **Given** `DraftPanelUI` باز می‌شود → **Then** هیچ دو کارتی تکراری نیستند و با کلیک روی یکی، پنل فوراً بسته می‌شود و رویداد فقط یک‌بار اجرا می‌شود.

---

### [KM-P2-T11] ساخت `WaveDraftFlowController.cs` (چرخه کامل `Wave 1→Draft→Wave 2→Draft→Wave 3→Draft`)
- **پوشه/فایل:** `Assets/_Project/Scripts/Upgrades/WaveDraftFlowController.cs`
- **Prev:** `KM-P2-T10` | **Depends On:** `KM-P2-T08`, `KM-P2-T10` | **Unlocks:** `KM-P2-T12`
- **تخمین:** `8 min` | **اولویت:** `Must` | **اسکیل:** `game-architecture-coding`
- **SoD:**
  - *داخل دامنه:* اتصال `WaveSpawner.OnWaveCleared` ← باز کردن `DraftPanelUI` ← دریافت کارت انتخاب‌شده ← اعمال کارت (یا `+5 Classic Cans` اگر `isReservedPlaceholder` بود) ← اگر هنوز ویو باقی است شروع ویو بعدی؛ اگر ویو ۳ تمام شد انتشار رویداد **`OnAllWavesCompleted()`** *(نقطه ورود به Shop و PvP در فاز ۳!)*. همچنین ۲ رویداد `OnDraftOpened` و `OnDraftClosed` برای قفل/آزاد کردن موس توسط `PlayerUiFocusBridge` امیرمهدی!
  - *خارج از دامنه:* باز کردن شاپ یا تلپورت به آرنای PvP (فاز ۳).
- **راهنما (Guide):**
  1. `WaveDraftFlowController.cs` را در `Scripts/Upgrades/` بساز و بدون دست زدن به `Arena_Combat` در `UI_Sandbox` با شبیه‌سازی تست کن.
- **DoD:**
  - [ ] هر ۳ ویو و هر ۳ Draft به‌ترتیب `1 → D1 → 2 → D2 → 3 → D3 → Complete` اجرا می‌شوند.
  - [ ] هیچ State کهنه‌ای در `ResetFlow()` باقی نمی‌ماند.
- **Acceptance Criteria (AC):**
  - **Given** `Wave_01` پاکسازی می‌شود → **Then** `OnDraftOpened` شلیک شده و تا قبل از انتخاب کارت، `Wave_02` شروع نمی‌شود.
  - **Given** کارت سوم بعد از `Wave_03` انتخاب می‌شود → **Then** `OnDraftClosed` و سپس `OnAllWavesCompleted` دقیقاً یک‌بار اجرا می‌شوند.

---

### [KM-P2-T12] ساخت `WaveHudUI.cs` (HUD حداقلی فاز ویو در `UI_Sandbox.unity`)
- **پوشه/فایل:** `Assets/_Project/Scripts/UI/WaveHudUI.cs` • `Assets/_Project/Scenes/UI_Sandbox.unity`
- **Prev:** `KM-P2-T11` | **Depends On:** `KM-P1-T17`, `AM-P1-T18` (`✅ Done`), `KM-P1-T15` | **Unlocks:** `KM-P2-T13`
- **تخمین:** `10 min` | **اولویت:** `Must` | **اسکیل:** `game-level-ui-design`
- **SoD:**
  - *داخل دامنه:* ساخت یک Prefab HUD بسیار تمیز و حداقلی (مطابق `game-level-ui-design`) با ۴ اطلاعات ضروری در طول ویو:
    1. نوار جان **`HP`** (`current / max`)
    2. شماره ویو (**`Wave 1/3`**)
    3. تعداد قوطی کلاسیک (**`Cans: X`** با آیکون سبز نئون)
    4. وضعیت حریف (**`Opponent: Wave X/3`**)
  - به‌همراه متدهای ساده `SetHp(cur, max)`، `SetWave(cur, total)`، `SetCans(count)` و `SetOpponentWave(cur, total)` (بدون وابستگی سخت به NGO!).
  - *خارج از دامنه:* منوی شاپ، Crosshair یا انیمیشن‌های پولیش (فاز ۳ و ۵).
- **راهنما (Guide):**
  1. در `UI_Sandbox.unity` روی Canvas یک پنل HUD با `Anchor`های درست (مناسب `1280×720` و `1920×1080`) بساز و `WaveHudUI.cs` را رویش بگذار و به Prefab تبدیل کن.
- **DoD:**
  - [ ] هر ۴ المان در `1280×720` و `1920×1080` بدون بریدگی و هم‌پوشانی دیده می‌شوند.
  - [ ] `WaveHudUI` به عنوان Prefab ذخیره شده است.
- **Acceptance Criteria (AC):**
  - **Given** `SetHp(75, 100)`، `SetWave(2, 3)`، `SetCans(9)` و `SetOpponentWave(1, 3)` صدا زده می‌شوند → **Then** هر ۴ عدد و طول نوار HP دقیقاً آپدیت می‌شوند.

---

### [KM-P2-T13] افزودن بنر شمارش معکوس `Second Wind` به `WaveHudUI`
- **پوشه/فایل:** `Assets/_Project/Scripts/UI/WaveHudUI.cs` (و Prefab HUD)
- **Prev:** `KM-P2-T12` | **Depends On:** `KM-P2-T12`, `AM-P2-T09` | **Unlocks:** `KM-P2-T14`
- **تخمین:** `5 min` | **اولویت:** `Must` | **اسکیل:** `game-level-ui-design`
- **SoD:**
  - *داخل دامنه:* یک Overlay ساده و نیمه‌شفاف وسط صفحه در Prefab HUD با متن **`Respawning in 3...`** (و نمایش پیام کوتاه **`-25% Cans`**) + متدهای `ShowRespawnCountdown(float seconds)` و `HideRespawnCountdown()` تا مستقیم به `SecondWindRespawn.OnRespawnTick` وصل شود.
  - *خارج از دامنه:* تغییر منطق `SecondWindRespawn`.
- **راهنما (Guide):**
  1. داخل Prefab HUD یک Panel نیمه‌شفاف غیرفعال (`SetActive(false)`) اضافه کن و به `WaveHudUI.cs` وصل کن.
- **DoD:**
  - [ ] در حالت عادی بنر مخفی است و دید FPS بازیکن را نمی‌گیرد.
  - [ ] در زمان شمارش معکوس واضح و خوانا نمایش داده می‌شود و در پایان دوباره مخفی می‌گردد.
- **Acceptance Criteria (AC):**
  - **Given** `ShowRespawnCountdown(2.4f)` صدا زده می‌شود → **Then** بنر نمایش می‌دهد `Respawning in 3...` (سقف عدد صحیح با `Mathf.CeilToInt`) و با `HideRespawnCountdown()` فوراً ناپدید می‌شود.

---

### [KM-P2-T14] تست کامل Track B به‌صورت مستقل (Wave + AI + Drops + Draft + HUD)
- **پوشه/فایل:** صحنه تست داخل `UI_Sandbox.unity` (یا Prefab تست موقت Track B)
- **Prev:** `KM-P2-T13` | **Depends On:** `KM-P2-T01..T13` | **Unlocks:** `SYNC-P2`
- **تخمین:** `10 min` | **اولویت:** `Must` | **اسکیل:** `game-qa-playtest`
- **SoD:**
  - *داخل دامنه:* اجرای کامل چرخه ویوهای ۱ تا ۳ روی صحنه تست بدون دست زدن به `Arena_Combat.unity` امیرمهدی: دشمن‌ها ظاهر شوند، تعقیب کنند، تلگراف بزنند، بمیرند، قوطی سبز بیندازند، قوطی جمع شود، پس از هر ویو ۳ کارت غیرتکراری باز شود و HUD همه اعداد را درست نشان دهد.
  - *خارج از دامنه:* ادغام با آنلاین NGO (`SYNC-P2`).
- **راهنما (Guide):**
  1. تست کامل را اجرا کن و هر خطای کنسول یا عدد عجیب را در `Phase Gate Log` یادداشت کن.
- **DoD:**
  - [ ] تمام ۳ ویو و ۳ Draft بدون Soft-Lock، بدون خطای `NullReferenceException` و با شمارش دقیق ارز تمام می‌شوند.
- **Acceptance Criteria (AC):**
  - **Given** بازیکن از `Wave 1` شروع می‌کند → **When** همه دشمنان ۳ ویو را حذف و قوطی‌ها را جمع و ۳ کارت را انتخاب می‌کند → **Then** دقیقاً به `OnAllWavesCompleted()` می‌رسد و HUD عدد نهایی قوطی‌ها و `Wave 3/3` را درست نشان می‌دهد.

---

## گیت ادغام و نقد انتقادی مشترک (`SYNC-P2`)
- **مالک:** امیرمهدی + کامران | **Depends On:** `AM-P2-T01..T14` **و** `KM-P2-T01..T14` | **Unlocks:** `Phase 3 (Alpha)`
- **هدف:** ادغام تمیز Track A + Track B در `Main_Game.unity` (اتصال `PlayerUpgradeReceiver` + `PlayerUiFocusBridge` + `SecondWindRespawn` + `CurrencyWallet` + `WaveDraftFlowController` + `WaveHudUI` + `PlayerMatchProgress` + `ArenaSpawnRig`) + اجرای نقد انتقادی **`game-critical-review` (`Keep / Fix / Cut`)** و باز کردن فاز ۳ (شاپ قبل دوئل + 1v1 PvP زنده + منوی شروع).
- **Acceptance Criteria (AC):**
  - **Given** دو بازیکن آنلاین (Host + Client) وارد `Main_Game.unity` می‌شوند → **When** هرکدام در آرنای خودش ۳ ویو NPC را می‌کشد، قوطی سبز جمع می‌کند، ۳ کارت Draft می‌گیرد و دیگری یک‌بار می‌میرد (`Second Wind`) → **Then** هر دو مستقل تا `OnAllWavesCompleted` پیش می‌روند و روی HUD همدیگر **`Opponent: Wave X/3`** به‌درستی آپدیت می‌شود!
