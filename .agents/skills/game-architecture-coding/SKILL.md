---
name: game-architecture-coding
description: >-
  Guides clean, modular, jam-speed gameplay coding and architecture (decoupled systems, state machines,
  data-driven tuning, input handling, object pooling, and Unity/Godot/Web-ready patterns).
  Use when implementing game mechanics, refactoring scripts, fixing structural bugs, or writing gameplay code
  (کدنویسی بازی، معماری کد، پیاده‌سازی مکانیک، اسکریپت، دیباگ).
---

# کدنویسی و معماری بازی (Game Architecture & Coding)

هدف این اسکیل نوشتن کدی است که **در سرعت گیم جم سریع ساخته شود** ولی بعد از ۶ ساعت به کلاف سردرگم و پر از باگ تبدیل نشود.

## اصول کلیدی

- **Data-Driven Tuning:** مقادیر استت‌ها (سرعت، دمیج، کول‌داون، HP، زمان I-frame) را داخل منطق هاردکد نکنید؛ در config/data/ScriptableObject/JSON قرار دهید.
- **State Machine صریح:** برای Game Flow (`Boot`, `Title`, `Playing`, `Paused`, `GameOver`, `Victory`) و AI/بازیکن (`Idle`, `Move`, `Attack`, `Hurt`, `Dead`) از state صریح استفاده کنید، نه ترکیبی از ۱۰ بولین متناقض.
- **جداسازی Logic از View/UI:** منطق بازی از انیمیشن، صدا و UI از طریق Event/Signal/Callback جدا بماند.
- **Restart تمیز:** تمام متغیرهای استاتیک، تایمرها، لیست دشمن‌ها، score، timeScale و audio هنگام Retry باید کامل ریست شوند.
- **ساختار یکنواخت و ساده:** فقط برای نیاز واقعی انتزاع بسازید؛ از over-engineering و فریمورک‌سازی غیرضروری در جم دوری کنید.

## مراحل پیاده‌سازی یک فیچر

1. **تعریف قرارداد (Contract)**
   - ورودی‌ها (Input / Trigger) چیست؟
   - خروجی و تغییر State چیست؟
   - چه رویدادهایی (Events) برای SFX / VFX / UI منتشر می‌شود؟
   - چه Edge Caseهایی باید مدیریت شود؟ (مثلاً: مرگ حین Attack، Pause حین Cooldown، دبل-تپ Input.)

2. **پیاده‌سازی حداقلی و تست‌پذیر**
   - ابتدا منطق ساده و صحیح را بنویسید.
   - فیزیک/حرکت را در update مناسب (`FixedUpdate` / fixed timestep) و با `deltaTime` فریم‌ریت-ایندیپندنت بنویسید.
   - برای آبجکت‌های پرتکرار (تیر، ذره، دشمن) در صورت نیاز Object Pooling یا Cleanup قطعی بگذارید.
   - خطاهای مرزی (null ref، تقسیم بر صفر، خارج شدن از مرز صحنه) را کنترل کنید.

3. **یکپارچه‌سازی با پروژه**
   - از الگوهای موجود پروژه پیروی کنید (اگر Unity است، از اسکیل‌های نصب‌شده `using-unity` کمک بگیرید).
   - فایل‌ها را با نام‌گذاری منظم دسته‌بندی کنید: `Core/`, `Gameplay/`, `Entities/`, `UI/`, `Audio/`, `Data/`.
   - اگر کد در گیم جم سریع نوشته شده، حداقل یک کامنت کوتاه برای TODO یا محدودیت شناخته‌شده بگذارید.

4. **تأیید و Smoke Test**
   - بیلد/کامپایل بدون خطای جدید.
   - تست دستی: ورود به حالت → استفاده از مکانیک → برخورد با Edge Case → Pause/Resume → Death/Win → Restart.
   - چک کردن کنسول برای نبود Warning/Error تکراری در هر فریم.

## چک‌لیست تأیید

- [ ] هیچ عدد جادویی کلیدی داخل متدهای منطق هاردکد نشده است.
- [ ] منطق به فریم‌ریت وابسته نیست (`deltaTime` / fixed step رعایت شده).
- [ ] هنگام Restart هیچ وضعیت کهنه‌ای (static, listener, timer, timeScale=0) باقی نمی‌ماند.
- [ ] Eventها/Listenerها هنگام Destroy/Unload پاکسازی (unsubscribe) می‌شوند.
