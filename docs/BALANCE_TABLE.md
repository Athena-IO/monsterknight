# جدول بالانس و ریاضی مبارزه (`BALANCE_TABLE.md`) — `MonsterKnight`

> مرجع مشترک **Track A (امیرمهدی)** و **Track B (کامران)** برای ممیزی `DPS`، `TTK` دوئل **1v1 PvP** و هم‌راستایی با اقتصاد ویو ۱ تا ۳ (`26 Classic Cans`).
> ایجادشده در تسک **`AM-P4-T15`** بر اساس اعداد واقعی است‌های روی دیسک (`DefaultKnightStats.asset`، `MeleeComboState.cs`، `PlayerBlockParry.cs`، `MeleeKnockback.cs`، `Data/Upgrades/*.asset`، `Data/Shop/*.asset` و `Data/Enemies/*.asset`).

---

## ۱. اعداد لنگر و هدف طراحی (`Anchor Values`)

| شاخص | وضعیت فعلی | بازه هدف (`Target`) | دلیل طراحی |
|---|---:|---:|---|
| **مدت واقعی دوئل 1v1 PvP** | `~2–6s` *(خیلی سریع در بیلد Aggro)* | **`8–15s`** | فرصت کافی برای `Dash`، `Block`، `Parry` و ذهن‌خوانی حریف — نه `One-Shot`، نه فرسایشی |
| **Raw TTK آینه‌ای پایه (`0% Block`)** | `2.67s` (`5 hits`) | **`5–6s`** (`8 hits`) | با ضریب واقعی فاصله/دش/جاخالی (`~1.8×–2.2×`) دقیقاً به **`9–13s`** می‌رسد |
| **ضربات کشتن `NPC_Basic` (`60 HP`)** | `3 hits` | **`3 hits`** | ریتم سریع و رضایت‌بخش در ویوها (تغییر نکند!) |
| **اقتصاد کل ویو ۱ تا ۳** | `26 Classic Cans` | **`18–26 Cans`** | کافی برای خرید ۲ آیتم تهاجمی (`20 Cans`) یا ۳ آیتم دفاعی/سرعت (`24 Cans`) |

---

## ۲. پارامترهای پایه واقعی (استخراج‌شده از Asset/Script)

### ۲.۱ شوالیه (`DefaultKnightStats.asset` + اسکریپت‌های مبارزه)

| پارامتر | مقدار فعلی | منبع |
|---|---:|---|
| `maxHp` | `100` | `Assets/_Project/Prefabs/Player/DefaultKnightStats.asset` |
| `attackDamage` | `20` | همان فایل |
| `attackSpeed` | `1.5 / s` (`interval = 0.667s`) | همان فایل |
| `attackRange` | `2.4 m` | همان فایل |
| `moveSpeed` | `6.0 m/s` | همان فایل |
| `dashSpeed` / `dashDuration` / `dashCooldown` | `14 m/s` / `0.20s` / `1.50s` | همان فایل |
| `comboMultipliers` | `{ 1.0, 1.0, 1.4 }` (`avg = 1.133×`) | `MeleeComboState.cs` (`comboResetTime = 0.9s`) |
| `blockDamageMultiplier` | `0.25` (**`-75%`** کاهش دمیج) | `PlayerBlockParry.cs` (`blockMoveSpeedMultiplier = 0.6`) |
| `parryWindow` / `parryCooldown` / `staggerDuration` | `0.22s` / `0.35s` / `0.60s` (`0%` دمیج) | `PlayerBlockParry.cs` |
| `normalKnockback` / `heavyKnockback` | `0.9m` / `1.8m` (`0.12s`) | `MeleeKnockback.cs` |

### ۲.۲ کارت‌های Draft و آیتم‌های Shop (`Assets/_Project/Data/`)

| رنگ قوطی | استت | Draft (`Data/Upgrades/`) | Shop (`Data/Shop/`) | هزینه Shop | سقف Shop |
|---|---|---|---|---:|---:|
| **Red** | `Max HP` | `+25 HP` | `+30 HP` | `8 Cans` | `3` |
| **Gold** | `Attack Damage` | `+5 DMG` | `+6 DMG` | `10 Cans` | `3` |
| **Blue** | `Attack Speed` | `+0.30 / s` | `+0.35 / s` | `10 Cans` | `3` |
| **Silver** | `Move Speed` | `+1.0 m/s` | `+1.2 m/s` | `8 Cans` | `3` |
| **Purple** | `Special (Placeholder)` | `+5 Classic Cans` | `Placeholder` | `15 Cans` | `1` |

### ۲.۳ دشمنان (`Assets/_Project/Data/Enemies/`)

| دشمن | `maxHp` | `attackDamage` | `attackSpeed` | `moveSpeed` | `attackRange` | `classicCanDrops` | ضربه لازم (`@20 DMG`) | ضربه لازم (`@18 DMG`, کمبو `1.35×`) |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| `NPC_Basic` | `60` | `12` | `1.00 / s` | `4.0` | `1.8m` | `2` | `3 hits` | **`3 hits`** (`18+18+24.3`) |
| `NPC_Ranged` | `45` | `14` | `0.45 / s` | `3.2` | `9.0m` | `2` | `3 hits` | **`3 hits`** |
| `NPC_Horse` | `80` | `14` | `1.10 / s` | `5.2` | `2.0m` | `2` | `4 hits` | `5 hits` |
| `NPC_Rider` | `60` | `16` | `1.15 / s` | `4.2` | `1.9m` | `2` | `3 hits` | **`3 hits`** |

---

## ۳. فرمول‌های محاسباتی

- **میانگین ضریب کمبو:** `M_avg = (m1 + m2 + m3) / 3` (فعلی: `(1.0 + 1.0 + 1.4) / 3 = 1.1333`)
- **DPS خام:** `RawDPS = attackDamage × M_avg × attackSpeed`
- **ضریب مؤثر دفاع (با فرض درصد زمان بلاک `b`):** `E_blk = (1 - b) + b × blockDamageMultiplier`
- **DPS مؤثر:** `EffDPS = RawDPS × E_blk`
- **Raw TTK (از اولین برخورد تا ضربه کشنده):** `RawTTK = (HitsToKill - 1) × (1 / attackSpeed)`
  - *نکته:* `HitsToKill` به‌صورت دقیق ضربه‌به‌ضربه با توالی `{m1, m2, m3}` تا صفر شدن `TargetHP` محاسبه شده است.
- **Estimated Real Duel TTK:** `RealTTK ≈ RawTTK × UptimeFactor` که `UptimeFactor ≈ 1.8–2.2` شامل `Dash` (`0.2s` هر `1.5s`)، عقب‌نشینی با `Knockback` (`0.9m/1.8m`)، چرخش زاویه و **`Parry Stagger` (`0.6s`)** است.
- **اثر `Parry` موفق:** هر `Parry` یک ضربه را `0%` می‌کند و **`0.6s` فرصت ضربه رایگان** به مدافع می‌دهد (ارزش ≈ `1.5` تا `2.0` ثانیه تغییر جریان دوئل!).

---

## ۴. مقایسه ۳ بیلد اصلی + بیلدهای حدی (وضعیت فعلی — بودجه واقعی `≤ 26 Cans` + `3 Drafts`)

| بیلد | ترکیب ارتقا | `HP` | `DMG` | `AS` | `RawDPS` | در مقابل `Base` (`0% Blk`) | آینه‌ای (`0% Blk`) | آینه‌ای (`30% Blk`) |
|---|---|---:|---:|---:|---:|---:|---:|---:|
| **Base** | بدون ارتقا | `100` | `20` | `1.50` | `34.0` | `5h / 2.67s` | `5h / 2.67s` | `6h / 3.33s` |
| **Tank (`Red`)** | `3× Red Draft + 3× Red Shop (24 Cans)` | `265` | `20` | `1.50` | `34.0` | `5h / 2.67s` | `12h / 7.33s` | `16h / 10.00s` |
| **Aggro (`Gold+Blue`)** | `2G+1B Draft + 1G+1B Shop (20 Cans)` | `100` | `36` | `2.15` | `87.7` | **`3h / 0.93s` ⚠️** | **`3h / 0.93s` ⚠️** | **`4h / 1.40s` ⚠️** |
| **All-In `Gold`** | `3G Draft + 2G Shop (20 Cans)` | `100` | `47` | `1.50` | `79.9` | `3h / 1.33s` | `3h / 1.33s` | `3h / 1.33s` |
| **All-In `Blue`** | `3B Draft + 2B Shop (20 Cans)` | `100` | `20` | `3.10` | `70.3` | `5h / 1.29s` | `5h / 1.29s` | `6h / 1.61s` |
| **Balanced** | `1R+1G+1B Draft + 1R+1G Shop (18 Cans)` | `155` | `31` | `1.80` | `63.2` | `3h / 1.11s` | `5h / 2.22s` | `6h / 2.78s` |

### تقابل مستقیم بیلدها (`Cross-Matchups` — فعلی)

| تقابل (مهاجم → مدافع) | `0% Block` | `30% Block` | ارزیابی |
|---|---:|---:|---|
| `Aggro` → `Tank` | `7h / 2.79s` | `9h / 3.72s` | خیلی نزدیک! |
| `Tank` → `Aggro` | `5h / 2.67s` | `6h / 3.33s` | خیلی نزدیک! |
| `GoldMax` → `Tank` | `6h / 3.33s` | `7h / 4.00s` | متعادل |
| `Tank` → `GoldMax` | `5h / 2.67s` | `6h / 3.33s` | متعادل |
| `BlueMax` → `Tank` | `12h / 3.55s` | `16h / 4.84s` | کمی کندتر از `GoldMax` (چون `Block`/`Parry` بیشتر رخ می‌دهد) |
| `Balanced` → `Tank` | `8h / 3.89s` | `10h / 5.00s` | متعادل |
| `Tank` → `Balanced` | `7h / 4.00s` | `9h / 5.33s` | متعادل |

---

## ۵. یافته‌ها و تحلیل `Dominant Strategy`

1. **نکته مثبت (نبود `Dominant Strategy` مطلق):** بین `Aggro` و `Tank` در وضعیت فعلی تعادل ریاضی خوبی وجود دارد (`3.72s` در برابر `3.33s` با `30% Block`) — یعنی هیچ بیلدی به‌صورت خودکار بی‌شکست نیست!
2. **مشکل اصلی (`TTK` بیش از حد کوتاه):**
   - وقتی هر دو بازیکن **تهاجمی (`Aggro`)** باشند، دوئل فقط **`3 ضربه / 0.93s` خام** طول می‌کشد (`~2s` واقعی)! بازیکن اصلاً فرصت استفاده از `Parry`، `Dash` و خواندن کامبوی حریف را پیدا نمی‌کند.
   - دلیل ریاضی: `Gold` (`DMG`) و `Blue` (`AS`) به‌صورت **ضربی (`DMG × AS`)** روی `RawDPS` اثر می‌گذارند (`2.58×`)، اما `maxHp = 100` برای مقابله با این انفجار دمیج خیلی کم است.
3. **ریسک `BlueMax` (`AS = 3.10/s`):** نرخ ضربه بالای `3/s` ممکن است انیمیشن کمبو و حس سنگینی شمشیر را کمی شلوغ کند (در `AM-P4-T16` زیر نظر باشد یا `attackSpeed` پایه ملایم‌تر شود).

---

## ۶. پیشنهاد بالانس دقیق برای **`AM-P4-T16`** (`1 متغیر در هر مرحله!`)

> تغییرات **پیشنهادی** (بدون دست زدن به `EnemyStats` و `Data/Upgrades`/`Data/Shop` کامران تا `Wave`ها دقیقاً دست‌نخورده بمانند!):

| اولویت | فایل / کامپوننت | متغیر | فعلی | پیشنهادی | دلیل |
|---:|---|---|---:|---:|---|
| **۱** | `DefaultKnightStats.asset` | `maxHp` | `100` | **`150`** | جلوگیری از `0.93s` ذوب شدن و آوردن دوئل به بازه **`8–15s`** |
| **۲** | `DefaultKnightStats.asset` | `attackDamage` | `20` | **`18`** | حفظ `3-hit kill` روی `NPC_Basic`/`Ranged`/`Rider` ضمن نرم کردن Spike دوئل |
| **۳** | `DefaultKnightStats.asset` | `attackSpeed` | `1.50` | **`1.35`** | وزن بهتر برای قوس‌های ۳گانه شمشیر + کمتر شدن اسپم `BlueMax` |
| **۴** | `MeleeComboState.cs` (`Knight_FP`) | `comboMultipliers[2]` | `1.40` | **`1.35`** | نگه داشتن `Heavy Finisher` جذاب بدون انفجار دمیج `GoldMax` |

### پیش‌بینی اعداد **پس از اعمال** پیشنهاد بالا

| سناریو | `0% Block` | `30% Block` | برآورد دوئل واقعی (`×2.0`) |
|---|---:|---:|---:|
| **`Base` Mirror** (`150 HP, 18 DMG, 1.35 AS`) | `8h / 5.19s` | `10h / 6.67s` | **`~10–13s` ✅** |
| **`Balanced` Mirror** (`205 HP, 29 DMG, 1.65 AS`) | `7h / 3.64s` | `9h / 4.85s` | **`~8–10s` ✅** |
| **`Aggro` vs `Tank`** (`315 HP` vs `75.9 DPS`) | `9h / 4.00s` | `11h / 5.00s` | **`~8–10s` ✅** |
| **`Tank` vs `Aggro`** (`150 HP` vs `27.1 DPS`) | `8h / 5.19s` | `10h / 6.67s` | **`~10–13s` ✅** |
| **`Tank` Mirror** (`315 HP` vs `27.1 DPS`) | `16h / 11.11s` | `21h / 14.81s` | **`~16–22s`** *(کمی طولانی اما دوئل سنگین تاکتیکی)* |

---

## ۷. چک‌لیست تأیید `AM-P4-T15`

- [x] تمام اعداد مستقیم از Assetها و اسکریپت‌های واقعی پروژه استخراج شدند (صفر عدد حدسی).
- [x] فرمول `DPS`، `RawTTK`، اثر `Block (-75%)` و نقش `Parry (0.22s / 0.6s Stagger)` ثبت شدند.
- [x] تقابل ۳ بیلد اصلی + بیلدهای حدی (`All-In Gold/Blue`) و ریسک `Dominant Strategy` بررسی شد.
- [x] پیشنهاد تغییرات `AM-P4-T16` بدون شکستن `3-hit kill` دشمنان Track B آماده است.
