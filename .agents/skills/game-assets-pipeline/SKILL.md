---
name: game-assets-pipeline
description: >-
  Plans and produces cohesive game assets including art direction, color palettes, sprites, 3D models,
  UI icons, animations, SFX, music, naming conventions, and licensing checks.
  Use when designing, sourcing, generating, or integrating visual and audio assets for a game
  (ساخت است‌های بازی، گرافیک، اسپرایت، مدل سه‌بعدی، صدا، موسیقی، پالت رنگ، آرت).
---

# پایپلاین تولید است‌های بازی (Game Assets Pipeline)

این اسکیل کمک می‌کند است‌های بصری و صوتی بازی یکدست، خوانا، بهینه و با سبک هنری مشخص تولید یا آماده شوند (چه دستی، چه پیکسلی، چه وکتور، چه سه‌بعدی).

## ۱. قفل کردن Style Bible (قبل از ساخت انبوه)

- **سبک هنری:** (مثلاً: Pixel Art 32x32 / Hand-drawn 2D / Low-Poly 3D Stylized)
- **پالت رنگ محدود (۶ تا ۱۲ رنگ):**
  - پس‌زمینه (کم‌کنتراست و آرام‌تر)
  - زمین و موانع (کنتراست متوسط)
  - بازیکن (سیلوئت متمایز و کنتراست بالا)
  - دشمن / خطر / پرتابه (رنگ هشدار واضح و جدا از بازیکن)
  - آیتم جمع‌کردنی / پاداش / تعامل‌پذیر
- **قانون خوانایی (Readability):** در مقیاس واقعی صفحه بازی، بازیکن و خطر باید در کمتر از نیم ثانیه از پس‌زمینه جدا شوند.

## ۲. لیست است‌های MVP (Asset Manifest)

برای جلوگیری از اتلاف وقت، است‌ها را با جدول زیر اولویت‌بندی کنید:

| دسته | نام است | ابعاد / فرمت | وضعیت | اولویت | جایگزین ساده (Placeholder) |
|---|---|---|---|---|---|
| Player | Idle / Move / Attack / Hurt / Death | مثلاً 32x32 PNG / GLB | Todo | Must | شکل رنگی با فلش جهت |
| Enemy | Basic + Variant / Telegraph / Death | ... | Todo | Must | کپسول/مربع با رنگ متمایز |
| Environment | Ground / Wall / Hazard / BG | ... | Todo | Must | تایل ساده دو رنگ |
| VFX | Hit spark / Dust / Explosion | ... | Todo | Should | ذره ساده مقیاس‌شونده |
| UI | HP bar / Score / Icons / Buttons | ... | Todo | Must | فونت و قاب ساده |
| Audio | Hit / Jump / Dash / Coin / Hurt / Lose / BGM | WAV (SFX) / OGG (Music) | Todo | Must | سینت‌سایز ساده (bfxr/jsfxr) |

## ۳. استانداردهای فنی تولید و ایمپورت

- **نام‌گذاری یکدست:** `<type>_<entity>_<action>_<variant>.<ext>` (مثلاً `spr_knight_attack_01.png`, `sfx_sword_hit_02.wav`).
- **Pivot و Scale ثابت:** نقطه محور (pivot) کاراکترها پایین-وسط (feet) یا مرکز منطقی، و مقیاس/تراکم پیکسل (PPU) بین تمام است‌ها یکسان باشد.
- **2D / Sprite:** پس‌زمینه شفاف، حاشیه یکسان، عدم ترکیب بی‌رویه پیکسل‌آرت با فیلتر Blur (Nearest/Point filter برای پیکسلی).
- **3D (مثلاً مدل‌های تولیدی با ابزارهای سه‌بعدی مثل Tripo):** تعداد مثلث (poly budget) کنترل‌شده، محور رو به جلو استاندارد (`+Z` یا توافق موتور)، تکسچر فشرده و نورپردازی همخوان با صحنه.
- **صدا:**
  - SFX کوتاه، بدون سکوت اضافی در ابتدا (trim silence)، نرمال‌سازی‌شده تا گوش را اذیت نکند.
  - برای صداهای پرتکرار (ضربه، قدم، سکه) ۲ تا ۳ واریانت یا تغییر pitch جزئی بگذارید.
  - موسیقی Loop بدون کلیک/پرش در نقطه شروع و پایان.

## ۴. مجوز و اعتبارسنجی (License & Credits)

- برای هر است خارجی (فونت، صدا، موسیقی، تکسچر، مدل)، نام سازنده و لایسنس (CC0 / CC-BY / Commercial OK) را همان لحظه در `CREDITS.md` ثبت کنید.

## چک‌لیست تأیید

- [ ] پالت رنگ و نسبت کنتراست پس‌زمینه/بازیکن/خطر چک شده است.
- [ ] تمام است‌های Must ساخته یا جایگزین شده‌اند و هیچ Placeholder ناخواسته‌ای جا نمانده.
- [ ] اندازه، Pivot، فیلتر تکسچر و ولوم صدا بین تمام است‌ها یکدست است.
- [ ] همه فایل‌های خارجی دارای منبع و لایسنس ثبت‌شده در `CREDITS.md` هستند.
