# جزئیات میکروتسک‌های فاز ۵ (Capsule + 2 Procedural Arms + Skills `1/2/3` + UI Integration) — `MonsterKnight`

این فایل مرجع به‌روزشده **فاز ۵** است — مطابق جهت‌گیری جدید کاربر:
1. **ظاهر تمیز و انیمیشن‌پذیر کاراکتر:** حذف مدل بی‌انیمیشن `KayKit Knight.fbx` از `BodyVisual` و بازگشت به **کپسول عادی رنگی** (`P1 #44FF1A` / `P2 #00B4FF` + `Visor` رو به `+Z`) همراه با **۲ دست مفصلی (`LeftArmPivot` / `RightArmPivot`)** که شمشیر و سپر را در دست دارند و تمام حرکت‌ها/مهارت‌ها **با کد** انیمیشن می‌خورند.
2. **۳ مهارت فعال شمشیر روی کلیدهای `1`، `2` و `3`** (اعداد دقیق و پایدار در [BALANCE_TABLE.md](./BALANCE_TABLE.md) بخش ۸ ذخیره شده‌اند):
   - **`1` — `Dash Thrust`:** دش به جلو + شمشیر صاف مستقیم روبه‌روی بازیکن (`26 DMG`, `CD 5.0s`)
   - **`2` — `Whirlwind Spin`:** بالا آوردن دو دست بالای سر (تلگراف پیشنهادی **`0.55s`** — قابل تنظیم تا `5.0s` در Inspector!) + چرخش کامل و واضح **`360°`** شمشیر برای **`2.6s`** (`8 DMG / tick`, `CD 11.0s`)
   - **`3` — `Leap Slam`:** پرش به هوا و کمی جلو + ضربه سنگین از بالا (`40 DMG`, `AoE r=3.2m`, `CD 9.0s`)
3. **اتصال UI مهارت‌ها و UX:** نمایش آیکون/کول‌داون `1 / 2 / 3` + آموزش کوتاه کلیدها (`ControlsHintOverlay`) + گیت `SYNC-P4` برای ادغام کامل ۱۲ Prefab UI کامران در `Main_Game.unity`.

---

## ۱. جدول مهارت‌ها و اعداد پایدار (خلاصه از [BALANCE_TABLE.md](./BALANCE_TABLE.md) بخش ۸)

| کلید | مهارت | Windup / Active | دمیج پایه (`@18 DMG`) | ضریب از `AttackDamage` | کول‌داون |
|---:|---|---|---:|---:|---:|
| **`1`** | `Dash Thrust` | `0.08s` + `0.24s` (`4.5m` جلو) | **`26 DMG`** | `1.45×` | `5.0s` |
| **`2`** | `Whirlwind Spin` | `0.55s`* دست بالا + `2.60s` چرخش (`7` تیک) | **`8 DMG / tick`** (`56` max) | `0.45× / tick` | `11.0s` |
| **`3`** | `Leap Slam` | `0.50s` پرش (`+2.2m` بالا, `4.0m` جلو) + `0.15s` فرود | **`40 DMG`** (`AoE 3.2m`) | `2.22×` | `9.0s` |

> **\*توصیه طراحی درباره مهارت `2`:** در دوئل `8–15s`، **۵ ثانیه** دست بالا نگه داشتن باعث باخت سریع بازیکن می‌شود؛ پیش‌فرض روی **`0.55s`** گذاشته می‌شود تا هم حرکت بالا آوردن دست کاملاً دیده شود و هم بازی سریع و عادلانه بماند (ولی `windupDuration` کاملاً در `SwordSkillSpec.asset` قابل تنظیم است!).

---

## ۲. بخش اول (Track A — امیرمهدی): کارت‌های `AM-P5-T01` تا `AM-P5-T14`

### بلوک A1: کپسول ۲-دست و سیستم انیمیشن کدی (`Procedural Rig & Animator`)

| # | ID | میکروتسک (دقیقاً ۱ خروجی) | Prev | Depends On | Unlocks | تخمین | اولویت | اسکیل |
|---|---|---|---|---|---|---|---|---|
| 1 | `AM-P5-T01` | بازگرداندن `BodyVisual` در `Knight_FP.prefab` به **کپسول تمیز + `Visor` + `TeamRing`** و ساخت **۲ دست مفصلی (`LeftArmPivot` / `RightArmPivot`)** حامل شمشیر و سپر (بدون Collider!) | `AM-P4-T18` | `AM-P4-T18` | `AM-P5-T02` | 8m | `Must` | `game-assets-pipeline` |
| 2 | `AM-P5-T02` | ساخت `KnightProceduralAnimator.cs` برای انیمیشن کدی **Idle، Walk Swing، Combo 1/2/3، Block/Guard، Parry و Stagger** روی هر ۲ دست و تنه (هم محلی و هم قابل مشاهده توسط حریف!) | `AM-P5-T01` | `AM-P5-T01` | `AM-P5-T03` | 10m | `Must` | `game-feel-juice` |
| 3 | `AM-P5-T03` | افزودن اکشن‌های `Skill1` (`<Keyboard>/1`)، `Skill2` (`<Keyboard>/2`) و `Skill3` (`<Keyboard>/3`) به `PlayerInputActions.inputactions` | `AM-P5-T02` | `AM-P1-T07` | `AM-P5-T04` | 4m | `Must` | `game-architecture-coding` |
| 4 | `AM-P5-T04` | ساخت `SwordSkillSpec.cs` (`ScriptableObject`) + فایل `DefaultSwordSkills.asset` با تمام اعداد [BALANCE_TABLE.md](./BALANCE_TABLE.md) بخش ۸ | `AM-P5-T03` | `AM-P5-T03` | `AM-P5-T05` | 6m | `Must` | `game-stats-balance` |

### بلوک A2: ۳ مهارت فعال شمشیر + انیمیشن‌های کدی + سینک آنلاین `1v1 PvP`

| # | ID | میکروتسک (دقیقاً ۱ خروجی) | Prev | Depends On | Unlocks | تخمین | اولویت | اسکیل |
|---|---|---|---|---|---|---|---|---|
| 5 | `AM-P5-T05` | ساخت `PlayerSwordSkills.cs` (مدیریت حالت فعال، قفل تداخل با `Block/Stagger/UI`، کول‌داون `1/2/3` و رویداد `OnSkillStateChanged`) | `AM-P5-T04` | `AM-P5-T03, T04` | `AM-P5-T06` | 8m | `Must` | `game-architecture-coding` |
| 6 | `AM-P5-T06` | پیاده‌سازی مهارت **`1` — `Dash Thrust`**: دش روبه‌جلو (`4.5m`) + انیمیشن صاف شدن شمشیر دقیقاً روبه‌روی بازیکن + ضربه `26 DMG` (`1.45×`) | `AM-P5-T05` | `AM-P5-T02, T05` | `AM-P5-T07` | 9m | `Must` | `game-feel-juice` |
| 7 | `AM-P5-T07` | پیاده‌سازی مهارت **`2` — `Whirlwind Spin`**: بالا آوردن هر دو دست بالای سر (`windupDuration = 0.55s` قابل تنظیم!) + چرخش کامل `360°` شمشیر/بدن برای `2.6s` + `7` تیک `8 DMG` (`AoE 2.6m`) | `AM-P5-T06` | `AM-P5-T02, T05` | `AM-P5-T08` | 10m | `Must` | `game-feel-juice` |
| 8 | `AM-P5-T08` | پیاده‌سازی مهارت **`3` — `Leap Slam`**: پرش قوسی (`+2.2m` بالا / `4.0m` جلو) + شمشیر بالای سر + فرود کوبنده `AoE 3.2m` با `40 DMG` (`2.22×`) و ناک‌بک `1.8m` | `AM-P5-T07` | `AM-P5-T02, T05` | `AM-P5-T09` | 10m | `Must` | `game-feel-juice` |
| 9 | `AM-P5-T09` | سینک آنلاین سرور-محور مهارت‌های `1/2/3` در شبکه (`NetworkSkillSync.cs`): نمایش انیمیشن دست/چرخش/پرش روی صفحه حریف + اعتبارسنجی دمیج PvP + ریست کامل در `Rematch` | `AM-P5-T08` | `AM-P5-T06..T08, AM-P3-T07, T09` | `AM-P5-T10` | 10m | `Must` | `using-unity` (`build-multiplayer-game`) |

### بلوک A3: صدا، جلوه بصری، `Input Buffer` و QA آنلاین

| # | ID | میکروتسک (دقیقاً ۱ خروجی) | Prev | Depends On | Unlocks | تخمین | اولویت | اسکیل |
|---|---|---|---|---|---|---|---|---|
| 10 | `AM-P5-T10` | ساخت SFX اختصاصی گرم برای ۳ مهارت (`sfx_skill_thrust`, `sfx_skill_whirlwind`, `sfx_skill_leap_slam`) + اتصال `TrailRenderer` و موج `AoE` فرود | `AM-P5-T09` | `AM-P5-T06..T08, AM-P4-T13` | `AM-P5-T11` | 8m | `Should` | `game-feel-juice` |
| 11 | `AM-P5-T11` | افزودن `Input Buffer (120ms)` به `MeleeAttack.cs` برای زنجیره نرم کمبو و خروج تمیز از مهارت‌ها | `AM-P5-T10` | `AM-P3-T11` | `AM-P5-T12` | 6m | `Must` | `game-feel-juice` |
| 12 | `AM-P5-T12` | ساخت `SwordEnchantSystem.cs` (افکت‌های **روی شمشیر** با کول‌داون مستقل: `Fire`, `Slow 1s [Dash مجاز]`, `Lightning 2s delay / 10s CD`, `Lifesteal`, `Bleed`, `Guard Breaker` + ایونت `OnEnchantCooldownChanged` برای HUD!) | `AM-P5-T11` | `AM-P5-T05, AM-P3-T07` | `AM-P5-T13` | 10m | `Must` | `game-architecture-coding` |
| 13 | `AM-P5-T13` | ایمنی دیوار/سقف (`Raycast` برای `Dash Thrust` و `Leap Slam`) + نمایش زنده هاله تیغه بر اساس افکت فعال (`WeaponElementGlow`) | `AM-P5-T12` | `AM-P5-T06..T08, T12` | `AM-P5-T14` | 7m | `Must` | `game-feel-juice` |
| 14 | `AM-P5-T14` | تست کامل آنلاین ۲ نفره (`Editor + Windows Build`): کپسول ۲-دست، مهارت‌های `1/2/3`، افکت‌های `Fire/Slow/Lightning/...` با کول‌داون HUD و `3× Rematch` | `AM-P5-T13` | `AM-P5-T01..T13` | `SYNC-P5` | 12m | `Must` | `game-qa-playtest` |

---

## ۳. بخش دوم (Track B — کامران): کارت‌های `KM-P5-T01` تا `KM-P5-T08`

| # | ID | میکروتسک (دقیقاً ۱ خروجی) | Prev | Depends On | Unlocks | تخمین | اولویت | اسکیل |
|---|---|---|---|---|---|---|---|---|
| 1 | `KM-P5-T01` | ساخت نوار مهارت و کول‌داون **`SkillBarHud.prefab`** (`[1] Thrust`، `[2] Spin`، `[3] Slam` + **اسلات `Sword Enchant` با تایمر عددی `6.4s / READY`!**) روی `WaveHudUI` و `DuelHudUI` | `SYNC-P4` | `AM-P5-T12, KM-P3-T10` | `KM-P5-T02` | 9m | `Must` | `game-level-ui-design` |
| 2 | `KM-P5-T02` | ساخت `ControlsHintOverlay.cs` (`WASD / LMB / RMB / Shift / 1-2-3`) جمع‌وجور و خودمحو پس از استفاده | `KM-P5-T01` | `KM-P3-T14` | `KM-P5-T03` | 7m | `Must` | `game-level-ui-design` |
| 3 | `KM-P5-T03` | بررسی تعامل `Whirlwind` و `Leap Slam` با هر ۳ دشمن (`NPC_Basic`, `Ranged`, `Horseman`/`Rider`) | `KM-P5-T02` | `AM-P5-T07, T08` | `KM-P5-T04` | 7m | `Must` | `game-qa-playtest` |
| 4 | `KM-P5-T04` | باز کردن/قفل کردن مهارت‌ها در کارت/شاپ بنفش *(اختیاری اگر تیم بخواهد قفل باشند؛ پیش‌فرض: همه ۱/۲/۳ برای تست و لذت فوری باز یا از ویو ۱–۳ آزاد شوند)* | `KM-P5-T03` | `AM-P5-T05` | `KM-P5-T05` | 6m | `Should` | `game-stats-balance` |
| 5 | `KM-P5-T05` | انیمیشن سبک UI روی `DraftPanel`, `ShopItemView` و پالس آماده شدن کول‌داون مهارت | `KM-P5-T04` | `KM-P5-T01` | `KM-P5-T06` | 7m | `Could` | `game-feel-juice` |
| 6 | `KM-P5-T06` | میانبر `R`/`Enter` در `WinnerScreen` (Rematch فوری) + Signposting کوتاه `WAVE 1` | `KM-P5-T05` | `KM-P3-T11` | `KM-P5-T07` | 5m | `Should` | `game-level-ui-design` |
| 7 | `KM-P5-T07` | چک `1280×720` و `1920×1080` روی تمام پنل‌ها + `SkillBarHud` و `ControlsHintOverlay` | `KM-P5-T06` | `KM-P5-T01..T06` | `KM-P5-T08` | 6m | `Must` | `game-level-ui-design` |
| 8 | `KM-P5-T08` | تست مستقل Track B فاز ۵ (صفر `NullRef` و تداخل UI) | `KM-P5-T07` | `KM-P5-T01..T07` | `SYNC-P5` | 8m | `Must` | `game-qa-playtest` |

---

## ۴. گیت ادغام فاز ۵ (`SYNC-P5`)

- ادغام `Main_Game.unity` + `Knight_FP` (کپسول ۲-دست + انیمیشن کدی + مهارت‌های `1/2/3`) + `SkillBarHud` + `ControlsHintOverlay` + نقد **`Keep / Fix / Cut`** → باز شدن **فاز ۶ (Feature Freeze، پلی‌تست کور و بیلد نهایی PC)**.
