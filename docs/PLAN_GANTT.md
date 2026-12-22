# نقشه راه و گانت‌چارت خطی پروژه `MonsterKnight`

این فایل **تنها منبع حقیقت (Single Source of Truth)** برای ترتیب اجرای تسک‌ها، وابستگی‌ها و پیشرفت پروژه است.
قالب هر کارت تسک در [TASK_TEMPLATE.md](./TASK_TEMPLATE.md) و قانون اجرای تک‌به‌تک در [AGENTS.md](../AGENTS.md) تعریف شده‌اند.

---

## نشانگر تسک فعال (Active Task Pointer)

- **CURRENT_TASK:** `P1-T01`
- **CURRENT_PHASE:** `Phase 1 — Foundation & Core Greybox (20 Micro-Tasks)`
- **STATUS:** `⬜ Ready to Present`
- **ENGINE / GENRE / TIME-BOX:** `TBD` *(در `P1-T01` تا `P1-T04` نهایی و ثبت می‌شود)*
- **LAST_UPDATED:** `2026-12-22`

> **قانون قفل خطی:** فقط تسک مشخص‌شده در `CURRENT_TASK` اجازه ارائه کامل یا پیاده‌سازی دارد. پس از تأیید `DoD` هر تسک، وضعیت آن در جدول پایین به `✅ Done` تغییر کرده و `CURRENT_TASK` به تسک بعدی منتقل می‌شود.

---

## نمای کلان فازهای پروژه (Macro Roadmap — قانون ۲۰/۵۰/۳۰)

```mermaid
flowchart LR
    P1["Phase 1 (20%)<br/>Foundation & Core Greybox<br/>20 Micro-Tasks"] --> P2["Phase 2 (20%)<br/>Combat & Enemy Loop<br/>~15-20 Micro-Tasks"]
    P2 --> P3["Phase 3 (15%)<br/>Complete Loop (Alpha)<br/>Menu -> Win/Lose -> Restart"]
    P3 --> P4["Phase 4 (15%)<br/>Assets, Stats & Balance (Beta)<br/>Data-Driven Tuning"]
    P4 --> P5["Phase 5 (15%)<br/>Juice, Level & UI Polish<br/>Feel & Onboarding"]
    P5 --> P6["Phase 6 (15%)<br/>Review, QA & Submission<br/>Freeze -> Build -> Upload"]
```

---

## فاز ۱: پایه‌گذاری و پروتوتایپ Greybox حلقه اصلی (۲۰ میکروتسک)

### نمودار وابستگی خطی فاز ۱

```mermaid
flowchart TD
    T01["P1-T01<br/>Concept & One-Sentence Pitch"] --> T02["P1-T02<br/>Core Verb & Win/Lose Spec"]
    T02 --> T03["P1-T03<br/>MoSCoW & Cut-Line Table"]
    T03 --> T04["P1-T04<br/>Engine & Repo Baseline Check"]
    T04 --> T05["P1-T05<br/>Folder Structure & Naming"]
    T05 --> T06["P1-T06<br/>Input Actions Config"]
    T06 --> T07["P1-T07<br/>Bootstrap/Sandbox Scene"]
    T07 --> T08["P1-T08<br/>Greybox Arena & Ground"]
    T08 --> T09["P1-T09<br/>Player Root & Collision"]
    T09 --> T10["P1-T10<br/>Player Data Container (Stats)"]
    T10 --> T11["P1-T11<br/>Player Movement Script"]
    T11 --> T12["P1-T12<br/>Camera Follow / Framing"]
    T12 --> T13["P1-T13<br/>Player Facing / Aim Direction"]
    T13 --> T14["P1-T14<br/>Attack Input Buffer & State"]
    T14 --> T15["P1-T15<br/>Melee/Core Action Hitbox"]
    T15 --> T16["P1-T16<br/>Target Dummy Object"]
    T16 --> T17["P1-T17<br/>Damage Interface / Receiver"]
    T17 --> T18["P1-T18<br/>Basic Hit Feedback (Flash)"]
    T18 --> T19["P1-T19<br/>Simple Dash / Dodge Core"]
    T19 --> T20["P1-T20<br/>Phase 1 Critical Review Gate"]
```

### جدول گانت‌چارت فاز ۱

| نوار خطی | ID | میکروتسک | Prev | Depends On | Unlocks | SoD / DoD (خلاصه) | تخمین | اولویت | اسکیل | وضعیت |
|---|---|---|---|---|---|---|---|---|---|---|
| `█░░░░░░░░░░░░░░░░░░░` | `P1-T01` | ثبت کانسپت، تم و پیچ یک‌جمله‌ای `MonsterKnight` | `NONE` | `NONE` | `P1-T02` | **SoD:** ایده خام/تم جم • **DoD:** پیچ ۱ جمله‌ای + ۳ ستون طراحی تأیید شده | 10m | `Must` | `game-ideation-pitch` | `⬜ Pending` |
| `░█░░░░░░░░░░░░░░░░░░` | `P1-T02` | تعریف Core Verb، شرط برد و شرط باخت | `P1-T01` | `P1-T01` | `P1-T03` | **SoD:** پیچ تأیید شده • **DoD:** لیست Core Verb و Win/Lose کوتاه ثبت شده | 10m | `Must` | `game-ideation-pitch` | `⬜ Pending` |
| `░░█░░░░░░░░░░░░░░░░░` | `P1-T03` | ثبت جدول MoSCoW و Cut-Line فاز MVP | `P1-T02` | `P1-T02` | `P1-T04` | **SoD:** Core Loop روشن • **DoD:** ستون‌های Must/Should/Could/Won't و Time-box بسته شده | 10m | `Must` | `game-jam-planning` | `⬜ Pending` |
| `░░░█░░░░░░░░░░░░░░░░` | `P1-T04` | تأیید و بررسی نسخه موتور، پکیج‌ها و تنظیمات پایه پروژه | `P1-T03` | `P1-T03` | `P1-T05` | **SoD:** انتخاب موتور نهایی • **DoD:** پروژه بدون ارور باز و اجرا می‌شود | 10m | `Must` | `game-architecture-coding` | `⬜ Pending` |
| `░░░░█░░░░░░░░░░░░░░░` | `P1-T05` | ساخت ساختار پوشه‌ها و قرارداد نام‌گذاری | `P1-T04` | `P1-T04` | `P1-T06` | **SoD:** ریشه پروژه آماده • **DoD:** پوشه‌های Scripts/Data/Prefabs/Scenes/Art/Audio ساخته شده | 5m | `Must` | `game-architecture-coding` | `⬜ Pending` |
| `░░░░░█░░░░░░░░░░░░░░` | `P1-T06` | تعریف Input Map (Move, Attack, Dash, Pause, Restart) | `P1-T05` | `P1-T05` | `P1-T07` | **SoD:** کلیدهای کنترلی مشخص • **DoD:** اکشن‌ها بدون تداخل در سیستم ورودی ثبت شده | 10m | `Must` | `game-architecture-coding` | `⬜ Pending` |
| `░░░░░░█░░░░░░░░░░░░░` | `P1-T07` | ساخت صحنه `Sandbox_CoreLoop` | `P1-T06` | `P1-T05` | `P1-T08` | **SoD:** پوشه Scenes موجود • **DoD:** صحنه ذخیره و در لیست Build/Run ثبت شده | 5m | `Must` | `game-level-ui-design` | `⬜ Pending` |
| `░░░░░░░█░░░░░░░░░░░░` | `P1-T08` | ساخت زمین و دیوارهای Greybox برای تست فضا | `P1-T07` | `P1-T07` | `P1-T09` | **SoD:** صحنه خالی آماده • **DoD:** زمین و مرزها با Collider تست‌شده در صحنه هستند | 10m | `Must` | `game-level-ui-design` | `⬜ Pending` |
| `░░░░░░░░█░░░░░░░░░░░` | `P1-T09` | ساخت آبجکت/Prefab بازیکن با Visual ساده و Collider | `P1-T08` | `P1-T08` | `P1-T10` | **SoD:** Arena آماده • **DoD:** Prefab بازیکن روی زمین قرار دارد و از کف نمی‌افتد | 10m | `Must` | `game-architecture-coding` | `⬜ Pending` |
| `░░░░░░░░░█░░░░░░░░░░` | `P1-T10` | ساخت ساختار داده استت‌های بازیکن (`PlayerStats`) | `P1-T09` | `P1-T09` | `P1-T11` | **SoD:** بدون هاردکد کردن اعداد • **DoD:** سرعت، HP، دمیج و کول‌داون در فایل Data مجزا هستند | 10m | `Must` | `game-stats-balance` | `⬜ Pending` |
| `░░░░░░░░░░█░░░░░░░░░` | `P1-T11` | پیاده‌سازی حرکت پایه بازیکن با خواندن از `PlayerStats` | `P1-T10` | `P1-T06, P1-T09, P1-T10` | `P1-T12` | **SoD:** Input + Stats آماده • **DoD:** بازیکن نرم حرکت می‌کند و به دیوارها گیر نمی‌کند | 15m | `Must` | `game-architecture-coding` | `⬜ Pending` |
| `░░░░░░░░░░░█░░░░░░░░` | `P1-T12` | تنظیم دوربین (Follow / Bounds) روی بازیکن | `P1-T11` | `P1-T11` | `P1-T13` | **SoD:** بازیکن متحرک • **DoD:** دوربین بدون لرزش آزاردهنده بازیکن را دنبال می‌کند | 10m | `Must` | `game-level-ui-design` | `⬜ Pending` |
| `░░░░░░░░░░░░█░░░░░░░` | `P1-T13` | جهت‌گیری بازیکن (Aim/Facing) بر اساس حرکت یا موس | `P1-T12` | `P1-T11` | `P1-T14` | **SoD:** حرکت سالم • **DoD:** جهت نگاه/نشانگر بازیکن قابل تشخیص است | 10m | `Must` | `game-feel-juice` | `⬜ Pending` |
| `░░░░░░░░░░░░░█░░░░░░` | `P1-T14` | ماشین حالت ساده اکشن + Input Buffer حمله | `P1-T13` | `P1-T06, P1-T11` | `P1-T15` | **SoD:** State پایه مشخص • **DoD:** زدن حمله کمی قبل از اتمام کول‌داون ثبت می‌شود | 15m | `Must` | `game-architecture-coding` | `⬜ Pending` |
| `░░░░░░░░░░░░░░█░░░░░` | `P1-T15` | ساخت Hitbox حمله اصلی با تلگراف زمانی کوتاه | `P1-T14` | `P1-T13, P1-T14` | `P1-T16` | **SoD:** جهت‌گیری + حالت حمله • **DoD:** ناحیه ضربه فقط در فریم‌های فعال روشن می‌شود | 15m | `Must` | `game-architecture-coding` | `⬜ Pending` |
| `░░░░░░░░░░░░░░░█░░░░` | `P1-T16` | ساخت آبجکت تست `TrainingDummy` در صحنه | `P1-T15` | `P1-T08` | `P1-T17` | **SoD:** Arena موجود • **DoD:** دامی قابل تشخیص با Collider و لایه دشمن در صحنه است | 5m | `Must` | `game-level-ui-design` | `⬜ Pending` |
| `░░░░░░░░░░░░░░░░█░░░` | `P1-T17` | پیاده‌سازی اینترفیس/کامپوننت دریافت دمیج (`IDamageable`) | `P1-T16` | `P1-T15, P1-T16` | `P1-T18` | **SoD:** Hitbox و Dummy آماده • **DoD:** ضربه به دامی باعث کم شدن HP و لاگ/خروجی می‌شود | 15m | `Must` | `game-architecture-coding` | `⬜ Pending` |
| `░░░░░░░░░░░░░░░░░█░░` | `P1-T18` | افزودن بازخورد اولیه ضربه (Flash رنگ + Scale Punch) | `P1-T17` | `P1-T17` | `P1-T19` | **SoD:** رویداد OnHit متصل • **DoD:** هر ضربه با فلش بصری واضح دیده می‌شود | 10m | `Must` | `game-feel-juice` | `⬜ Pending` |
| `░░░░░░░░░░░░░░░░░░█░` | `P1-T19` | پیاده‌سازی Dash/Dodge پایه با کول‌داون از `PlayerStats` | `P1-T18` | `P1-T10, P1-T11` | `P1-T20` | **SoD:** حرکت و استت‌ها آماده • **DoD:** دش سرعت مشخص، کول‌داون و بازگشت ایمن دارد | 15m | `Should` | `game-feel-juice` | `⬜ Pending` |
| `░░░░░░░░░░░░░░░░░░░█` | `P1-T20` | گیت نقد انتقادی فاز ۱ (Core Loop Keep/Fix/Cut) | `P1-T19` | `P1-T01..P1-T19` | `P2-T01` | **SoD:** پروتوتایپ قابل بازی • **DoD:** لیست Keep/Fix/Cut ثبت و مجوز ورود به فاز ۲ صادر شده | 15m | `Must` | `game-critical-review` | `⬜ Pending` |

> **نکته:** تسک‌های `P1-T04` به بعد در لحظه رسیدن به `P1-T04` متناسب با موتور واقعی پروژه (Unity / Godot / Web) با مسیرهای دقیق ادیتور و فایل‌ها شخصی‌سازی می‌شوند.

---

## طرح کلی فازهای ۲ تا ۶ (بازشدنی در زمان ورود به هر فاز)

پس از اتمام `P1-T20` و ثبت تصمیم‌های `Keep / Fix / Cut`، فاز بعدی با همان قالب ۲۰ میکروتسکی (و نمودار وابستگی خطی) باز می‌شود:

| فاز | عنوان | هدف / خروجی مایلستون | اسکیل‌های اصلی | وضعیت |
|---|---|---|---|---|
| **Phase 2** | Combat & Enemy Core Loop | دشمن پایه (`EnemyStats` + AI + Telegraph + Attack)، سلامت بازیکن، مرگ/ری‌استارت تست، امتیاز یا موج | `game-architecture-coding`, `game-stats-balance` | `⬜ Locked (منتظر P1-T20)` |
| **Phase 3** | Complete Loop (Alpha) | منوی شروع، HUD حداقلی، شرط برد/باخت، Restart یک‌ثانیه‌ای، Scene Flow کامل | `game-level-ui-design`, `game-architecture-coding` | `⬜ Locked (منتظر Phase 2)` |
| **Phase 4** | Assets, Stats & Balance (Beta) | Style Bible، پالت رنگ، است‌های اصلی، SFX/موسیقی، `CREDITS.md`، جدول بالانس TTK/DPS | `game-assets-pipeline`, `game-stats-balance` | `⬜ Locked (منتظر Phase 3)` |
| **Phase 5** | Juice, Level Pacing & UI/UX | آموزش بدون متن، Signposting، Hitstop، لرزش صفحه، ذرات، پیسینگ مراحل/موج‌ها | `game-feel-juice`, `game-level-ui-design` | `⬜ Locked (منتظر Phase 4)` |
| **Phase 6** | Review, QA, Freeze & Submission | نقد نهایی، Feature Freeze، پلی‌تست کور (باگ P0–P3)، بیلد نهایی و آپلود زودهنگام | `game-critical-review`, `game-qa-playtest`, `game-jam-submission` | `⬜ Locked (منتظر Phase 5)` |

---

## تاریخچه تصمیمات و گیت‌های فاز (Phase Gate Log)

| تاریخ | گیت / تسک | تصمیم (Keep / Fix / Cut) | یادداشت |
|---|---|---|---|
| `2026-12-22` | راه‌اندازی ساختار گانت | `Keep` | قالب میکروتسک، فاز ۱ (۲۰ تسک) و قانون اجرای خطی ایجاد شدند. |
