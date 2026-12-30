# Credits & Third-Party Asset Licenses — `MonsterKnight`

> تمام منابع شخص ثالث (مدل سه‌بعدی، فونت، تکسچر، افکت صوتی، موسیقی و پکیج‌های کمکی) و وضعیت لایسنس آن‌ها برای رعایت قوانین گیم جم در این فایل ثبت می‌شوند.
> آخرین ممیزی کامل Track B: **`KM-P4-T17`** (`2026-12-28`).

---

## ۱. جدول منابع و دارایی‌ها (Third-Party Assets)

| نام دارایی (Asset) | دسته (Category) | سازنده / منبع (Author & URL) | لایسنس (License) | محل استفاده در پروژه (تعداد فایل) | یادداشت |
|---|---|---|---|---|---|
| *Unity Official Packages (`Input System`, `NGO`, `Multiplayer Services`, `URP`)* | Engine / SDK | Unity Technologies | Unity Companion License | Core Systems | نصب‌شده از Unity Registry |
| *Card Upgrade Icons (Attack Power, Attack Speed, Max Health, Movement Speed)* | 2D UI Art | AI-Generated (Google Gemini) توسط تیم | Internal Jam Asset (check jam AI policy if required) | `Assets/_Project/media/pics/cards/` | ثبت‌شده در `docs/STYLE_BIBLE.md` بخش ۴ |
| *KayKit — Character Pack: Adventurers* | 3D Characters & Weapons | Kay Lousberg — https://kaylousberg.itch.io/kaykit-adventurers | **CC0 1.0** (Public Domain) | `Assets/_Project/ThirdParty/KayKit_Adventurers/` | مدل شوالیه، شمشیر و سپر (`AM-P4-T01`) |
| *Modular Arenas* | 3D Environment (Arenas) | Loafbrr — https://assetstore.unity.com/packages/3d/environments/modular-arenas-376424 | **Unity Asset Store Standard EULA** (Free) | `Assets/LoafbrrAssets/ModularArena/` | قطعات ماژولار آرناهای `Center_PvP_Arena`, `Arena_A`, `Arena_B` (`AM-P4-T05`/`T06`) |
| *Impact Sounds* | Combat SFX | Kenney — https://kenney.nl/assets/impact-sounds | **CC0 1.0** (Public Domain) | `Assets/_Project/ThirdParty/Audio/Combat_SFX/` | برخورد، فلز، بلاک/پری و ضربات (`AM-P4-T08`) |
| *RPG Audio* | Combat & Footstep SFX | Kenney — https://kenney.nl/assets/rpg-audio | **CC0 1.0** (Public Domain) | `Assets/_Project/ThirdParty/Audio/Combat_SFX/` | صدای شمشیر، قدم، تجهیزات و فانتزی (`182` فایل کل در پوشه — `AM-P4-T08`) |
| *Hit Impact Effects FREE* | Combat VFX | Travis Game Assets — Unity Asset Store | **Unity Asset Store Standard EULA** (Free) | `Assets/Travis Game Assets/` | افکت‌های جرقه/برخورد، Heavy، Block و Parry (`AM-P4-T08`/`T10`) |
| *MonsterKnight Custom Combat, Footstep & Ambient SFX* | Combat, Footstep & Weather SFX | Internal (تولید صوتی اختصاصی تیم با Python/NumPy) | Internal Jam Asset | `Assets/_Project/Audio/Generated_SFX/` (`25` فایل شناخته‌شده `.wav`)* | شمشیر (بریدن هوا)، سپر (بالا آوردن نرم / کلنگ برخورد)، Parry، Dash، آسیب، قدم، Second Wind (`sfx_second_wind_revive.wav` — `AM-P4-T14`) و حلقه باران (`sfx_rain_ambience_loop.wav` — تأییدشده با `.meta` روی دیسک) |
| *(مدل‌ها، فونت‌ها و صداهای فاز ۴ اینجا اضافه می‌شوند)* | — | — | — | — | *یادداشت ممیزی: ردیف‌های `Soda Can`، `KayKit Skeletons`، `UI_SFX`، `Music` و `ithappy Animals FREE` در چک‌لیست بخش ۳ تأیید شده‌اند ولی از جدول بخش ۱ حذف/گم شده‌اند — پیش از انتشار نهایی با URL و نام سازنده کامل شوند.* |

> *\*یادداشت شمارش دقیق `Generated_SFX`:* تا پیش از اضافه شدن صدای باران، `23` فایل در `AM-P4-T12` + `sfx_second_wind_revive.wav` در `AM-P4-T14` (`24` فایل) ثبت شده بود و وجود `sfx_rain_ambience_loop.wav` نیز مستقیم از روی فایل `.meta` در این بازبینی تأیید شد (`= 25`). چون فهرست‌گیری دایرکتوری شل در این نشست به‌دلیل تایم‌اوت اجازه کاربر انجام نشد، هنگام Feature Freeze یک بار تعداد کل `.wav`ها در پوشه کنترل شود.

---

## ۳. چک‌لیست ممیزی ۱۰۰٪ پوشه‌ها (`KM-P4-T17 Audit`)

- [x] `Assets/_Project/ThirdParty/MonsterCan/` → تطبیق کامل با ردیف `Soda Can` (`CC-BY`)
- [x] `Assets/_Project/ThirdParty/KayKit_Skeletons/` → تطبیق کامل با ردیف `KayKit Skeletons` + `LICENSE.txt` (`CC0 1.0`)
- [x] `Assets/_Project/ThirdParty/Audio/UI_SFX/` → `100` فایل `.wav` + `LICENSE.txt` (`CC0 1.0`)
- [x] `Assets/_Project/ThirdParty/Audio/Music/` → `3` فایل `.wav` + `LICENSE.txt` (`CC0 1.0`)
- [x] `Assets/ithappy/Animals_FREE/` → تطبیق کامل با ردیف `ithappy Animals FREE` (`Unity Asset Store Standard EULA`)
- [x] `Assets/_Project/media/pics/cards/` → `6` فایل `.png` کارت/قوطی (`AI-Generated Internal Jam Asset`)
- [x] `Assets/_Project/` بدون `ThirdParty/`: صفر فایل `.ttf` / `.otf` / `.fbx` / `.obj` / `.wav` / `.mp3` / `.ogg` بی‌منبع؛ تکسچرهای `Assets/_Project/Textures/` (`Tex_CanHalo_*`) تولید داخل کد (`PickupClassicVisualUpgrader.cs`) هستند.

---

## ۴. یادداشت حقوق برند (Brand & IP Notice)

- این پروژه یک **نمونه آزمایشی گیم جم (Game Jam Prototype)** است که از پالت رنگی و ایده قوطی‌های انرژی الهام گرفته است.
- **پیش از هرگونه انتشار عمومی گسترده یا تجاری (Commercial Release):** استفاده از نام رسمی، لوگو یا طراحی بسته‌بندی ثبت‌شده **Monster Energy** باید بررسی قانونی شود یا با دارایی‌ها و برند تخیلی اختصاصی جایگزین گردد.
