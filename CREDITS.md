# Credits & Third-Party Asset Licenses — `MonsterKnight`

> تمام منابع شخص ثالث (مدل سه‌بعدی، فونت، تکسچر، افکت صوتی، موسیقی و پکیج‌های کمکی) و وضعیت لایسنس آن‌ها برای رعایت قوانین گیم جم در این فایل ثبت می‌شوند.
> آخرین ممیزی کامل Track B: **`KM-P4-T17`** (`2026-12-28`).

---

## ۱. جدول منابع و دارایی‌ها (Third-Party Assets)

| نام دارایی (Asset) | دسته (Category) | سازنده / منبع (Author & URL) | لایسنس (License) | محل استفاده در پروژه (تعداد فایل) | یادداشت |
|---|---|---|---|---|---|
<<<<<<< HEAD
| *Unity Official Packages (`Input System`, `NGO`, `Multiplayer Services`, `URP`)* | Engine / SDK | Unity Technologies | Unity Companion License | Core Systems | نصب‌شده از Unity Registry |
| *Card Upgrade Icons (Attack Power, Attack Speed, Max Health, Movement Speed)* | 2D UI Art | AI-Generated (Google Gemini) توسط تیم | Internal Jam Asset (check jam AI policy if required) | `Assets/_Project/media/pics/cards/` | ثبت‌شده در `docs/STYLE_BIBLE.md` بخش ۴ |
| *KayKit — Character Pack: Adventurers* | 3D Characters & Weapons | Kay Lousberg — https://kaylousberg.itch.io/kaykit-adventurers | **CC0 1.0** (Public Domain) | `Assets/_Project/ThirdParty/KayKit_Adventurers/` | مدل شوالیه، شمشیر و سپر (`AM-P4-T01`) |
| *(مدل‌ها، فونت‌ها و صداهای فاز ۴ اینجا اضافه می‌شوند)* | — | — | — | — | — |
=======
| *Unity Official Packages (`Input System`, `NGO`, `Multiplayer Services`, `URP`, `AI Navigation`, `UGUI`)* | Engine / SDK | Unity Technologies (`Packages/manifest.json`) | Unity Companion License | Core Systems | نصب‌شده از Unity Registry |
| *Card Upgrade & Currency Icons (`spr_card_*`, `spr_can_classic`)* | 2D UI Art (`768×1024` PNG) | AI-Generated (Google Gemini) توسط تیم | Internal Jam Asset (check jam AI policy if required) | `Assets/_Project/media/pics/cards/` (`6` PNG در `6` پوشه) | ثبت‌شده در `docs/STYLE_BIBLE.md` بخش ۴ |
| *Soda Can (3D Low-Poly Model)* | 3D Model | **jeremy** — Poly Pizza ([Model Page](https://poly.pizza/m/cNjAaDY27fQ) • UUID `1be087d0-ab82-47b6-84c8-9f9ea9060fd9`) | **CC-BY** *(Attribution required)* | `Assets/_Project/ThirdParty/MonsterCan/` (`SodaCan_jeremy.obj`, `.mtl`, `3` متریال URP) | ۳۱۲ مثلث، مقیاس `~0.60m` با ۳ متریال URP (`Rim`, `Body`, `Stripe`) |
| *KayKit — Character Pack: Skeletons (1.0)* | 3D Characters, Weapons & Animations | **Kay Lousberg (KayKit)** — ([kaylousberg.com](https://www.kaylousberg.com) • [GitHub Release](https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Skeletons-1.0) • [itch.io](https://kaylousberg.itch.io/kaykit-skeletons)) | **CC0 1.0 Universal** (`LICENSE.txt` در پوشه پکیج) | `Assets/_Project/ThirdParty/KayKit_Skeletons/` (`4` Character FBX + `6` Weapon FBX + `2` Texture PNG + `Mat_KayKit_Skeleton.mat` + `LICENSE.txt`) | اسکلت‌های `Warrior`, `Mage`, `Minion`, `Rogue` + سلاح‌ها |
| *Animals FREE — Low Poly Asset Pack* | 3D Animated Animals (`Horse`) | **ithappy** — ([Unity Asset Store](https://assetstore.unity.com/packages/3d/characters/animals/animals-free-low-poly-asset-pack-by-ithappy-260727)) | **Unity Asset Store Standard EULA** (Free) | `Assets/ithappy/Animals_FREE/` (`Animations 30`, `Meshes 7`, `Prefabs 7`, `Materials 2`, `Textures 1`, `Scripts 4`, `Scenes 6`, `Skyboxes 2`, `Render_Pipeline_Convert 4`) | مدل و انیمیشن‌های `Horse_001` (`Idle/Walk/Run`) سازگار با URP |
| *Kenney Interface Sounds (1.0)* | UI Audio / SFX (`100 WAV`) | **Kenney** — ([kenney.nl](https://www.kenney.nl/assets/interface-sounds) • [GitHub Mirror](https://github.com/Calinou/kenney-interface-sounds)) | **CC0 1.0 Universal** (`LICENSE.txt` در پوشه پکیج) | `Assets/_Project/ThirdParty/Audio/UI_SFX/` (`100` فایل `.wav` + `LICENSE.txt`) | تنظیم‌شده روی `DecompressOnLoad` و `ForceToMono` |
| *Epic Boss Battle & 5 Chiptunes (Action)* | Background Music (Seamlessly Looping) | **Juhani Junkala (SubspaceAudio)** — OpenGameArt ([Boss Battle Music](https://opengameart.org/content/boss-battle-music) • [5 Chiptunes Action](https://opengameart.org/content/5-chiptunes-action)) | **CC0 1.0 Universal** (`LICENSE.txt` در پوشه پکیج) | `Assets/_Project/ThirdParty/Audio/Music/` (`3` ترک `.wav` + `LICENSE.txt`) | ترک‌های `bgm_lobby_title_loop`, `bgm_waves_loop`, `bgm_pvp_boss_loop` (`Streaming`, `Vorbis 70%`) |
| *Track A Phase 4 Assets (`AM-P4-T01`, `AM-P4-T08`)* | *(Pending Track A Integration)* | امیرمهدی — در گیت ادغام `SYNC-P4` بررسی و اضافه می‌شود | `Pending (TBD in SYNC-P4)` | `Track A` | فعلاً هیچ است خارجی Track A در `ThirdParty/` وجود ندارد |
>>>>>>> 6df3fab8a0e702a8244679166aa467115d6862c2

---

## ۲. متن استاندارد انتساب (Required Attributions)

برای رعایت الزامی لایسنس **CC-BY** در صفحه Credits یا توضیحات انتشار گیم جم:

- `Soda Can` by **jeremy** ([poly.pizza/m/cNjAaDY27fQ](https://poly.pizza/m/cNjAaDY27fQ)) is licensed under **CC-BY** ([creativecommons.org/licenses/by/3.0/](https://creativecommons.org/licenses/by/3.0/)).

*(دارایی‌های **CC0 1.0** — `KayKit`, `Kenney`, `Juhani Junkala` — نیاز به ذکر اجباری ندارند اما برای قدردانی از سازندگان در جدول بالا و Credits بازی حفظ می‌شوند.)*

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
