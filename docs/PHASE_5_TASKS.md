# جزئیات میکروتسک‌های فاز ۵ (Special Abilities, Onboarding, Juice & Polish) — `MonsterKnight`

این فایل مرجع کامل کارت‌های **فاز ۵** است — هم‌راستا با [GDD.md](./GDD.md) *(بخش `3.F` ابیلیتی‌های خاص مانستر)*، [BALANCE_TABLE.md](./BALANCE_TABLE.md)، [STYLE_BIBLE.md](./STYLE_BIBLE.md)، [TASK_TEMPLATE.md](./TASK_TEMPLATE.md) و [PLAN_GANTT.md](./PLAN_GANTT.md).

> [!IMPORTANT]
> **گیت ورود (Entry Gate):** فاز ۵ با درخواست صریح کاربر برنامه‌ریزی شده است؛ اجرای تسک‌ها بعد از اتمام **`AM-P4-T18`** و گیت‌های **`SYNC-P3` / `SYNC-P4`** (`Keep / Fix / Cut`) آغاز می‌شود. تا آن زمان نشانگر `CURRENT_TASK_AMIRMAHDI` روی `AM-P4-T18` باقی می‌ماند.

- **امیرمهدی (`Track A`):** **`AM-P5-T01` تا `AM-P5-T14`** *(۱۴ میکروتسک)*
  - بلوک A1 (`T01–T04`): قفل طراحی + هسته داده‌محور مشترک (`SpecialAbilityType`, `StatusEffectSpec`, `PlayerSpecialAbilityHolder`, `StatusEffectReceiver`)
  - بلوک A2 (`T05–T09`): اتصال به `MeleeAttack` + سینک کامل آنلاین سرور-محور در `1v1 PvP` (`Burn`, `Slow`, `Lifesteal`, `ShieldBreaker`) + ریست کامل در `Rematch`
  - بلوک A3 (`T10–T14`): پولیش حس مبارزه (`WeaponElementGlow`, VFX/SFX وضعیت، `Input Buffer 120ms`، `Dash FOV Kick`) و تست آنلاین ۲ نفره فاز ۵
- **کامران (`Track B`):** **`KM-P5-T01` تا `KM-P5-T14`** *(۱۴ میکروتسک)*
  - بلوک B1 (`T01–T05`): جایگزینی کامل `Placeholder` کارت و شاپ بنفش با ۴ ابیلیتی واقعی + آپدیت `STYLE_BIBLE.md` + نشانگر ابیلیتی در کارت و شاپ
  - بلوک B2 (`T06–T10`): آموزش بدون متن (`ControlsHintOverlay`)، نشانگرهای وضعیت (`Burn/Slow/Lifesteal/ShieldBreaker`) روی HUD و انیمیشن‌های ظریف Draft/Shop
  - بلوک B3 (`T11–T14`): ممیزی بالانس ابیلیتی‌ها در `BALANCE_TABLE.md`، تست رفتار NPC زیر `Burn/Slow`، پولیش نهایی `720p/1080p` و QA مستقل Track B
- **گیت ادغام فاز ۵:** **`SYNC-P5`** *(ادغام در `Main_Game.unity` + نقد **`Keep / Fix / Cut`** → باز شدن **فاز ۶: Feature Freeze, Blind Playtest & Final PC Build**)*

---

## ۱. لیست طراحی ابیلیتی‌های خاص مانستر (`GDD 3.F` — پیشنهادی برای قفل در `AM-P5-T01`)

| # | ابیلیتی | رنگ / هویت بصری | اثر روی ضربه (`On-Hit`) | عدد پایه پیشنهادی *(سازگار با `BALANCE_TABLE.md`)* | قانون Stack | اولویت `MoSCoW` |
|---:|---|---|---|---|---|---|
| **1** | **`Burn`** *(آتشین)* | نارنجی-قرمز (`#FF5A1F`) | هدف را می‌سوزاند (DOT) | **`2.0s` — هر `0.5s` برابر `2 DMG` (`8 DMG` کل)** | تمدید زمان (بدون جمع بی‌نهایت!) | **`Must`** |
| **2** | **`Slow`** *(یخی/آبی-بنفش)* | فیروزه‌ای یخی (`#33D6FF`) | حرکت حریف/NPC را کند می‌کند | **`2.0s` — `-30%` سرعت حرکت** | تمدید زمان | **`Must`** |
| **3** | **`Lifesteal`** *(مکنده انرژی)* | سبز-زمردی تند (`#00FF88`) | بخشی از دمیج واقعی را به HP برمی‌گرداند | **`15%` از دمیج واردشده** *(سقف = `MaxHp`)* | فوری روی هر برخورد غیربلاک | **`Should`** |
| **4** | **`ShieldBreaker`** *(شکننده گارد)* | بنفش نئون (`#9D4EDD`) | ضد بیلد `Block` (دشمنان دفاعی) | در حالت `Block`: **کاهش دمیج `-75% → -40%`** *(بی‌اثر روی `Parry`!)* | فقط روی ضربه به گارد | **`Could`** *(Cut-Line اول)* |

> **قانون باز شدن در مچ (بدون پیچیدگی):** هر بازیکن در طول مچ **۱ ابیلیتی فعال** نگه می‌دارد (با گرفتن کارت بنفش `Draft` یا خرید `Purple Monster` با `15 Cans` از شاپ، یک ابیلیتی باز/تعویض می‌شود؛ پیش‌فرض امن برای تست سریع: کارت/شاپ به `Burn` / `Slow` / `Lifesteal` / `ShieldBreaker` اشاره دارند).

### Cut-Line فاز ۵ (در صورت کمبود وقت قبل از Feature Freeze)
1. ابتدا **`ShieldBreaker`** (`Could`) حذف می‌شود → تمرکز روی **`Burn` + `Slow` + `Lifesteal`**.
2. سپس انیمیشن‌های اضافه کارت/شاپ و `Dash FOV Kick` ساده یا حذف می‌شوند.
3. **هرگز حذف نمی‌شود:** `Burn` + `Slow` + سینک آنلاین `PvP` + ریست `Rematch` + `ControlsHintOverlay` (آموزش بدون متن).

---

## ۲. نمودار وابستگی فاز ۵ (دو شاخه موازی + `SYNC-P5`)

```mermaid
flowchart LR
    S4["SYNC-P4 ✅"] --> A01["AM-P5-T01<br/>Lock 3-4 Abilities"]
    A01 --> A02["AM-P5-T02<br/>SpecialAbilitySpec SO"]
    A02 --> A03["AM-P5-T03<br/>AbilityHolder"]
    A03 --> A04["AM-P5-T04<br/>StatusEffectReceiver"]
    A04 --> A05["AM-P5-T05<br/>Melee On-Hit Hook"]
    A05 --> A06["AM-P5-T06<br/>Net Ability Sync"]
    A06 --> A07["AM-P5-T07<br/>Server Burn DOT"]
    A07 --> A08["AM-P5-T08<br/>Slow & Lifesteal Sync"]
    A08 --> A09["AM-P5-T09<br/>ShieldBreak + Rematch"]
    A09 --> A10["AM-P5-T10<br/>WeaponElementGlow"]
    A10 --> A11["AM-P5-T11<br/>Status VFX & SFX"]
    A11 --> A12["AM-P5-T12<br/>Input Buffer 120ms"]
    A12 --> A13["AM-P5-T13<br/>Dash FOV Kick"]
    A13 --> A14["AM-P5-T14<br/>Online 2P QA"]
    A14 --> S5["SYNC-P5<br/>Keep/Fix/Cut"]

    S4 --> K01["KM-P5-T01<br/>4 Ability Assets"]
    K01 --> K02["KM-P5-T02<br/>Wire Purple Cards"]
    K02 --> K03["KM-P5-T03<br/>Purple Shop Item"]
    K03 --> K04["KM-P5-T04<br/>STYLE_BIBLE Colors"]
    K04 --> K05["KM-P5-T05<br/>Ability Badges UI"]
    K05 --> K06["KM-P5-T06<br/>ControlsHintOverlay"]
    K06 --> K07["KM-P5-T07<br/>Wave 1 Signposting"]
    K07 --> K08["KM-P5-T08<br/>StatusBadgeHud"]
    K08 --> K09["KM-P5-T09<br/>Quick Retry / UX"]
    K09 --> K10["KM-P5-T10<br/>Card/Shop Pop Juice"]
    K10 --> K11["KM-P5-T11<br/>Balance Table Sec 8"]
    K11 --> K12["KM-P5-T12<br/>NPC Burn/Slow Test"]
    K12 --> K13["KM-P5-T13<br/>720p/1080p Final UI"]
    K13 --> K14["KM-P5-T14<br/>Track B P5 E2E QA"]
    K14 --> S5
```

---

## ۳. بخش اول (Track A — امیرمهدی): کارت‌های `AM-P5-T01` تا `AM-P5-T14`

### بلوک A1: قفل طراحی و هسته داده‌محور (`Core` + `Player` + `Combat`)

| # | ID | میکروتسک (دقیقاً ۱ خروجی) | Prev | Depends On | Unlocks | تخمین | اولویت | اسکیل |
|---|---|---|---|---|---|---|---|---|
| 1 | `AM-P5-T01` | قفل لیست نهایی ابیلیتی‌ها (`Burn`, `Slow`, `Lifesteal`, `ShieldBreaker`) و شرط بازشدن در `GDD.md` | `SYNC-P4` | `SYNC-P4` | `AM-P5-T02` | 5m | `Must` | `game-ideation-pitch` |
| 2 | `AM-P5-T02` | ساخت `SpecialAbilityType.cs` و `SpecialAbilitySpec.cs` (`ScriptableObject`) در `Scripts/Core/` | `AM-P5-T01` | `AM-P5-T01` | `AM-P5-T03` | 6m | `Must` | `game-architecture-coding` |
| 3 | `AM-P5-T03` | ساخت `PlayerSpecialAbilityHolder.cs` (اتصال به `PlayerUpgradeReceiver.OnSpecialAbilityCardPicked` و `ShopTransactionController.OnSpecialAbilityPurchased`) | `AM-P5-T02` | `AM-P5-T02` | `AM-P5-T04` | 7m | `Must` | `game-architecture-coding` |
| 4 | `AM-P5-T04` | ساخت `StatusEffectReceiver.cs` (`Burn`, `Slow`, بدون Stack بی‌نهایت، رویدادهای `OnStatusStarted/Updated/Ended`) | `AM-P5-T03` | `AM-P5-T02` | `AM-P5-T05` | 8m | `Must` | `game-architecture-coding` |

**معیار پذیرش بلوک A1:**
- `AM-P5-T01`: تصمیم رسمی روی ۳ یا ۴ ابیلیتی و اعداد پایه در `GDD.md` ثبت و از Backlog خارج شده باشد.
- `AM-P5-T02`: منوی `Create → MonsterKnight → Special Ability Spec` فعال و بدون وابستگی به NGO باشد.
- `AM-P5-T03`: دریافت کارت/آیتم شاپ `SpecialAbility` دقیقاً `ActiveAbility` را ست و `OnAbilityChanged` را شلیک کند.
- `AM-P5-T04`: اعمال `Burn` روی `TrainingDummy` در هر `0.5s` دقیقاً `2 DMG` کم کند و تمدید `Burn` فقط تایمر را ریست کند.

### بلوک A2: اتصال مبارزه و همگام‌سازی آنلاین `1v1 PvP`

| # | ID | میکروتسک (دقیقاً ۱ خروجی) | Prev | Depends On | Unlocks | تخمین | اولویت | اسکیل |
|---|---|---|---|---|---|---|---|---|
| 5 | `AM-P5-T05` | اتصال `MeleeAttack.OnHitTarget` به اعمال محلی `Burn`/`Slow`/`Lifesteal` روی NPCها | `AM-P5-T04` | `AM-P5-T03, T04` | `AM-P5-T06` | 7m | `Must` | `game-architecture-coding` |
| 6 | `AM-P5-T06` | افزودن سینک `SyncedAbilityType` در `NetworkPlayerStatsSync.cs` (معتبرسازی سمت سرور) | `AM-P5-T05` | `AM-P5-T03, AM-P3-T06` | `AM-P5-T07` | 7m | `Must` | `using-unity` (`build-multiplayer-game`) |
| 7 | `AM-P5-T07` | اجرای سرور-محور `Burn DOT` در `NetworkPvPCombat.cs` + `Rpc(SendTo.Everyone)` برای نمایش وضعیت | `AM-P5-T06` | `AM-P5-T06, AM-P3-T07` | `AM-P5-T08` | 9m | `Must` | `using-unity` (`build-multiplayer-game`) |
| 8 | `AM-P5-T08` | همگام‌سازی `Slow` (ضریب سرعت در `FirstPersonMotor`) و `Lifesteal` (هیل سرور-محور تا سقف `MaxHp`) | `AM-P5-T07` | `AM-P5-T07` | `AM-P5-T09` | 8m | `Must` | `using-unity` (`build-multiplayer-game`) |
| 9 | `AM-P5-T09` | افزودن `ShieldBreaker` *(بی‌اثر روی `Parry`)* + ریست کامل ابیلیتی و دیباف‌ها در `NetworkRematchController.cs` | `AM-P5-T08` | `AM-P5-T08, AM-P3-T09` | `AM-P5-T10` | 7m | `Should` | `game-architecture-coding` |

**معیار پذیرش بلوک A2:**
- هیچ `Burn`/`Lifesteal` توسط کلاینت جعل نمی‌شود (۱۰۰٪ سرور-محور).
- روی `Parry` موفق هیچ دیبافی اعمال نمی‌شود (`0%` دمیج و `Stagger 0.6s`).
- پس از **`Rematch`**، هر دو بازیکن با **`ActiveAbility = None`** و **صفر دیباف باقی‌مانده** وارد `Wave 1` می‌شوند.

### بلوک A3: حس بازی (`Juice`)، خوانایی مبارزه و QA آنلاین فاز ۵

| # | ID | میکروتسک (دقیقاً ۱ خروجی) | Prev | Depends On | Unlocks | تخمین | اولویت | اسکیل |
|---|---|---|---|---|---|---|---|---|
| 10 | `AM-P5-T10` | ساخت `WeaponElementGlow.cs` (تغییر رنگ هاله تیغه/Trail بر اساس ابیلیتی فعال با `MaterialPropertyBlock`) | `AM-P5-T09` | `AM-P5-T03, AM-P4-T09` | `AM-P5-T11` | 6m | `Should` | `game-feel-juice` |
| 11 | `AM-P5-T11` | VFX و SFX اختصاصی وضعیت (`Burn` شعله ریز + صدای سوختن نرم، `Slow` یخی، `Lifesteal` پالس سبز) | `AM-P5-T10` | `AM-P5-T07, T08, AM-P4-T13` | `AM-P5-T12` | 8m | `Should` | `game-feel-juice` |
| 12 | `AM-P5-T12` | افزودن `Input Buffer (120ms)` به `MeleeAttack.cs` برای زنجیره‌زدن نرم و پاسخ‌گو کمبوی ۱-۲-۳ | `AM-P5-T11` | `AM-P3-T11` | `AM-P5-T13` | 6m | `Must` | `game-feel-juice` |
| 13 | `AM-P5-T13` | افزودن `Dash FOV Kick` ملایم (`+4°` در `0.15s`) روی `PlayerCamera` (تنظیم‌شدنی/خاموش‌پذیر در Inspector) | `AM-P5-T12` | `AM-P2-T06` | `AM-P5-T14` | 5m | `Could` | `game-feel-juice` |
| 14 | `AM-P5-T14` | تست آنلاین ۲ نفره فاز ۵ (`Editor + Windows Build`): هر ۴ ابیلیتی + `Parry` ضددیباف + `3× Rematch` | `AM-P5-T13` | `AM-P5-T01..T13` | `SYNC-P5` | 12m | `Must` | `game-qa-playtest` |

---

## ۴. بخش دوم (Track B — کامران): کارت‌های `KM-P5-T01` تا `KM-P5-T14`

### بلوک B1: داده‌ها و هویت بصری ابیلیتی‌های خاص

| # | ID | میکروتسک (دقیقاً ۱ خروجی) | Prev | Depends On | Unlocks | تخمین | اولویت | اسکیل |
|---|---|---|---|---|---|---|---|---|
| 1 | `KM-P5-T01` | ساخت فایل‌های داده `Ability_Burn.asset`، `Ability_Slow.asset`، `Ability_Lifesteal.asset` و `Ability_ShieldBreaker.asset` | `SYNC-P4` | `AM-P5-T02` | `KM-P5-T02` | 6m | `Must` | `game-stats-balance` |
| 2 | `KM-P5-T02` | جایگزینی برچسب `Placeholder` در `Card_SpecialAbility.asset` (یا افزودن کارت‌های `Burn/Slow/Lifesteal` به استخر `Draft`) | `KM-P5-T01` | `KM-P5-T01, KM-P2-T09` | `KM-P5-T03` | 7m | `Must` | `game-level-ui-design` |
| 3 | `KM-P5-T03` | جایگزینی `Placeholder` در `Shop_Purple_Special.asset` (`15 Cans`) با توضیح دقیق و شفاف اثر ابیلیتی | `KM-P5-T02` | `KM-P5-T01, KM-P3-T02` | `KM-P5-T04` | 5m | `Must` | `game-level-ui-design` |
| 4 | `KM-P5-T04` | آپدیت [STYLE_BIBLE.md](./STYLE_BIBLE.md) با کد هگز ۴ ابیلیتی (`#FF5A1F`, `#33D6FF`, `#00FF88`, `#9D4EDD`) + رنگ هاله | `KM-P5-T03` | `KM-P5-T01` | `KM-P5-T05` | 4m | `Should` | `game-assets-pipeline` |
| 5 | `KM-P5-T05` | نمایش تگ کوتاه رنگی (`BURN`, `SLOW`, `LEECH`, `BREAK`) روی `UpgradeCardView` و `ShopItemView` | `KM-P5-T04` | `KM-P5-T02, T03` | `KM-P5-T06` | 6m | `Should` | `game-level-ui-design` |

### بلوک B2: آموزش بدون متن (`Zero-Wall-of-Text`), HUD وضعیت و انیمیشن UI

| # | ID | میکروتسک (دقیقاً ۱ خروجی) | Prev | Depends On | Unlocks | تخمین | اولویت | اسکیل |
|---|---|---|---|---|---|---|---|---|
| 6 | `KM-P5-T06` | ساخت `ControlsHintOverlay.cs` + Prefab کلیدهای جمع‌وجور (`WASD` / `LMB` / `RMB` / `Shift`) که پس از انجام هر حرکت محو می‌شود | `KM-P5-T05` | `KM-P3-T14` | `KM-P5-T07` | 8m | `Must` | `game-level-ui-design` |
| 7 | `KM-P5-T07` | خوانایی شروع `Wave 1` (`Signposting`): نشانه کوتاه `WAVE 1` + جهت اولین اسپاون / pickup قوطی بدون پاراگراف متنی | `KM-P5-T06` | `KM-P2-T12, AM-P4-T06` | `KM-P5-T08` | 6m | `Should` | `game-level-ui-design` |
| 8 | `KM-P5-T08` | ساخت `StatusBadgeHud.cs` روی `WaveHudUI` و `DuelHudUI` (آیکون ابیلیتی فعال خودت + بج `Burn`/`Slow` روی خود و حریف) | `KM-P5-T07` | `AM-P5-T04, KM-P3-T10` | `KM-P5-T09` | 9m | `Must` | `game-level-ui-design` |
| 9 | `KM-P5-T09` | پولیش UX گذارها: میانبر `R`/`Enter` در `WinnerScreen` (Rematch) و نمایش واضح تعداد `Wave` و `Cans` باقی‌مانده در `WaitingUI` | `KM-P5-T08` | `KM-P3-T06, T11` | `KM-P5-T10` | 6m | `Should` | `game-level-ui-design` |
| 10 | `KM-P5-T10` | انیمیشن‌های سبک UI (پاپ انتخاب کارت در `DraftPanel`، لرزش کوتاه وقتی قوطی کم است در `ShopItemView`, پالس `3-2-1-FIGHT!`) | `KM-P5-T09` | `KM-P4-T14` | `KM-P5-T11` | 8m | `Could` | `game-feel-juice` |

### بلوک B3: بالانس ابیلیتی‌ها، سازگاری NPC و QA مستقل فاز ۵

| # | ID | میکروتسک (دقیقاً ۱ خروجی) | Prev | Depends On | Unlocks | تخمین | اولویت | اسکیل |
|---|---|---|---|---|---|---|---|---|
| 11 | `KM-P5-T11` | افزودن بخش ۸ به [BALANCE_TABLE.md](./BALANCE_TABLE.md): اثر `Burn`, `Slow`, `Lifesteal`, `ShieldBreaker` روی `TTK` دوئل | `KM-P5-T10` | `AM-P4-T15, KM-P5-T01` | `KM-P5-T12` | 7m | `Must` | `game-stats-balance` |
| 12 | `KM-P5-T12` | اتصال و تست `StatusEffectReceiver` روی `NPC_Basic`, `NPC_Ranged`, `NPC_Horseman`/`Rider` (`Slow` سرعت AI را کم و `Burn` آن را می‌کشد) | `KM-P5-T11` | `AM-P5-T04, KM-P4-T08` | `KM-P5-T13` | 8m | `Must` | `game-qa-playtest` |
| 13 | `KM-P5-T13` | بررسی نهایی کنتراست، فونت و عدم بریدگی تمام بج‌ها و `ControlsHintOverlay` در `1280×720` و `1920×1080` | `KM-P5-T12` | `KM-P5-T05..T10` | `KM-P5-T14` | 6m | `Must` | `game-level-ui-design` |
| 14 | `KM-P5-T14` | تست کامل مستقل Track B فاز ۵ (Draft → Shop → NPC Burn/Slow → HUD Status → Winner) با صفر `NullRef` | `KM-P5-T13` | `KM-P5-T01..T13` | `SYNC-P5` | 10m | `Must` | `game-qa-playtest` |

---

## ۵. گیت ادغام فاز ۵ (`SYNC-P5`)

| ID | مالک | دامنه | Depends On | Unlocks | DoD / AC |
|---|---|---|---|---|---|
| **`SYNC-P5`** | **امیرمهدی + کامران** | ادغام ابیلیتی‌های خاص (`Burn/Slow/Lifesteal/ShieldBreaker`)، `StatusBadgeHud`، `ControlsHintOverlay` و `Input Buffer` در `Main_Game.unity` + اجرای نقد انتقادی **`game-critical-review` (`Keep / Fix / Cut`)** | `AM-P5-T01..T14`, `KM-P5-T01..T14` | **Phase 6 (`Feature Freeze, Blind Playtest & PC Build`)** | **AC:** بازیکن تازه‌وارد در ۱۰ ثانیه اول بدون توضیح صوتی/متنی می‌فهمد چه کند، هر ۴ (یا ۳) ابیلیتی آنلاین سینک می‌شوند، `Parry` ضددیباف است، `3× Rematch` تمیز است و صفر باگ `P0`/`P1` باقی می‌ماند. |
