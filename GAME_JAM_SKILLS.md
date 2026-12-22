# راهنمای اسکیل‌های گیم جم پروژه (Game Jam Skills Index)

تمام اسکیل‌های موردنیاز برای ساخت یک بازی کامل در گیم جم در پوشه `.agents/skills/` به صورت فایل‌های `SKILL.md` نصب شده‌اند و توسط Antigravity به صورت خودکار شناسایی می‌شوند.

## مسیر کامل ساخت بازی

```mermaid
flowchart LR
    A["1. ایده‌پردازی و پیچ<br/>game-ideation-pitch"] --> B["2. برنامه‌ریزی و اسکوپ<br/>game-jam-planning"]
    B --> C["3. کدنویسی و معماری<br/>game-architecture-coding"]
    B --> D["4. است‌های بصری و صوتی<br/>game-assets-pipeline"]
    B --> E["5. استت‌ها و بالانس<br/>game-stats-balance"]
    C --> F["6. حس بازی و جویس<br/>game-feel-juice"]
    D --> F
    E --> F
    F --> G["7. طراحی لول و UI/UX<br/>game-level-ui-design"]
    G --> H["8. تفکر انتقادی و نقد<br/>game-critical-review"]
    H -->|"Fix / Cut"| C
    H --> I["9. پلی‌تست و QA<br/>game-qa-playtest"]
    I --> J["10. بیلد و سابمیت<br/>game-jam-submission"]
```

## فهرست اسکیل‌های نصب‌شده

| # | نام اسکیل | فایل | کاربرد اصلی |
|---|---|---|---|
| 1 | ایده‌پردازی و پیچ | [SKILL.md](./.agents/skills/game-ideation-pitch/SKILL.md) | تبدیل تم جم به پیچ یک‌جمله‌ای، Core Verb، ستون‌های طراحی و Kill Criteria |
| 2 | برنامه‌ریزی و اسکوپ | [SKILL.md](./.agents/skills/game-jam-planning/SKILL.md) | زمان‌بندی، MVP، جدول MoSCoW، مایلستون‌ها و Cut-Line |
| 3 | کدنویسی و معماری | [SKILL.md](./.agents/skills/game-architecture-coding/SKILL.md) | معماری تمیز و سریع، State Machine، داده محور، Restart سالم |
| 4 | تولید است‌های بازی | [SKILL.md](./.agents/skills/game-assets-pipeline/SKILL.md) | Style Bible، پالت رنگ، اسپرایت/مدل سه‌بعدی، SFX/موسیقی، لایسنس و Credits |
| 5 | استت‌های بازی و بالانس | [SKILL.md](./.agents/skills/game-stats-balance/SKILL.md) | فرمول‌های TTK/DPS، جدول استت‌ها، منحنی سختی و اقتصاد |
| 6 | حس بازی و جویس | [SKILL.md](./.agents/skills/game-feel-juice/SKILL.md) | Input Buffer، Coyote Time، Hitstop، لرزش صفحه، تلگراف و افکت |
| 7 | طراحی لول و UI/UX | [SKILL.md](./.agents/skills/game-level-ui-design/SKILL.md) | آموزش بدون متن، پیسینگ، Signposting، HUD حداقلی و Retry یک‌ثانیه‌ای |
| 8 | تفکر انتقادی و نقد | [SKILL.md](./.agents/skills/game-critical-review/SKILL.md) | Pre-Mortem، نقد ۶ بعدی، کشف پیچیدگی کاذب و تصمیم Keep/Fix/Cut |
| 9 | پلی‌تست و QA | [SKILL.md](./.agents/skills/game-qa-playtest/SKILL.md) | پلی‌تست کور، اولویت‌بندی باگ (P0 تا P3)، Edge Caseها و دیباگ |
| 10 | بیلد و سابمیت جم | [SKILL.md](./.agents/skills/game-jam-submission/SKILL.md) | Feature Freeze، تست بیلد نهایی، پکیج صفحه itch.io و آپلود زودهنگام |

## نکته مهم درباره «استت‌های بازی»

چون عبارت «استت» ممکن است هم به **Assets (گرافیک، مدل، صدا)** و هم به **Stats (آمار، جان، دمیج، بالانس)** اشاره داشته باشد، هر دو به صورت مجزا و کامل اضافه شده‌اند:
- برای گرافیک، انیمیشن، مدل سه‌بعدی و صدا: `game-assets-pipeline`
- برای اعداد، HP، دمیج، کول‌داون، منحنی سختی و اکونومی: `game-stats-balance`

## نحوه استفاده در چت

کافی است فارسی یا انگلیسی بگویید چه می‌خواهید؛ اسکیل مربوطه خودش فعال می‌شود. مثلاً:
- «با تم جم سه تا ایده و پیچ بساز» ← `game-ideation-pitch`
- «برای ۴۸ ساعت پلن MVP و MoSCoW بنویس» ← `game-jam-planning`
- «این طرح/کد رو با تفکر انتقادی نقد کن» ← `game-critical-review`
- «جدول استت و بالانس دشمن‌ها و باس رو بساز» ← `game-stats-balance`
- «لیست است‌های MVP و پالت رنگ رو ببند» ← `game-assets-pipeline`
- «قبل از سابمیت چک‌لیست بیلد و صفحه itch.io رو اجرا کن» ← `game-jam-submission`
