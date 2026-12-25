# راهنمای سبک بصری (Style Bible) — `MonsterKnight`

> **نسخه:** `v1.0` (تأییدشده در `KM-P1-T04`)  
> **وابسته به:** [GDD.md](./GDD.md) (نگاشت رنگ قوطی‌های `KM-P1-T01`)  
> **کاربرد:** منبع مرجع متریال‌های Greybox (`KM-P1-T05`)، مدل‌های سه‌بعدی فاز ۴ و UI کارت‌ها/شاپ.

---

## ۱. جهت‌گیری هنری (Art Direction)

- **سبک کلی:** **3D Stylized Low-Poly / Dark-Earthy Arena** با تمرکز بر **خوانایی سریع در FPS** (جدا شدن فوری قوطی‌ها و دشمن‌ها از کف و دیوار در کمتر از ۰.۵ ثانیه).
- **قانون متریال محیط vs المان‌های گیم‌پلی:**
  - کف و دیوارهای آرنا همیشه **مات (Smoothness پایین ~ `0.15–0.25`)** نگه داشته می‌شوند تا بازتاب نور باعث قاطی شدن رنگ قوطی‌ها نشود.
  - قوطی‌های Monster و دشمن‌ها دارای رنگ‌های اشباع‌تر/روشن‌تر (و در فاز ۴ افکت‌های نئونی/درخشش ملایم) هستند تا روی پس‌زمینه خاکی‌تیره و خاکستری فوراً دیده شوند.

---

## ۲. پالت رسمی رنگ‌ها (Locked Hex Palette — ۱۰ رنگ)

| المان | نام متریال (`KM-P1-T05`) | کد Hex | RGB | نقش و قانون خوانایی |
|---|---|---|---|---|
| **کف آرنا** | `Mat_Arena_Dark` | **`#3F240C`** | `(63, 36, 12)` | قهوه‌ای تیره خاکی و مات؛ کنتراست بالا با سبز نئونی، نقره‌ای و طلایی |
| **دیوار آرنا** | `Mat_Arena_Wall` | **`#5C6A65`** | `(92, 106, 101)` | خاکستری سردِ متمایل به سبز-سربی؛ مرز دیوار از کف قهوه‌ای را فوراً جدا می‌کند |
| **دشمن پایه / خطر** | `Mat_Enemy_Basic` | **`#FF4D2E`** | `(255, 77, 46)` | قرمز-نارنجی پرانرژی برای تفکیک سریع NPCها از کف و قوطی‌ها |
| **قوطی کلاسیک (ارز)** | `Mat_Can_Classic` | **`#44FF1A`** | `(68, 255, 26)` | سبز نئونی امضای Monster Energy — ارز اصلی (`Classic Green`) |
| **قوطی قرمز (HP)** | `Mat_Can_Red` | **`#E62238`** | `(230, 34, 56)` | قرمز زنده برای کارت و پاورآپ `Health / HP` |
| **قوطی آبی (Attack Speed)** | `Mat_Can_Blue` | **`#00B4FF`** | `(0, 180, 255)` | آبی یخی/الکتریک برای `Attack Speed` |
| **قوطی نقره‌ای (Move Speed)** | `Mat_Can_Silver` | **`#DCE3EC`** | `(220, 227, 236)` | نقره‌ای روشن/سرد برای `Movement Speed` |
| **قوطی طلایی (Damage)** | `Mat_Can_Gold` | **`#FFB800`** | `(255, 184, 0)` | طلایی گرم برای `Attack Damage` (متمایز از قرمز HP) |
| **قوطی بنفش (Special)** | `Mat_Can_Purple` | **`#9D4EDD`** | `(157, 78, 221)` | بنفش آرکین برای `Special Ability` |
| **اکسنت شوالیه / شمشیر** | *(فاز ۴ / Viewmodel)* | **`#CBD5E1`** | `(203, 213, 225)` | فلز روشن شمشیر و جزئیات شوالیه در دید اول شخص |

---

## ۳. استاندارد نام‌گذاری و ایمپورت است‌ها (Asset Conventions)

- **الگوی نام‌گذاری:** `<prefix>_<Entity>_<Variant>`
  - **Material:** `Mat_<Target>` (مثلاً `Mat_Arena_Dark`, `Mat_Can_Classic`)
  - **Prefab:** `<Role>_<Name>` (مثلاً `Pickup_MonsterCan_Classic`, `NPC_Basic`)
  - **Sprite / Icon:** `spr_<name>_<variant>`
  - **Audio:** `sfx_<entity>_<action>_01` / `bgm_<name>`
- **Pivot و مقیاس (3D):**
  - واحد پروژه: `1 Unity Unit = 1 Meter` (قد استاندارد کپسول شوالیه و NPC ≈ `1.8m–2.0m`).
  - محور رو به جلوی مدل‌ها: `+Z` (Forward).
  - Pivot دشمن‌ها و کاراکترها: کف پا (`Y = 0`)؛ Pivot قوطی‌های Pickup: مرکز هندسی برای چرخش و شناوری یکنواخت.

---

## ۴. آیکون‌ها و تصاویر آماده کارت‌ها (Card Art Registry)

> **مسیر پایه:** `Assets/_Project/media/pics/cards/`  
> **نکته استفاده در UI:** برای کارت‌های `Draft` (`UpgradeCardData`) و آیتم‌های `Shop` (`ShopItemData`) ترجیحاً نسخه **`.png`** (پس‌زمینه شفاف/باکیفیت) به عنوان **`Sprite (2D and UI)`** استفاده شود. نسخه `.jpeg` به‌عنوان بکاپ/منبع اولیه در همان پوشه نگهداری شده است.

| کارت / استت | رنگ قوطی متناظر | پوشه | فایل `.png` (اولویت اول برای UI) | فایل `.jpeg` (بکاپ / نسخه اصلی) | وضعیت |
|---|---|---|---|---|---|
| **Attack Power / Damage** (`Card_AttackDamage`) | `Gold` (`#FFB800`) | `cards/attack power/` | `Gemini_Generated_Image_76e93aa45effe065.png` | `Gemini_Generated_Image_7fb420334928bbf5.jpeg` | `✅ Ready` |
| **Attack Speed** (`Card_AttackSpeed`) | `Blue` (`#00B4FF`) | `cards/attack speed/` | `attack speed transparent.png` | `Gemini_Generated_Image_44581a4e65340f36.jpeg` | `✅ Ready` |
| **Max Health / HP** (`Card_MaxHealth`) | `Red` (`#E62238`) | `cards/max health/` | `Gemini_Generated_Image_52d5cdc9ca9916cd.png` | `Gemini_Generated_Image_9d26a371548b4c4c.jpeg` | `✅ Ready` |
| **Movement Speed** (`Card_MoveSpeed`) | `Silver` (`#DCE3EC`) | `cards/movement speed/` | `Gemini_Generated_Image_c85f22a95232daf5.png` | `Gemini_Generated_Image_60edcfd027c8a6b5.jpeg` | `✅ Ready` |
| **Special Ability** (`Card_SpecialAbility`) | `Purple` (`#9D4EDD`) | *(هنوز اضافه نشده)* | — | — | `⬜ Pending (Phase 5)` |

> **پیشنهاد مرتب‌سازی (اختیاری):** در زمان پولیش (`Phase 4`) می‌توان نام فایل‌های `Gemini_Generated_Image_*.png` را طبق الگوی بخش ۳ به `spr_card_attack_power.png`، `spr_card_attack_speed.png`، `spr_card_max_health.png` و `spr_card_move_speed.png` داخل Unity تغییر نام داد تا GUIDها حفظ شوند (هرگز بیرون Unity rename نشوند).
