# قالب استاندارد میکروتسک (Micro-Task Template)

این فایل قرارداد استاندارد برای تعریف، توضیح، پیاده‌سازی و تأیید **هر میکروتسک** در پروژه `MonsterKnight` است.
همراه با سند طراحی [GDD.md](./GDD.md)، گانت‌چارت دوتیمی در [PLAN_GANTT.md](./PLAN_GANTT.md) و قانون اجباری در [AGENTS.md](../AGENTS.md) استفاده می‌شود.

---

## قوانین طلایی استفاده از این قالب

1. **فقط یک تسک فعال برای هر نفر:** در هر لحظه برای هر مالک (`امیرمهدی` / `کامران`) دقیقاً یک تسک فعال در `PLAN_GANTT.md` وجود دارد (`CURRENT_TASK_AMIRMAHDI` و `CURRENT_TASK_KAMRAN`).
2. **اتمیک بودن:** هر تسک یک خروجی مشخص و قابل تست است (معمولاً ۵ تا ۲۰ دقیقه؛ حداکثر یک اسکریپت، یک فایل داده، یک Prefab یا یک تنظیم ادیتور). اگر تسکی بزرگ‌تر شد، قبل از کدنویسی به زیرتسک‌ها (مثل `AM-P1-T05a`, `AM-P1-T05b`) شکسته می‌شود.
3. **چک وابستگی:** هیچ تسکی شروع نمی‌شود مگر اینکه `Prev` و تمام `Depends On`های آن `✅ Done` (یا با تأیید صریح تیم `⏭️ Skipped`) باشند.
4. **جداسازی پوشه/فایل بین ۲ نفر (جلوگیری از Merge Conflict در Unity):** هر کارت باید مشخص کند متعلق به کدام مالک است و در کدام پوشه/صحنه کار می‌کند.
5. **دو دروازه تأیید (Two Gates):**
   - **Pre-Gate (تأیید شروع):** قبل از نوشتن یا تغییر فایل‌های بازی، کارت تسک + روش پیاده‌سازی + مراحل ادیتور توضیح داده می‌شود و منتظر تأیید می‌مانیم.
   - **Post-Gate (تأیید DoD):** بعد از پیاده‌سازی و توضیح کامل کد و مراحل تست، منتظر تأیید `DoD` می‌مانیم تا وضعیت تسک در `PLAN_GANTT.md` به `✅ Done` تغییر کند و تسک بعدی همان نفر باز شود.

---

## قالب خام (Copy-Paste)

```markdown
### [{ID}] {عنوان کوتاه و دقیق میکروتسک}

| فیلد | مقدار |
|---|---|
| **ID** | `AM-P1-TXX` یا `KM-P1-TXX` یا `SYNC-PX` |
| **مالک (Owner)** | `امیرمهدی (Track A)` / `کامران (Track B)` / `مشترک (SYNC)` |
| **پوشه/صحنه مجاز** | `Assets/_Project/...` *(برای جلوگیری از Merge Conflict)* |
| **فاز** | `Phase 1 — Foundation & Core Greybox` |
| **اولویت (MoSCoW)** | `Must` / `Should` / `Could` / `Won't` |
| **اسکیل مرتبط** | `{skill-name from GAME_JAM_SKILLS.md}` |
| **وضعیت** | `⬜ Pending` / `🟡 Waiting Approval` / `🔵 In Progress` / `✅ Done` / `⏭️ Skipped` |
| **تخمین زمان** | `5–15 min` |
| **تسک قبلی (Prev)** | `NONE` یا `AM-P1-T{Order-1}` |
| **وابسته به (Depends On)** | `NONE` یا `AM-P1-TXX, KM-P1-TYY` |
| **بازکننده (Unlocks)** | `AM-P1-T{Order+1}` |
| **Fallback / Cut-Line** | جایگزین ساده‌تر در صورت عقب افتادن از برنامه |

#### SoD (Scope & Entry Definition — پیش‌شرط شروع و دامنه تحویل)
- **داخل دامنه (In Scope):** دقیقاً چه خروجی کوچکی ساخته می‌شود.
- **خارج از دامنه (Out of Scope):** چه چیزهایی عمداً در این تسک انجام **نمی‌شود**.
- **پیش‌شرط ورود (Entry Criteria):** چه تسک‌ها، فایل‌ها یا تصمیماتی باید قبل از شروع آماده باشند.

#### DoD (Definition of Done — معیار اتمام)
- [ ] معیار قابل اندازه‌گیری ۱
- [ ] معیار قابل اندازه‌گیری ۲
- [ ] بدون خطای کامپایل / کنسول Unity و قابل تست در کمتر از ۳۰ ثانیه

#### Acceptance Criteria (AC — معیار پذیرش رفتاری از دید بازیکن/تستر)
- **Given** (شرایط شروع) → **When** (عمل بازیکن/سیستم) → **Then** (خروجی قطعی و قابل مشاهده)

#### نحوه پیاده‌سازی فنی (Implementation Plan)
1. ...
2. ...

#### راهنمای انجام در Unity 6 (In-Game / Editor Steps)
1. مسیر دقیق در ادیتور (Scene / Hierarchy / Inspector / Prefab / Project Settings)
2. مقادیر دقیق کامپوننت‌ها، لایه‌ها و ارجاع‌ها

#### کدها و فایل‌های درگیر (Files & Code)
- `[NEW]` / `[MODIFY]` `مسیر/فایل`
- *(کد کامل + توضیح خط‌به‌خط فقط پس از تأیید Pre-Gate ارائه و اعمال می‌شود.)*

#### تست و تأیید (Verification Check)
- گام‌های سریع ۱۰ تا ۳۰ ثانیه‌ای برای اثبات اینکه `DoD` برآورده شده است.

#### دروازه تأیید (Approval Gate)
- **Pre-Gate (شروع):** منتظر پیام «تأیید / شروع» قبل از اعمال تغییرات.
- **Post-Gate (اتمام):** منتظر پیام «تأیید DoD / بعدی» قبل از ثبت `✅ Done` و باز کردن تسک بعدی.
```

---

## نمونه تکمیل‌شده (Example Card)

### [KM-P1-T06] ساخت ساختار داده کارت آپگرید (`UpgradeCardData`)

| فیلد | مقدار |
|---|---|
| **ID** | `KM-P1-T06` |
| **مالک (Owner)** | `کامران (Track B)` |
| **پوشه/صحنه مجاز** | `Assets/_Project/Scripts/Upgrades/` و `Assets/_Project/Data/Upgrades/` |
| **فاز** | `Phase 1 — Foundation & Core Greybox` |
| **اولویت (MoSCoW)** | `Must` |
| **اسکیل مرتبط** | `game-stats-balance` |
| **وضعیت** | `⬜ Pending` |
| **تخمین زمان** | `10–15 min` |
| **تسک قبلی (Prev)** | `KM-P1-T05` |
| **وابسته به (Depends On)** | `KM-P1-T01` |
| **بازکننده (Unlocks)** | `KM-P1-T07` |
| **Fallback / Cut-Line** | یک ScriptableObject ساده با enum نوع آپگرید و مقدار عددی + فیلد اختیاری بونوس قوطی انرژی |

#### SoD (Scope & Entry Definition)
- **داخل دامنه:** تعریف `ScriptableObject` برای کارت‌های انتخابی بعد از هر ویو (`AttackSpeed`, `AttackDamage`, `MoveSpeed`, `MaxHealth`, `SpecialAbility`) به‌همراه آیکون/رنگ قوطی انرژی مانستر هم‌خوان با آن استت (مثلاً قرمز = Health).
- **خارج از دامنه:** ساخت UI سه‌کارت و منطق اعمال شدن روی بازیکن (در تسک‌های بعدی انجام می‌شود).
- **پیش‌شرط ورود:** `KM-P1-T05` (`✅ Done`).

#### DoD (Definition of Done)
- [ ] کلاس `UpgradeCardData` بدون ارور کامپایل می‌شود و از منوی `Create -> MonsterKnight -> Upgrade Card` قابل ساخت است.
- [ ] حداقل ۵ کارت نمونه (۴ استت + ۱ اسلات رزرو ابیلیتی) در `Assets/_Project/Data/Upgrades/` ساخته شده‌اند.

#### نحوه پیاده‌سازی فنی (Implementation Plan)
1. ساخت enum `UpgradeStatType` و `EnergyCanBonusType` در `Assets/_Project/Scripts/Upgrades/`.
2. ساخت کلاس `UpgradeCardData : ScriptableObject` با فیلدهای عنوان، توضیح کوتاه، مقدار ارتقاء، آیکون کارت، آیکون قوطی انرژی مانستر و بونوس پس از ویو.

#### راهنمای انجام در Unity 6 (In-Game / Editor Steps)
1. راست‌کلیک در `Assets/_Project/Data/Upgrades/` → `Create → MonsterKnight → Upgrade Card`.
2. ساخت ۵ فایل نمونه و وارد کردن مقادیر اولیه امن برای تست.

#### کدها و فایل‌های درگیر (Files & Code)
- `[NEW]` `Assets/_Project/Scripts/Upgrades/UpgradeCardData.cs` *(بعد از تأیید Pre-Gate نوشته می‌شود.)*

#### تست و تأیید (Verification Check)
- باز کردن هر ۵ فایل در Inspector و تأیید اینکه فیلدها بدون خطای کنسول قابل ویرایش هستند.

---

## راهنمای وضعیت‌ها (Status Legend)

| نماد | معنی |
|---|---|
| `⬜ Pending` | هنوز نوبت این تسک نرسیده است (در صف). |
| `🟡 Waiting Approval` | کارت تسک ارائه شده؛ منتظر **Pre-Gate** یا **Post-Gate**. |
| `🔵 In Progress` | Pre-Gate تأیید شده و پیاده‌سازی در حال انجام است. |
| `✅ Done` | DoD تأیید شده و تسک بعدی باز شده است. |
| `⏭️ Skipped` | با تصمیم صریح تیم رد یا به فاز بعد منتقل شده است. |
