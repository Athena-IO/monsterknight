# جزئیات میکروتسک‌های فاز ۴ (Beta) — `MonsterKnight` (`Verified Assets + Guide + SoD + DoD + AC`)

این فایل مرجع کامل کارت‌های **فاز ۴ (Beta — Ready-Made 3D Assets, Viewmodel, VFX, Audio/Music, Environment Polish, Card Art & Balance)** است.
هم‌راستا با [GDD.md](./GDD.md)، [STYLE_BIBLE.md](./STYLE_BIBLE.md)، [CREDITS.md](../CREDITS.md)، [TASK_TEMPLATE.md](./TASK_TEMPLATE.md) و [PLAN_GANTT.md](./PLAN_GANTT.md).

- **امیرمهدی (`Track A`):** **`AM-P4-T01` تا `AM-P4-T18`** *(۱۸ میکروتسک)*
  - بلوک A1 (`T01–T07`): مدل‌های سه‌بعدی شوالیه و شمشیر، سپر/گارد اول شخص، لباس آرناها (`KayKit Dungeon`) و نورپردازی URP Post-Processing
  - بلوک A2 (`T08–T14`): جلوه‌های ضربه و رد شمشیر (`Trail` + فلش طلایی روی `SwordVisual`)، ذرات برخورد، SFX مبارزه/پا، `AudioMixer` و افکت `Second Wind`
  - بلوک A3 (`T15–T18`): جدول بالانس و ریاضی `TTK` (`docs/BALANCE_TABLE.md`)، بهینه‌سازی عملکرد و تست آنلاین Beta
- **کامران (`Track B`):** **`KM-P4-T01` تا `KM-P4-T18`** *(۱۸ میکروتسک — آماده شروع فوری چون `KM-P3` تمام است ✅!)*
  - بلوک B1 (`T01–T08`): مدل سه‌بعدی قوطی‌های مانستر (۶ رنگ)، اتصال ۴ آیکون کارت آماده از `media/pics/cards/`، و مدل سه‌بعدی ۳ تایپ دشمن (`Skeletons` + `Horse`)
  - بلوک B2 (`T09–T15`): موسیقی لوپ (`Menu/Waves/PvP`)، SFX منو/شاپ/ویو، ذرات پیکاپ و مرگ دشمن، پولیش ظاهری ۷ پنل UI و اتصال `AudioVolumeController` به `AudioMixer`
  - بلوک B3 (`T16–T18`): بالانس نهایی اقتصاد ویو ۱–۳، ممیزی کامل لایسنس‌ها در `CREDITS.md` و تست کامل Track B
- **گیت ادغام فاز ۴:** **`SYNC-P4`** *(Beta Complete در `Main_Game.unity` + نقد `Keep / Fix / Cut` → بازشدن فاز ۵: ابیلیتی‌های خاص `GDD 3.F` مثل `Burn`!)*

> **قانون اجرا (`AGENTS.md`):** هر بار فقط **یک میکروتسک** باز می‌شود (`Pre-Gate` → پیاده‌سازی و توضیح → `Post-Gate / DoD`). تا وقتی `AM-P3-T20` و `SYNC-P3` بسته نشده‌اند، این نقشه آماده اجراست و جایگزین گیت‌های فاز ۳ نمی‌شود.

---

## کاتالوگ است‌های آماده رایگان و تأییدشده (Verified Free Asset Manifest)

> **اصل کلیدی (`AGENTS.md`):** به‌جای ساخت دستی از صفر، از است‌های رایگان و باکیفیت زیر استفاده می‌کنیم. **تمام دانلودها باید بلافاصله در [CREDITS.md](../CREDITS.md) ثبت شوند.**

| دسته | نام بسته و سازنده | لینک مستقیم / منبع تأییدشده | لایسنس (`CREDITS.md`) | چرا برای `MonsterKnight` عالی است؟ |
|---|---|---|---|---|
| **شوالیه / قهرمان 3D + سلاح‌ها** | **KayKit — Character Pack: Adventurers** *(Kay Lousberg)* | https://kaylousberg.itch.io/kaykit-adventurers | **CC0** *(رایگان، بدون نیاز به ذکر نام، استفاده تجاری مجاز)* | سبک Low-Poly یکدست با انیمیشن و ۲۵+ شمشیر/سپر، دقیقاً هم‌سبک `STYLE_BIBLE.md` |
| **دشمنان اسکلت 3D (`Basic` / `Ranged` / `Rider`)** | **KayKit — Character Pack: Skeletons** *(Kay Lousberg)* | https://kaylousberg.itch.io/kaykit-character-pack-skeletons | **CC0** | واریانت‌های Warrior، Mage و Archer آماده — تفکیک فوری دشمن از شوالیه‌ها |
| **دکور آرناها (`Arena_A/B`, `Center_PvP`)** | **Modular Arenas** *(Loafbrr)* | https://assetstore.unity.com/packages/3d/environments/modular-arenas-376424 | **Unity Asset Store Standard EULA** *(رایگان)* | قطعات ماژولار ساخته‌شده دقیقاً برای آرناهای مبارزه با پشتیبانی **URP** (جدی‌تر از `KayKit Dungeon`!) |
| **اسب 3D (`NPC_Horseman` Mount)** | **Animals FREE — Low Poly Asset Pack** *(ithappy)* | https://assetstore.unity.com/packages/3d/characters/animals/animals-free-low-poly-asset-pack-by-ithappy-260727 | **Unity Asset Store Standard EULA** *(رایگان)* | شامل **اسب Rigged با انیمیشن Idle/Walk/Run** و سازگار با **URP** |
| **قوطی نوشیدنی / انرژی‌زا 3D** | **Soda Can** *(jeremy — Poly Pizza)* | https://poly.pizza/m/1be087d0-ab82-47b6-84c8-9f9ea9060fd9 | **CC0 / Public Domain** *(چک تگ صفحه هنگام دانلود)* | سبک Low-Poly بسیار سبک و بهینه، مناسب رنگ‌آمیزی به ۶ طعم مانستر |
| **جایگزین قوطی انرژی‌زا 3D** | **Low Poly Soda Can** *(RandomOwl — Sketchfab)* | https://sketchfab.com/3d-models/low-poly-soda-can-112-verts-84-faces-ee6b91ea9b6145df9e19c0bc9f8cb6e2 | **CC-BY** *(ثبت نام سازنده در `CREDITS.md` الزامی)* | فقط `112` ورتکس — عالی برای دراپ زیاد |
| **جایگزین قوطی برند انرژی** | **Energy Drink Can Free Model** *(Rhuan Pagano)* / **Soda & Energy Drink Pack** *(Vlaxled)* | https://sketchfab.com/3d-models/energy-drink-can-free-model-166c96ab5ff9457fb1f81d113c2f1f41 • https://sketchfab.com/3d-models/soda-energy-drink-pack-low-poly-meme-props-8e43818cf22e4eb99fbc7ac2047cbcf2 | **CC-BY / Sketchfab Free** *(بررسی تگ لایسنس قبل از ایمپورت)* | طراحی قوطی بلند انرژی‌زا — فقط برای پروتوتایپ جم (یادداشت حقوق برند در `CREDITS.md`!) |
| **انیمیشن شمشیر (اختیاری فاز ۴/۵)** | **Human Melee Animations FREE** *(Kevin Iglesias)* | Unity Asset Store — جستجوی `"Human Melee Animations FREE"` | **Unity Asset Store Standard EULA** *(رایگان)* | انیمیشن‌های Humanoid باکیفیت شمشیر/سپر آماده Retarget روی مدل‌های Rigged |
| **VFX ضربه و جرقه** | **Hit Impact Effects FREE** *(Travis Game Assets)* / **Free Quick Effects Vol. 1** *(Gabriel Aguiar Prod)* | Unity Asset Store — جستجوی نام بسته | **Unity Asset Store Standard EULA** *(رایگان)* | افکت‌های ذرات ضربه، جرقه Parry، دود و برخورد فایربال |
| **SFX مبارزه و برخورد** | **Impact Sounds** و **RPG Audio** *(Kenney)* | https://kenney.nl/assets/impact-sounds • https://kenney.nl/assets/rpg-audio | **CC0 1.0** | ~۱۸۰ افکت تمیز برخورد فلز/ضربه/شمشیر/قدم/پیشنهاد آیتم |
| **SFX رابط کاربری (UI)** | **UI Audio** و **Interface Sounds** *(Kenney)* | https://kenney.nl/assets/ui-audio • https://kenney.nl/assets/interface-sounds | **CC0 1.0** | ~۱۵۰ صدای کلیک، هاور، خرید، تأیید و خطا |
| **SFX فانتزی تکمیلی** | **RPG Essentials Sound Effects - FREE!** *(leohpaz)* | Unity Asset Store — جستجوی `"RPG Essentials Sound Effects FREE"` | **Unity Asset Store Standard EULA** *(رایگان)* | صداهای فانتزی/شمشیر/اسپل فایربال تکمیلی |
| **موسیقی Loop (Arena / Boss PvP)** | **Boss Battle Music** *(Juhani Junkala)* / **Epic battle theme for RPG** *(cynicmusic)* / **80 CC0 RPG SFX** *(rubberduck)* | https://opengameart.org/ *(جستجوی دقیق نام + فیلتر `CC0`)* | **CC0** *(ثبت لینک دقیق صفحه ترک در `CREDITS.md`)* | ترک‌های Loopable برای فضای حماسی ویوها و اوج دوئل PvP |

### راهنمای استاندارد ایمپورت Unity 6 (`URP 17.5.0`)
1. **مدل‌های `.FBX` / `.GLTF` (مثل KayKit / Poly Pizza):** فایل‌ها را داخل `Assets/_Project/ThirdParty/<PackName>/` بریزید؛ در Inspector تب `Model` → `Scale Factor` را طوری تنظیم کنید که قد کاراکتر ≈ **`1.8–2.0m`** باشد و جهت `+Z` رو به جلو بماند.
2. **تبدیل متریال به URP:** اگر متریال‌ها صورتی شدند: `Window → Rendering → Render Pipeline Converter → Built-in to URP → Convert Assets`.
3. **لایه و Collider:** روی مش‌های بصری (`BodyVisual`, `SwordVisual`, پراپ‌های دکوری آرنا) Collider اضافه **نکنید** تا هیت‌باکس‌ها و `CharacterController` دقیق بمانند.
4. **صدا (`WAV`/`OGG`):** برای **SFX کوتاه** → `Load Type: Decompress On Load`, `Force To Mono: On` (برای صدای سه‌بعدی)؛ برای **موسیقی Loop** → `Load Type: Streaming`, `Quality: ~70%` (برای کاهش مصرف رم).
5. **ثبت آنی:** هر بسته بلافاصله بعد از ایمپورت با نام سازنده، لینک واقعی و لایسنس در [CREDITS.md](../CREDITS.md) ثبت شود.

---

## بخش اول (Track A — امیرمهدی): کارت‌های `AM-P4-T01` تا `AM-P4-T18`

### بلوک A1: مدل‌های سه‌بعدی شوالیه/شمشیر، سپر اول شخص، لباس آرنا و نورپردازی URP

### [AM-P4-T01] ایمپورت `KayKit Adventurers` و `Human Melee Animations FREE` + ثبت در `CREDITS.md`
- **فایل:** `Assets/_Project/ThirdParty/KayKit_Adventurers/` • [CREDITS.md](../CREDITS.md)
- **Prev:** `SYNC-P3` *(یا `AM-P3-T20` پس از تأیید)* | **Depends On:** `SYNC-P3` | **Unlocks:** `AM-P4-T02`
- **تخمین:** `8 min` | **اولویت:** `Must` | **اسکیل:** `game-assets-pipeline`
- **SoD:** دانلود بسته رایگان `KayKit Adventurers` (`CC0`) و (اختیاری) `Human Melee Animations FREE`، ایمپورت در `ThirdParty/`، تبدیل متریال‌ها به URP در صورت نیاز، و ثبت کامل در `CREDITS.md`.
- **DoD:** صفر ارور کنسول و صفر متریال صورتی در Unity 6 URP؛ ردیف‌ها در `CREDITS.md` ثبت شده‌اند.
- **AC:** **Given** مدل شوالیه و شمشیر داخل `Arena_Combat` کشیده می‌شوند → **Then** مقیاس کاراکتر `~1.8–2.0m` و نورپردازی URP سالم است.
- **Fallback:** در صورت تأخیر دانلود Asset Store، فقط `KayKit Adventurers` (`CC0` از itch.io بدون نیاز به لاگین!) ایمپورت شود.

---

### [AM-P4-T02] جایگزینی `BodyVisual` کپسولی در `Knight_FP.prefab` با مدل سه‌بعدی شوالیه
- **فایل:** `Assets/_Project/Prefabs/Player/Knight_FP.prefab`
- **Prev:** `AM-P4-T01` | **Depends On:** `AM-P4-T01`, `AM-P3-T17`, `AM-P3-T18` | **Unlocks:** `AM-P4-T03`
- **تخمین:** `8 min` | **اولویت:** `Must` | **اسکیل:** `game-assets-pipeline`
- **SoD:** جایگزینی فقط مش نمایشی `BodyVisual` (بدون دستکاری `CharacterController` یا `NetworkObject`!) با مدل شوالیه (Pivot کف پا `Y = 0`، رو به `+Z`، بدون Collider)، و به‌روزرسانی رفرنس‌های `targetRenderers` در `PlayerColorIdentity` و `NetworkRemoteVisualSync`.
- **DoD:** دوربین اول شخص همچنان `BodyVisual` مالک را مخفی می‌کند و حریف مدل شوالیه با رنگ تیم (`P1 #44FF1A` / `P2 #00B4FF`) را می‌بیند.
- **AC:** **Given** دو بازیکن متصل می‌شوند → **Then** در `Center_PvP_Arena` هر دو شوالیه واقعی را با رنگ تیم متمایز و فلش قرمز/طلایی `Parry` می‌بینند.

---

### [AM-P4-T03] جایگزینی `SwordVisual` مکعبی با مدل سه‌بعدی شمشیر در `SwordPivot`
- **فایل:** `Assets/_Project/Prefabs/Player/Knight_FP.prefab`
- **Prev:** `AM-P4-T02` | **Depends On:** `AM-P4-T01`, `AM-P3-T12`, `AM-P3-T14` | **Unlocks:** `AM-P4-T04`
- **تخمین:** `7 min` | **اولویت:** `Must` | **اسکیل:** `game-assets-pipeline`, `game-feel-juice`
- **SoD:** قرار دادن مدل شمشیر داخل `SwordPivot` (بدون Collider)، تنظیم دقیق موقعیت/زاویه استراحت (`bottom-right` جلوی دوربین با `Near Clip = 0.05`) و تنظیم دوباره `Guard Pose` در `SwordSwingFeedback` تا شمشیر واقعی هر ۳ قوس کامبو را تمیز بزند.
- **DoD:** شمشیر هیچ‌وقت وارد دوربین نمی‌شود (`No Clipping`) و در پایان ضربه/گارد دقیقاً سر جایش برمی‌گردد.
- **AC:** **Given** بازیکن ۳ بار پشت‌سرهم کلیک چپ و سپس کلیک راست می‌زند → **Then** ۳ قوس کامبو و ژست گارد افقی با مدل واقعی شمشیر واضح و تمیز دیده می‌شوند.

---

### [AM-P4-T04] افزودن سپر اول شخص (`ShieldPivot`) هماهنگ با `PlayerBlockParry`
- **فایل:** `Assets/_Project/Scripts/Combat/ShieldGuardVisual.cs` • `Assets/_Project/Prefabs/Player/Knight_FP.prefab`
- **Prev:** `AM-P4-T03` | **Depends On:** `AM-P4-T01`, `AM-P3-T13` | **Unlocks:** `AM-P4-T05`
- **تخمین:** `8 min` | **اولویت:** `Should` | **اسکیل:** `game-feel-juice`
- **SoD:** قرار دادن یک سپر کوچک KayKit پایین-چپ دوربین (`ShieldPivot` بدون Collider) که با `PlayerBlockParry.OnBlockStateChanged` نرم بالا و وسط تصویر می‌آید، و هنگام `OnParrySucceeded` یک ضربه عقب/فلش طلایی کوتاه می‌زند! (فقط محلی برای `IsOwner`!)
- **DoD:** دید هدف (`Crosshair`) در حالت گارد مسدود نمی‌شود و اعداد موقعیت/زمان در Inspector قابل تنظیم‌اند.
- **AC:** **Given** بازیکن کلیک راست می‌زند → **Then** سپر به سرعت بالا می‌آید و هنگام رها کردن نرم پایین می‌رود.
- **Fallback:** اگر فضا شلوغ بود، می‌توان به ژست گارد فقط با شمشیر اکتفا کرد.

---

### [AM-P4-T05] دکور و لباس آرنای مرکزی (`Center_PvP_Arena`) با `Modular Arenas` (Loafbrr)
- **فایل:** `Assets/_Project/Scenes/Arena_Combat.unity` *(فقط زیرشاخه `Center_PvP_Arena/Visuals`)*
- **Prev:** `AM-P4-T04` | **Depends On:** `AM-P4-T01`, `AM-P2-T11` | **Unlocks:** `AM-P4-T06`
- **تخمین:** `10 min` | **اولویت:** `Must` | **اسکیل:** `game-level-ui-design`, `game-assets-pipeline`
- **SoD:** دانلود و ایمپورت `Modular Arenas` (سازنده: Loafbrr — https://assetstore.unity.com/packages/3d/environments/modular-arenas-376424 — **رایگان / URP**) + ثبت در `CREDITS.md` و چیدن قطعات ماژولار آرنا **روی لبه یا بیرون از دیوارهای موجود** (بدون تغییر اندازه کف `24m × 24m` یا `PvP_Spawn_P1/P2`!).
- **DoD:** صفر مانع مزاحم در خط دید مرکزی `16m` بین `P1` و `P2` و صفر باگ گیر کردن با `CharacterController`.
- **AC:** **Given** دو بازیکن در `PvP_Spawn_P1` و `PvP_Spawn_P2` اسپاون می‌شوند → **Then** بدون مانع مستقیم همدیگر را می‌بینند و آرنا حس یک میدان دوئل حرفه‌ای دارد.

---

### [AM-P4-T06] دکور `Arena_A` و `Arena_B` + نشانه بصری نقاط اسپاون دشمن (`Signposting`)
- **فایل:** `Assets/_Project/Scenes/Arena_Combat.unity` *(فقط زیرشاخه `Visuals`)*
- **Prev:** `AM-P4-T05` | **Depends On:** `AM-P4-T05`, `AM-P2-T13` | **Unlocks:** `AM-P4-T07`
- **تخمین:** `8 min` | **اولویت:** `Should` | **اسکیل:** `game-level-ui-design`
- **SoD:** افزودن قطعات `Modular Arenas` به `Arena_A` و `Arena_B` به‌همراه نشانه/دروازه روی هر ۴ نقطه `EnemySpawn_01..04` تا بازیکن قبل از ورود دشمن بداند از کجا اسپاون می‌شوند! (بدون تغییر کف `20m × 20m` یا رنگ‌آمیزی شلوغ.)
- **DoD:** خوانایی رنگ‌های نئونی قوطی‌ها (`#44FF1A` و غیره) روی کف تیره حفظ می‌شود.
- **AC:** **Given** بازیکن در `Arena_A` می‌چرخد → **Then** در کمتر از `0.5s` مرز دیوارها و هر ۴ دروازه اسپاون را تشخیص می‌دهد.

---

### [AM-P4-T07] نورپردازی و **URP Global Post-Processing Volume** هماهنگ با `STYLE_BIBLE.md`
- **فایل:** `Assets/_Project/Scenes/Arena_Combat.unity` • `Assets/_Project/Data/Volume_Arena.asset`
- **Prev:** `AM-P4-T06` | **Depends On:** `AM-P4-T06`, `docs/STYLE_BIBLE.md` | **Unlocks:** `AM-P4-T08`
- **تخمین:** `7 min` | **اولویت:** `Must` | **اسکیل:** `using-unity` (`urp-postprocessing`), `game-assets-pipeline`
- **SoD:** افزودن `Global Volume` در `Arena_Combat` با مقادیر ملایم و تمیز: `Tonemapping: ACES`، `Bloom` کنترل‌شده (`Threshold ~1.0`, `Intensity ~0.35` برای درخشش قوطی‌ها و Parry!)، `Vignette` خیلی ملایم (`~0.18`)، و `Color Adjustments` گرم-تیره متناسب با پالت `#3F240C` / `#44FF1A`.
- **DoD:** تیک `Post Processing` روی `PlayerCamera` روشن است و FPS ثابت می‌ماند.
- **AC:** **Given** صحنه Play می‌شود → **Then** قوطی سبز نئون و فلش طلایی Parry درخشش جذاب و خوانا دارند بدون کور کردن چشم یا سفید شدن صفحه.

---

### بلوک A2: جلوه‌های ضربه (VFX)، صدای مبارزه/پا (SFX)، `AudioMixer` و `Second Wind`

### [AM-P4-T08] ایمپورت VFX ضربه + SFX مبارزه (`Kenney` / `Asset Store`) و ثبت در `CREDITS.md`
- **فایل:** `Assets/_Project/ThirdParty/` • [CREDITS.md](../CREDITS.md)
- **Prev:** `AM-P4-T07` | **Depends On:** `AM-P4-T07` | **Unlocks:** `AM-P4-T09`
- **تخمین:** `8 min` | **اولویت:** `Must` | **اسکیل:** `game-assets-pipeline`
- **SoD:** ایمپورت `Hit Impact Effects FREE` (یا `Free Quick Effects Vol. 1`) + `Kenney Impact Sounds` (`CC0`) و `Kenney RPG Audio` (`CC0`) داخل `Assets/_Project/ThirdParty/` و ثبت کامل در `CREDITS.md`.
- **DoD:** هیچ فایل صوتی/VFX ارور کامپایل یا متریال صورتی ندارد؛ SFXها با `Force To Mono` برای صدای 3D تنظیم شده‌اند.
- **AC:** **Given** یکی از Prefabهای جرقه ضربه در صحنه کشیده می‌شود → **Then** در URP تمیز پخش و محو می‌شود.

---

### [AM-P4-T09] ساخت `SwordTrailAndGlow.cs` (رد شمشیر + فلش طلایی/آبی **روی شمشیر خودت**!)
- **فایل:** `Assets/_Project/Scripts/Combat/SwordTrailAndGlow.cs` • `Knight_FP.prefab`
- **Prev:** `AM-P4-T08` | **Depends On:** `AM-P4-T03`, `AM-P3-T12`, `AM-P3-T13` | **Unlocks:** `AM-P4-T10`
- **تخمین:** `7 min` | **اولویت:** `Must` | **اسکیل:** `game-feel-juice`
- **SoD:** افزودن یک `TrailRenderer` سبک نوک شمشیر (فقط حین فاز ضربه روشن است؛ روی Heavy رنگ طلایی/پررنگ‌تر دارد) + فلش `MaterialPropertyBlock` روی **`SwordVisual`** هنگام `Block` (تنت نقره‌ای-آبی) و **`Perfect Parry`** (فلش طلایی `#FFB800` **قابل دیدن در `Game View`!**).
- **DoD:** خارج از ضربه `emitting = false` است؛ صفر کپی از متریال در زمان اجرا.
- **AC:** **Given** بازیکن کامبو می‌زند یا `Parry` موفق می‌گیرد → **Then** در همان `Game View` رد شمشیر و فلش طلایی تیغه فوراً دیده می‌شود.

---

### [AM-P4-T10] ساخت `CombatVfxSpawner.cs` (جرقه ضربه، Heavy، Block و انفجار طلایی Parry)
- **فایل:** `Assets/_Project/Scripts/Combat/CombatVfxSpawner.cs` • `Knight_FP.prefab`
- **Prev:** `AM-P4-T09` | **Depends On:** `AM-P4-T08`, `AM-P3-T07`, `AM-P3-T14` | **Unlocks:** `AM-P4-T11`
- **تخمین:** `8 min` | **اولویت:** `Must` | **اسکیل:** `game-feel-juice`
- **SoD:** پخش Prefabهای VFX متناسب با نوع برخورد (`LightHit`, `HeavyHit`, `BlockSparks`, `ParryBurst` طلایی) با پاکسازی خودکار (`Destroy` پس از پایان یا Pool سبک):
  - برای ضربات محلی (`NPC`/`Cube`): مستقیم از `MeleeAttack.OnHitTarget`.
  - برای دوئل آنلاین (`PvP`): از رویدادهای `NetworkPvPCombat` روی سرور با `Rpc(SendTo.Everyone)` کوتاه.
- **DoD:** هیچ ذره/آبجکتی روی صحنه باقی نمی‌ماند (Memory Leak = صفر) و دید کراس‌هیر کور نمی‌شود.
- **AC:** **Given** بازیکن به NPC ضربه می‌زند یا در PvP `Parry` می‌گیرد → **Then** جرقه دقیقاً در `hitPoint` پخش می‌شود.

---

### [AM-P4-T11] ساخت `CombatSfxPlayer.cs` (صدای ضربات ۱/۲/۳، برخورد، Block، Parry، Dash، Hurt)
- **فایل:** `Assets/_Project/Scripts/Combat/CombatSfxPlayer.cs` • `Knight_FP.prefab`
- **Prev:** `AM-P4-T10` | **Depends On:** `AM-P4-T08`, `AM-P2-T06`, `AM-P3-T11`, `AM-P3-T13` | **Unlocks:** `AM-P4-T12`
- **تخمین:** `8 min` | **اولویت:** `Must` | **اسکیل:** `game-feel-juice`, `game-assets-pipeline`
- **SoD:** پخش افکت‌های صوتی مبارزه با **`±8%` تنوع Pitch تصادفی** تا صداها تکراری و آزاردهنده نشوند: Swing 1/2، Swing 3 Heavy، Hit، Block Clang، Parry Ring، Dash Whoosh، Hurt! (پشتیبانی از آرایه چند واریانت کلیپ برای هر اکشن.)
- **DoD:** همه کلیپ‌ها از Inspector تنظیم می‌شوند؛ هیچ صدایی بدون `Clip` خطا نمی‌دهد.
- **AC:** **Given** بازیکن ۳ بار پشت‌سرهم شمشیر می‌زند، دش می‌رود و بلاک/پری می‌کند → **Then** هر اکشن صدای واضح، متناسب و با Pitch کمی متفاوت دارد.

---

### [AM-P4-T12] ساخت `FootstepSfx.cs` (صدای قدم مبتنی بر مسافت روی کف آرنا)
- **فایل:** `Assets/_Project/Scripts/Player/FootstepSfx.cs` • `Knight_FP.prefab`
- **Prev:** `AM-P4-T11` | **Depends On:** `AM-P4-T08`, `AM-P1-T16`, `AM-P2-T06` | **Unlocks:** `AM-P4-T13`
- **تخمین:** `5 min` | **اولویت:** `Should` | **اسکیل:** `game-feel-juice`
- **SoD:** پخش صدای قدم فقط وقتی بازیکن روی زمین (`isGrounded`) است، در `UI Mode` نیست، در حال `Dash` نیست، و مسافت واقعی ≥ `stepDistance` (`~2.0m`) طی شده است (همراه تنوع `±7%` Pitch).
- **DoD:** وقتی بازیکن می‌ایستد یا در `DuelCountdown` است هیچ صدای قدمی پخش نمی‌شود.
- **AC:** **Given** بازیکن با سرعت پایه `6 m/s` می‌دود → **Then** حدود `3` قدم ریتمیک در ثانیه با Pitch متغیر شنیده می‌شود.

---

### [AM-P4-T13] ساخت `AudioMixer` مشترک پروژه (`Master` / `SFX` / `Music`) + مسیریابی Track A
- **فایل:** `Assets/_Project/Audio/MainAudioMixer.mixer` *(پوشه مشترک — هماهنگ با کامران)*
- **Prev:** `AM-P4-T12` | **Depends On:** `AM-P4-T11`, `AM-P4-T12` | **Unlocks:** `AM-P4-T14`
- **تخمین:** `6 min` | **اولویت:** `Must` | **اسکیل:** `using-unity` (`route-audio-to-mixer-groups`), `game-assets-pipeline`
- **SoD:** ساخت `MainAudioMixer` با ۳ گروه **`Master`**, **`SFX`**, **`Music`** و Exposed Parameters (`MasterVolume`, `SfxVolume`, `MusicVolume` روی مقیاس لگاریتمی `dB`!) و اتصال `CombatSfxPlayer` و `FootstepSfx` به گروه **`SFX`**.
- **DoD:** هیچ `AudioSource` مبارزه‌ای مستقیم بدون گروه روی خروجی نمی‌رود.
- **AC:** **Given** مقدار `SfxVolume` پایین آورده می‌شود → **Then** صدای شمشیر و قدم فوراً کم می‌شود بدون اثر روی `Music`.

---

### [AM-P4-T14] ساخت `SecondWindVfxAudio.cs` (حلقه موج پوش‌بک + صدای زنده شدن مجدد)
- **فایل:** `Assets/_Project/Scripts/Player/SecondWindVfxAudio.cs` • `Knight_FP.prefab`
- **Prev:** `AM-P4-T13` | **Depends On:** `AM-P2-T09`, `AM-P4-T08`, `AM-P4-T13` | **Unlocks:** `AM-P4-T15`
- **تخمین:** `6 min` | **اولویت:** `Should` | **اسکیل:** `game-feel-juice`
- **SoD:** گوش دادن به `SecondWindRespawn.OnRespawnCompleted` و پخش همزمان ۱) موج/ذره شعاعی (`pushbackRadius`) در محل بازیکن و ۲) صدای احیای انرژی‌زا (از `AudioMixer/SFX`).
- **DoD:** در فاز `PvP` هرگز پخش نمی‌شود؛ تمام ذرات خودکار پاک می‌شوند.
- **AC:** **Given** بازیکن وسط ویو می‌میرد و پس از `3s` زنده می‌شود → **Then** موج سبز/نقره‌ای پوش‌بک و صدای احیا هم‌زمان با عقب راندن دشمنان اجرا می‌شوند.

---

### بلوک A3: بالانس TTK، بهینه‌سازی عملکرد و تست آنلاین Beta

### [AM-P4-T15] ممیزی ریاضی **PvP TTK** و ثبت جدول مرجع در `docs/BALANCE_TABLE.md`
- **فایل:** `docs/BALANCE_TABLE.md` *(جدید — مرجع مشترک AM و KM!)*
- **Prev:** `AM-P4-T14` | **Depends On:** `AM-P3-T11`, `AM-P3-T13`, `GDD.md` | **Unlocks:** `AM-P4-T16`
- **تخمین:** `8 min` | **اولویت:** `Must` | **اسکیل:** `game-stats-balance`
- **SoD:** محاسبه دقیق `DPS` و **`TTK`** (تعداد ضربه و زمان تا مرگ) در ۳ سناریو:
  1. پایه (`100 HP`, `20 DMG`, `1.5/s` + کامبوی `1.0/1.0/1.4`) → `20+20+28+20+20 = 5 ضربه (~3.3s)`
  2. بیلد دفاعی (Draft + Shop پر از `Red`)
  3. بیلد تهاجمی (`Gold` + `Blue`)
  - تعریف بازه هدف جذاب برای دوئل PvP (`~8 تا 15 ثانیه` واقعی با `Dash`, `Block`, `Parry` — نه `2s` تک‌ضرب و نه `40s` خسته‌کننده!).
- **DoD:** هیچ عدد جادویی بدون فرمول رها نشده؛ سهم `Block` و `Parry` در TTK ثبت شده است.
- **AC:** **Given** طراح یک تغییر در جدول می‌دهد → **Then** مشخص است روی بیلد `HP` vs `Damage` چه تأثیری می‌گذارد (نبود Dominant Strategy).

---

### [AM-P4-T16] اعمال تنظیمات بالانس PvP روی فایل‌های داده (`1 متغیر در هر مرحله!`)
- **فایل:** `DefaultKnightStats.asset` • `Knight_FP.prefab` (`MeleeComboState`, `PlayerBlockParry`, `MeleeKnockback`)
- **Prev:** `AM-P4-T15` | **Depends On:** `AM-P4-T15` | **Unlocks:** `AM-P4-T17`
- **تخمین:** `7 min` | **اولویت:** `Must` | **اسکیل:** `game-stats-balance`
- **SoD:** اعمال اعداد قفل‌شده از `docs/BALANCE_TABLE.md` روی Assetها و Prefab (ثبت دلیل هر تغییر در `Phase Gate Log`).
- **DoD:** هیچ عددی در منطق C# هاردکد نشده است.
- **AC:** **Given** دو بازیکن با بیلد پایه یا کامل می‌جنگند → **Then** زمان واقعی دوئل نزدیک به هدف `BALANCE_TABLE.md` است و نه `One-Shot` دارد نه فرسایشی.

---

### [AM-P4-T17] بررسی عملکرد (Performance / Draw Calls / Material & VFX Leaks)
- **فایل:** تست پروفایلر روی `Arena_Combat.unity` (فقط فیکس در صورت کشف نشت)
- **Prev:** `AM-P4-T16` | **Depends On:** `AM-P4-T02..T14` | **Unlocks:** `AM-P4-T18`
- **تخمین:** `7 min` | **اولویت:** `Should` | **اسکیل:** `game-qa-playtest`
- **SoD:** بررسی `Stats` و `Profiler` در Play Mode حین کامبو/VFX/Audio مداوم: بررسی نبود رشد بی‌رویه `Mesh`/`Material`/`Particle`/`AudioSource` در طول ۶۰ ثانیه مبارزه.
- **DoD:** صفر کپی Runtime متریال و افت فریم محسوس هنگام `Heavy Hit` / `Parry` وجود ندارد.
- **AC:** **Given** بازیکن `30` ضربه کامبو و `10` VFX می‌زند → **Then** تعداد آبجکت‌های فعال در Hierarchy بعد از `2s` به حالت ثابت برمی‌گردد.

---

### [AM-P4-T18] تست کامل آنلاین **Beta Track A** (`Editor + Windows Build`)
- **فایل:** بدون فایل کد جدید (گزارش تست در `Phase Gate Log`)
- **Prev:** `AM-P4-T17` | **Depends On:** `AM-P4-T01..T17` | **Unlocks:** `SYNC-P4`
- **تخمین:** `12 min` | **اولویت:** `Must` | **اسکیل:** `game-qa-playtest`
- **SoD:** تست واقعی ۲ نفره با تمام است‌های جدید فاز ۴ (مدل شوالیه/شمشیر/سپر، دکور آرنا، Post-Processing، VFX برخورد، صدای مبارزه/قدم، `AudioMixer`، بالانس جدید + `3× Rematch`).
- **DoD:** صفر باگ `P0`/`P1` در `Console`؛ تمام متریال‌ها، انیمیشن‌ها و صداها روی بیلد Windows نیز عین ادیتور اجرا می‌شوند.
- **AC:** **Given** ۲ بازیکن با Build آنلاین دوئل می‌کنند → **Then** تمام بازخوردهای بصری و صوتی روی هر دو صفحه هماهنگ و با نرخ فریم روان پخش می‌شوند.

---

## بخش دوم (Track B — کامران): کارت‌های `KM-P4-T01` تا `KM-P4-T18`

> **کامران می‌تواند همین الان (چون `KM-P3` تمام است ✅!) از `KM-P4-T01` شروع کند!**

### بلوک B1: قوطی‌های سه‌بعدی مانستر، آیکون‌های کارت و مدل‌های ۳ نوع دشمن

### [KM-P4-T01] دانلود و ایمپورت مدل سه‌بعدی قوطی (`Poly Pizza` / `Sketchfab`) + ثبت در `CREDITS.md`
- **فایل:** `Assets/_Project/ThirdParty/MonsterCan/` • [CREDITS.md](../CREDITS.md)
- **Prev:** `KM-P3-T22` (`✅ Done`) | **Depends On:** `KM-P1-T13` (`✅ Done`) | **Unlocks:** `KM-P4-T02`
- **تخمین:** `6 min` | **اولویت:** `Must` | **اسکیل:** `game-assets-pipeline`
- **SoD:** دانلود `Soda Can` از Poly Pizza (`https://poly.pizza/m/1be087d0-ab82-47b6-84c8-9f9ea9060fd9`) یا `Energy Drink Can` از Sketchfab، ایمپورت به URP و ثبت دقیق لینک و لایسنس در `CREDITS.md`.
- **DoD:** مدل بدون Collider اضافه و با مقیاس صحیح (`ارتفاع ~0.5–0.7m` تا از فاصله دور روی زمین خوانا باشد!) و متریال URP سالم است.
- **AC:** **Given** مدل قوطی روی کف آرنا گذاشته می‌شود → **Then** ظاهر و نسبت ابعاد قوطی نوشیدنی انرژی‌زا کاملاً واضح است.

---

### [KM-P4-T02] ساخت ۶ متریال و واریانت قوطی رنگی (`Classic`, `Red`, `Blue`, `Silver`, `Gold`, `Purple`)
- **فایل:** `Assets/_Project/Materials/` • `Assets/_Project/Prefabs/Pickups/CanModel_*.prefab`
- **Prev:** `KM-P4-T01` | **Depends On:** `KM-P4-T01`, `docs/STYLE_BIBLE.md` | **Unlocks:** `KM-P4-T03`
- **تخمین:** `8 min` | **اولویت:** `Must` | **اسکیل:** `game-assets-pipeline`
- **SoD:** ساخت ۶ مدل/متریال قوطی بر اساس پالت قفل‌شده `STYLE_BIBLE.md` با کمی `Emission` ملایم (`~0.3–0.6`) تا زیر `Bloom` فاز ۴ (`AM-P4-T07`) بدرخشند (`Classic #44FF1A`, `Red #E62238`, `Blue #00B4FF`, `Silver #DCE3EC`, `Gold #FFB800`, `Purple #9D4EDD`).
- **DoD:** هر ۶ رنگ از فاصله `15m` روی پس‌زمینه قهوه‌ای تیره `#3F240C` فوراً از هم تفکیک می‌شوند.
- **AC:** **Given** ۶ قوطی کنار هم روی زمین قرار می‌گیرند → **Then** هیچ دو رنگی با هم اشتباه گرفته نمی‌شوند.

---

### [KM-P4-T03] ارتقای `Pickup_MonsterCan_Classic.prefab` به مدل سه‌بعدی واقعی + هاله نئون سبز
- **فایل:** `Assets/_Project/Prefabs/Pickups/Pickup_MonsterCan_Classic.prefab`
- **Prev:** `KM-P4-T02` | **Depends On:** `KM-P4-T02`, `KM-P2-T06` | **Unlocks:** `KM-P4-T04`
- **تخمین:** `6 min` | **اولویت:** `Must` | **اسکیل:** `game-assets-pipeline`, `game-feel-juice`
- **SoD:** جایگزینی استوانه موقت داخل `Visual` با `CanModel_Classic` + افزودن یک حلقه نورانی/ذره سبک سبز نئون پایین قوطی تا روی زمین آرنا در کمتر از `0.5s` به چشم بیاید (`SphereCollider Trigger` و `CanPickupCollector` دست‌نخورده می‌مانند!).
- **DoD:** چرخش/شناوری (`PickupBobRotate`) و جمع‌آوری (`+1`) دقیق مثل قبل کار می‌کنند.
- **AC:** **Given** دشمن کشته می‌شود و قوطی می‌افتد → **Then** قوطی سه‌بعدی واقعی سبز نئون می‌چرخد و از فاصله دور واضح دیده می‌شود.

---

### [KM-P4-T04] استانداردسازی ۴ آیکون کارت آماده در `media/pics/cards/` (تغییر نام **داخل Unity**!)
- **فایل:** `Assets/_Project/media/pics/cards/**`
- **Prev:** `KM-P4-T03` | **Depends On:** `docs/STYLE_BIBLE.md` (بخش ۴) | **Unlocks:** `KM-P4-T05`
- **تخمین:** `6 min` | **اولویت:** `Must` | **اسکیل:** `game-assets-pipeline`
- **SoD:** تنظیم **`Texture Type = Sprite (2D and UI)`** روی ۴ فایل `.png` ثبت‌شده در `STYLE_BIBLE.md` بخش ۴، و تغییر نام **فقط داخل Unity** (برای حفظ GUIDها!):
  - `attack power/Gemini_Generated_Image_76e93aa45effe065.png` → `spr_card_attack_power.png`
  - `attack speed/attack speed transparent.png` → `spr_card_attack_speed.png`
  - `max health/Gemini_Generated_Image_52d5cdc9ca9916cd.png` → `spr_card_max_health.png`
  - `movement speed/Gemini_Generated_Image_c85f22a95232daf5.png` → `spr_card_move_speed.png`
  - *(اختیاری: ساخت/افزودن یک آیکون بنفش `spr_card_special.png` برای کارت رزرو Purple.)*
- **DoD:** هیچ‌کدام بیرون Unity rename نشده‌اند و همه به عنوان `Sprite` تمیز ایمپورت شده‌اند.
- **AC:** **Given** فایل‌های `.png` داخل Project Window کلیک می‌شوند → **Then** همگی `Sprite (2D and UI)` و پس‌زمینه شفاف سالم دارند.

---

### [KM-P4-T05] اتصال ۴ آیکون کارت و شاپ به `Card_*.asset` و `Shop_*.asset`
- **فایل:** `Assets/_Project/Data/Upgrades/Card_*.asset` • `Assets/_Project/Data/Shop/Shop_*.asset`
- **Prev:** `KM-P4-T04` | **Depends On:** `KM-P4-T04`, `KM-P3-T02`, `KM-P3-T03` | **Unlocks:** `KM-P4-T06`
- **تخمین:** `6 min` | **اولویت:** `Must` | **اسکیل:** `game-level-ui-design`
- **SoD:** قرار دادن هر Sprite در فیلد آیکون متناظر داخل `UpgradeCardData` و `ShopItemData` + روشن کردن **`Preserve Aspect = true`** روی `Image` داخل `UpgradeCardView.prefab` و `ShopItemView.prefab`.
- **DoD:** هیچ آیکونی کشیده/دفرمه نمی‌شود و در `720p` و `1080p` واضح دیده می‌شود.
- **AC:** **Given** پنل `Draft` یا `Shop` باز می‌شود → **Then** هر آیتم کنار متن خودش آیکون اختصاصی خودش را تمیز نمایش می‌دهد.

---

### [KM-P4-T06] دانلود و ایمپورت `KayKit Skeletons` (`CC0`) و `Animals FREE` (اسب `ithappy`) + `CREDITS.md`
- **فایل:** `Assets/_Project/ThirdParty/KayKit_Skeletons/` • `.../ithappy_AnimalsFree/` • [CREDITS.md](../CREDITS.md)
- **Prev:** `KM-P4-T05` | **Depends On:** `KM-P4-T05` | **Unlocks:** `KM-P4-T07`
- **تخمین:** `8 min` | **اولویت:** `Must` | **اسکیل:** `game-assets-pipeline`
- **SoD:** ایمپورت `KayKit Skeletons` (`https://kaylousberg.itch.io/kaykit-character-pack-skeletons` — `CC0`) و `Animals FREE by ithappy` (`https://assetstore.unity.com/packages/3d/characters/animals/animals-free-low-poly-asset-pack-by-ithappy-260727` — URP)، تبدیل متریال‌ها در صورت نیاز و ثبت هر دو در `CREDITS.md`.
- **DoD:** صفر متریال صورتی و صفر خطای کامپایل در Unity 6.
- **AC:** **Given** مدل اسکلت و اسب داخل صحنه تست گذاشته می‌شوند → **Then** انیمیشن‌ها و تکسچرها در URP کاملاً سالم دیده می‌شوند.

---

### [KM-P4-T07] جایگزینی مدل‌های `NPC_Basic.prefab` و `NPC_Ranged.prefab` با اسکلت‌های واقعی + `Animator`
- **فایل:** `Assets/_Project/Prefabs/Enemies/NPC_Basic.prefab` • `NPC_Ranged.prefab`
- **Prev:** `KM-P4-T06` | **Depends On:** `KM-P4-T06`, `KM-P3-T19` | **Unlocks:** `KM-P4-T08`
- **تخمین:** `10 min` | **اولویت:** `Must` | **اسکیل:** `game-assets-pipeline`, `game-feel-juice`
- **SoD:** جایگزینی کپسول‌های `NPC_Basic` با **Skeleton Warrior** و `NPC_Ranged` با **Skeleton Mage** (رو به `+Z`، Pivot کف پا `Y = 0`، بدون Collider اضافه روی مش، اتصال `HitFlashFeedback.targetRenderers` به مش جدید!) + یک `AnimatorController` ساده (`Idle` / `Run` / `Attack`).
- **DoD:** تفکیک سیلوئت `Melee` vs `Ranged` در کمتر از `0.5s` و فلش برخورد قرمز/سفید روی مش جدید کار می‌کند.
- **AC:** **Given** `Wave 2` شروع می‌شود → **Then** اسکلت‌های نزدیک‌زن می‌دوند و اسکلت جادوگر از دور تلگراف فایربال می‌دهد.

---

### [KM-P4-T08] جایگزینی مدل `NPC_Horseman.prefab` با اسب واقعی `ithappy` + سوارکار اسکلت
- **فایل:** `Assets/_Project/Prefabs/Enemies/NPC_Horseman.prefab`
- **Prev:** `KM-P4-T07` | **Depends On:** `KM-P4-T06`, `KM-P3-T20` | **Unlocks:** `KM-P4-T09`
- **تخمین:** `10 min` | **اولویت:** `Should` | **اسکیل:** `game-assets-pipeline`, `game-feel-juice`
- **SoD:** قرار دادن مدل اسب (با انیمیشن `Run`/`Walk` و رنگ تیره/قرمز-نارنجی متمایز از کف!) به‌عنوان `Mount` و یک مدل اسکلت سوار روی پشتش (`RiderVisual` — فقط نمایشی تا وقتی اسب بمیرد و `NPC_Rider` واقعی فعال شود!).
- **DoD:** هیت‌باکس و `HorsemanMount.OnDied` دقیق مثل `KM-P3-T20` کار می‌کنند (مرگ اسب → `2` قوطی + اسپاون `Rider`).
- **AC:** **Given** `Wave 3` شروع می‌شود → **Then** مینی‌باس سواره با اسب واقعی و سوارکار وارد آرنا می‌شود و با مرگ اسب، سوارکار پیاده به نبرد ادامه می‌دهد!

---

### بلوک B2: موسیقی، صداهای UI/ویو، ذرات پیکاپ/مرگ و پولیش ظاهری ۷ پنل UI

### [KM-P4-T09] دانلود و ایمپورت `Kenney UI Audio` و موسیقی Loop (`OpenGameArt CC0`) + `CREDITS.md`
- **فایل:** `Assets/_Project/ThirdParty/Audio/` • [CREDITS.md](../CREDITS.md)
- **Prev:** `KM-P4-T08` | **Depends On:** `KM-P4-T08` | **Unlocks:** `KM-P4-T10`
- **تخمین:** `8 min` | **اولویت:** `Must` | **اسکیل:** `game-assets-pipeline`
- **SoD:** ایمپورت `Kenney UI Audio` / `Interface Sounds` (`CC0`) + ۲ ترک موسیقی Loopable (`CC0` از OpenGameArt: ۱ ترک ریتمیک برای `Waves/Lobby` + ۱ ترک پرتنش برای `PvP Boss Duel`) + تنظیم `Streaming` برای موسیقی و ثبت لینک دقیق هر ترک در `CREDITS.md`.
- **DoD:** هیچ ترک موسیقی در نقطه Loop کلیک/پرش ندارد و لایسنس همه ثبت شده است.
- **AC:** **Given** هر ترک با `Loop = true` پخش می‌شود → **Then** انتقال پایان به آغاز نرم و بدون سکوت است.

---

### [KM-P4-T10] ساخت `MusicManager.cs` (تغییر نرم موسیقی بر اساس `MatchPhase`)
- **فایل:** `Assets/_Project/Scripts/UI/MusicManager.cs` *(یا `Audio/` — مشترک با `AudioMixer/Music`)*
- **Prev:** `KM-P4-T09` | **Depends On:** `KM-P4-T09`, `AM-P3-T01`, `AM-P4-T13` | **Unlocks:** `KM-P4-T11`
- **تخمین:** `8 min` | **اولویت:** `Must` | **اسکیل:** `game-feel-juice`
- **SoD:** یک مدیر موسیقی متصل به `NetworkMatchManager.OnPhaseChanged` با **Crossfade کوتاه (`~0.8s`)**:
  - `Lobby` / `Shop` / `WaitingForOpponent` → ترک آرام/آماده‌باش (یا ولوم پایین‌تر ترک ویو)
  - `Waves` → ترک پرانرژی ویو
  - `DuelCountdown` / `PvP` → ترک حماسی دوئل باس!
  - `MatchOver` → استینگر کوتاه پایان مچ
  - مسیریابی خروجی به گروه **`Music`** داخل `MainAudioMixer`!
- **DoD:** در `Rematch` موسیقی بدون دبل شدن (`DontDestroy` امن/بدون Duplicate) به ترک `Waves` برمی‌گردد.
- **AC:** **Given** فاز از `Waves` به `PvP` می‌رود → **Then** موسیقی نرم و بدون پرش به ترک دوئل سوئیچ می‌شود.

---

### [KM-P4-T11] ساخت `UiSfxPlayer.cs` (صداهای کلیک، هاور، انتخاب کارت، خرید، `Ready` و `3-2-1`)
- **فایل:** `Assets/_Project/Scripts/UI/UiSfxPlayer.cs`
- **Prev:** `KM-P4-T10` | **Depends On:** `KM-P4-T09`, `KM-P3-T14`, `AM-P4-T13` | **Unlocks:** `KM-P4-T12`
- **تخمین:** `7 min` | **اولویت:** `Must` | **اسکیل:** `game-feel-juice`
- **SoD:** متدهای عمومی کوتاه (`PlayClick`, `PlayCardPick`, `PlayShopBuy`, `PlayErrorBuzz`, `PlayCountdownTick`, `PlayFightHorn`, `PlayVictory`, `PlayDefeat`) متصل به گروه **`SFX`** داخل `MainAudioMixer` و وصل‌شده به دکمه‌های UI.
- **DoD:** هیچ دکمه‌ای بی‌صدا نیست و خرید ناموفق (پول کم) صدای خطای واضح می‌دهد.
- **AC:** **Given** بازیکن از شاپ خرید می‌کند یا شمارش `3-2-1-FIGHT!` اجرا می‌شود → **Then** هر کدام SFX واضح و هماهنگ دارند.

---

### [KM-P4-T12] افزودن VFX پیکاپ قوطی، مرگ NPC، دنباله فایربال و انفجار مرگ اسب
- **فایل:** `Assets/_Project/Prefabs/Pickups/Pickup_MonsterCan_Classic.prefab` • `NPC_*.prefab` • `Projectile_Fireball.prefab`
- **Prev:** `KM-P4-T11` | **Depends On:** `AM-P4-T08`, `KM-P4-T03`, `KM-P4-T07`, `KM-P4-T08` | **Unlocks:** `KM-P4-T13`
- **تخمین:** `9 min` | **اولویت:** `Should` | **اسکیل:** `game-feel-juice`
- **SoD:** ۴ افکت کوچک اما فوق‌العاده اثرگذار:
  1. جرقه سبز نئون هنگام برداشتن قوطی کلاسیک
  2. پودر استخوان/انفجار کوتاه هنگام مرگ NPC
  3. دنباله آتش (`TrailRenderer` / ذره نارنجی) پشت `Projectile_Fireball`
  4. انفجار گرد و غبار درست لحظه مرگ **اسب** (`HorsemanMount`) قبل از اسپاون `Rider`!
- **DoD:** تمام آبجکت‌های VFX خودکار بعد از اتمام پاک می‌شوند (صفر نشت حافظه).
- **AC:** **Given** فایربال پرتاب می‌شود یا اسب می‌میرد → **Then** مسیر فایربال و تغییر فاز `Horseman` کاملاً سینمایی و خوانا هستند.

---

### [KM-P4-T13] پولیش تلگراف حملات دشمن + اعداد شناور کوتاه (`Damage/Parry Popup` اختیاری)
- **فایل:** `Assets/_Project/Prefabs/Enemies/NPC_*.prefab` • `Scripts/UI/FloatingTextPopup.cs` *(اختیاری)*
- **Prev:** `KM-P4-T12` | **Depends On:** `KM-P4-T07`, `KM-P3-T19` | **Unlocks:** `KM-P4-T14`
- **تخمین:** `8 min` | **اولویت:** `Should` | **اسکیل:** `game-feel-juice`, `game-level-ui-design`
- **SoD:** تقویت خوانایی تلگراف دشمن‌ها (حلقه نارنجی/قرمز شارژ روی `NPC_Ranged` در `0.6s`، فلش قرمز روشن قبل از ضربه `NPC_Basic` در `0.35s`) + (اختیاری) پاپ‌آپ خیلی سبک `-20` / **`-28!`** / **`PARRY!`** در فضای سه‌بعدی!
- **DoD:** افکت‌ها هرگز هیت‌باکس یا فایربال را پنهان نمی‌کنند.
- **AC:** **Given** دشمن آماده ضربه یا شلیک فایربال می‌شود → **Then** بازیکن در کمتر از `0.2s` متوجه می‌شود و فرصت `Dash` / `Block` دارد.

---

### [KM-P4-T14] پاس پولیش بصری ۷ پنل UI (تم یکپارچه **Monster Dark + `#44FF1A` Neon**)
- **فایل:** `Assets/_Project/Prefabs/UI/*.prefab`
- **Prev:** `KM-P4-T13` | **Depends On:** `KM-P4-T05`, `KM-P3-T14` | **Unlocks:** `KM-P4-T15`
- **تخمین:** `10 min` | **اولویت:** `Must` | **اسکیل:** `game-level-ui-design`, `game-assets-pipeline`
- **SoD:** یکسان‌سازی ظاهر تمام ۷ پنل (`MainMenu`, `Lobby`, `Draft`, `Shop`, `Waiting`, `DuelHUD`, `Winner`) طبق `STYLE_BIBLE.md`:
  - پس‌زمینه ذغالی نیمه‌شفاف (`#0D0F0E`)، کادر و دکمه‌های اصلی **سبز نئون `#44FF1A`**، فونت خوانا و درشت برای `720p` و `1080p`
  - رنگ کادر هر کارت/آیتم شاپ مطابق رنگ قوطی متناظر (`Red/Blue/Silver/Gold/Purple`)!
- **DoD:** کنتراست متن و پس‌زمینه عالی است و هیچ متنی در `1280×720` یا `1920×1080` بریده نمی‌شود.
- **AC:** **Given** کاربر از منوی اصلی وارد شاپ و دوئل می‌شود → **Then** تمام صفحات یک هویت بصری واحد، مدرن و تبلیغاتی برند مانستر دارند.

---

### [KM-P4-T15] اتصال `AudioVolumeController` به `MainAudioMixer` (`Master` / `SFX` / `Music`)
- **فایل:** `Assets/_Project/Scripts/UI/AudioVolumeController.cs`
- **Prev:** `KM-P4-T14` | **Depends On:** `AM-P4-T13`, `KM-P3-T12` | **Unlocks:** `KM-P4-T16`
- **تخمین:** `5 min` | **اولویت:** `Must` | **اسکیل:** `using-unity` (`route-audio-to-mixer-groups`), `game-level-ui-design`
- **SoD:** به‌روزرسانی `AudioVolumeController` تا اسلایدرها و `Mute` مستقیم `MasterVolume`، `SfxVolume` و `MusicVolume` را روی `MainAudioMixer` با تبدیل لگاریتمی `20 * log10(Mathf.Max(0.0001f, v))` تنظیم کرده و در `PlayerPrefs` ذخیره کنند.
- **DoD:** تغییر ولوم بین `MainMenu` و `PauseMenu` کاملاً همگام است و پس از بستن و باز کردن دوباره بازی حفظ می‌شود.
- **AC:** **Given** بازیکن `Mute` می‌زند و دوباره برمی‌دارد → **Then** صدا دقیقاً به ولوم قبلی برمی‌گردد.

---

### بلوک B3: بالانس نهایی موج/اقتصاد، ممیزی `CREDITS.md` و تست Beta

### [KM-P4-T16] بالانس نهایی `Wave_01..03`, `EnemyStats_*` و اقتصاد شاپ با `docs/BALANCE_TABLE.md`
- **فایل:** `Assets/_Project/Data/Enemies/*.asset` • `Data/Waves/*.asset` • `Data/Shop/*.asset`
- **Prev:** `KM-P4-T15` | **Depends On:** `AM-P4-T15`, `KM-P3-T21` | **Unlocks:** `KM-P4-T17`
- **تخمین:** `7 min` | **اولویت:** `Must` | **اسکیل:** `game-stats-balance`
- **SoD:** بررسی و تنظیم نهایی نسبت درآمد ویوها به قیمت آیتم‌های شاپ:
  - `NPC_Basic`: `~3 hits` تا مرگ (`60 HP`)
  - `NPC_Ranged`: `~2–3 hits` تا مرگ (`45–50 HP`)
  - `NPC_Horseman`: اسب `~4 hits` (`80 HP`, `+2` قوطی جایزه!) + سوارکار `~3 hits` (`60 HP`)
  - جمع قوطی‌های ویو ۱–۳ ≈ **`18–26 Classic Cans`** (قدرت خرید ۱–۲ آیتم شاپ + تصمیم واقعی بین `Red/Gold/Blue/Silver`).
- **DoD:** هیچ ویویی بیش از حد طولانی (Bullet Sponge) یا بیش از حد آسان نیست.
- **AC:** **Given** بازیکن بدون مرگ ویو ۱ تا ۳ را تمام می‌کند → **Then** می‌تواند دقیقاً `2` آیتم شاپ استاندارد (مثلاً `Red 8 + Gold 10`) بخرد.

---

### [KM-P4-T17] ممیزی نهایی لایسنس‌ها در `CREDITS.md` (چک حقوقی قبل از Phase 5/6)
- **فایل:** [CREDITS.md](../CREDITS.md)
- **Prev:** `KM-P4-T16` | **Depends On:** `AM-P4-T01`, `AM-P4-T08`, `KM-P4-T01`, `KM-P4-T06`, `KM-P4-T09` | **Unlocks:** `KM-P4-T18`
- **تخمین:** `5 min` | **اولویت:** `Must` | **اسکیل:** `game-assets-pipeline`
- **SoD:** تطبیق یک‌به‌یک کل پوشه `Assets/_Project/ThirdParty/` و `media/pics/cards/` با جدول `CREDITS.md` (ثبت سازنده، URL واقعی، نوع لایسنس: `CC0` / `CC-BY` / `Unity EULA` / `AI-Generated`).
- **DoD:** هیچ است خارجی بدون منبع یا لایسنس ثبت‌نشده در پروژه نیست.
- **AC:** **Given** پوشه `ThirdParty/` لیست می‌شود → **Then** ۱۰۰٪ بسته‌ها ردیف متناظر در `CREDITS.md` دارند.

---

### [KM-P4-T18] تست کامل مستقل **Beta Track B** (تمام مدل‌ها، آیکون‌ها، VFX، SFX، Music، UI)
- **فایل:** تست روی `UI_Sandbox.unity` (گزارش در `Phase Gate Log`)
- **Prev:** `KM-P4-T17` | **Depends On:** `KM-P4-T01..T17` | **Unlocks:** `SYNC-P4`
- **تخمین:** `10 min` | **اولویت:** `Must` | **اسکیل:** `game-qa-playtest`
- **SoD:** اجرای چرخه کامل `MainMenu → Waves 1→2→3 (Skeletons + Horseman + Cans + VFX + Music) → Draft (آیکون‌های واقعی) → Shop → Winner` در `1280×720` و `1920×1080`.
- **DoD:** صفر `NullRef`، صفر Placeholder ناخواسته روی است‌های `Must`، صفر بریدگی متن.
- **AC:** **Given** کاربر ویو ۳ را تمام می‌کند → **Then** تمام صداها، موسیقی، انیمیشن‌ها، مدل‌ها و آیکون‌ها بدون یک باگ `P0`/`P1` اجرا می‌شوند.

---

## گیت ادغام و نقد انتقادی مشترک (`SYNC-P4` — **Beta Complete!**)
- **مالک:** امیرمهدی + کامران | **Depends On:** `AM-P4-T01..T18` و `KM-P4-T01..T18` | **Unlocks:** **`Phase 5 (Special Monster Abilities GDD 3.F + Onboarding & Final Polish)`**
- **هدف:** ادغام کامل آرت، صدا، `AudioMixer`, VFX و `BALANCE_TABLE.md` داخل **`Main_Game.unity`**، اجرای نقد انتقادی **`game-critical-review` (`Keep / Fix / Cut`)** و ثبت وضعیت برای ورود به فاز ۵.
- **Acceptance Criteria (AC):**
  - **Given** ۲ بازیکن واقعی روی ۲ سیستم / ۲ بیلد Windows متصل می‌شوند → **Then** کل تجربه بازی با **مدل‌های سه‌بعدی واقعی، قوطی‌های مانستر ۶ رنگ، آیکون کارت‌ها، آرنای نورپردازی‌شده، VFX برخورد/Parry/Fireball، موسیقی پویا و بالانس TTK** بدون هیچ باگ `P0`/`P1` و با `3× Rematch` تمیز اجرا می‌شود!
