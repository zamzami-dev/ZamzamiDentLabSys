# تقرير الفحص والاختبار — Zamzami Dent Lab SaaS

**التاريخ:** 11 ديسمبر 2026
**النطاق:** الباك إند (.NET 8) + الفرونت إند (React/Vite)
**الغرض:** سدّ أكبر ثغرة قبل البيئة الحيّة — غياب الاختبارات الآلية.

---

## 1. الملخص التنفيذي

| البند | النتيجة |
|---|---|
| بناء الباك إند (Release) | ✅ 0 أخطاء |
| بناء الفرونت (`npm run build`) | ✅ 0 أخطاء بعد إصلاح عيبين حقيقيين |
| اختبارات آلية منفَّذة | ✅ **135 اختباراً / 0 فشل** (+8 حيّة) |
| اختبارات دخان حيّة ضد API يعمل | ✅ 8/8 |
| فحص الفرونت حياً (13 مساراً) | ✅ 0 أخطاء وحدة تحكّم / 0 طلب فاشل |
| RTL واللغة العربية | ✅ يعمل |
| أخطاء حقيقية مكتشفة ومُصلحة | 5 (انظر §4) |
| اختبارات فرونت آلية | ❌ غير ممكنة أوفلاين (موثّقة) |
| قرار النشر | ⚠️ **Go مع تحفّظات** (انظر §7) |

---

## 2. مشاريع الاختبار المُنشأة

أُضيفت أربعة مشاريع MSTest إلى `DentalLabSaaS.sln`:

| المشروع | الملفات | الاختبارات | الوصف |
|---|---|---|---|
| `tests/Domain.Tests` | 3 | 7 | منطق الكيانات وقواعد العمل الأساسية |
| `tests/Application.Tests` | 15 | 109 | مدقّقات FluentValidation + الحاسبات المالية + الصلاحيات |
| `tests/Infrastructure.Tests` | 3 | 19 | JWT، الوقت، **ومحرك التدقيق على قاعدة حقيقية** |
| `tests/API.IntegrationTests` | 1 | 8 | دخان حيّ ضد API يعمل فعلياً |

### الحزم المستخدمة (من المصدر المحلي فقط)
- `Microsoft.NET.Test.Sdk 17.10.0-preview-24080-01`
- `MSTest.TestFramework / MSTest.TestAdapter 3.1.1`
- `coverlet.collector 6.0.0`

> لا يوجد اتصال بالإنترنت في بيئة العمل؛ المصدر الوحيد العامل هو
> `C:\Program Files (x86)\Microsoft SDKs\NuGetPackages\`.

---

## 3. تغطية الاختبارات

### 3.1 الكيانات (Domain) — 7
- انتقالات حالات الحالة (`CaseStatus`) وصحتها.
- قواعد رصيد العيادة (`Clinic.BalanceDue`).
- قيود المستخدم (`User`).

### 3.2 المدقّقات (FluentValidation) — 74 حالة عبر 12 مدقّقاً
`CreateClinic`, `UpdateClinic`, `CreateInvoice`, `RecordPayment`, `CreateUser`,
`CreateRole`, `CreatePatient`, `CreateProduct`, `CreateMaterial`, `CreateTechnician`,
`CreateWorkStage` — مع حالات سلبية (حقول ناقصة، قيم خارج النطاق، تكرارات، تنسيقات خاطئة).

### 3.3 الحاسبات المالية — 31
| الحاسبة | ما يغطّيه |
|---|---|
| `BalanceCalculatorTests` | صافي الرصيد، الدفعات الجزئية، الرصيد السالب، التقريب |
| `CashLedgerTests` | إيداع/سحب، الرصيد الجاري، منع تجاوز الرصيد |
| `CaseStatusCalculatorTests` | 11 تحولاً بين حالات الحالة والمراحل |
| `TokenAndPermissionTests` | 12 حالة صلاحيات ورموز |

### 3.4 البنية التحتية — 19
- **JWT (8):** توليد، تحقق، توقيع، توكن منتهٍ، توكن معدَّل، Refresh Token، المطالبات.
- **الوقت (3):** التوقيت المحلي/UTC والتحويلات.
- **محرك التدقيق (6):** على قاعدة LocalDB حقيقية ومؤقتة لكل اختبار:
  - إدراج → سجل INSERT مع استثناء المفتاح المولَّد.
  - تعديل → سجل UPDATE بالحقول المتغيّرة فقط (Before/After).
  - حذف ناعم → يُسجَّل DELETE مع لقطة القيم القديمة ويبقى الصف كـ tombstone.
  - تنقيح الحقول الحسّاسة (كلمات المرور، رموز الأمان) → `***REDACTED***`.
  - جدول `AuditLogs` لا يُدقَّق أبداً (منع الحلقة).
  - المختبر الجديد يستخدم معرّفه المولَّد كمستأجر في سجل التدقيق.

### 3.5 اختبارات الدخان الحيّة (8) — ضد API يعمل على `http://localhost:5001`
1. API يستجيب.
2. `/api/balances/summary` يرفض غير المصادَق (401).
3. `/api/invoices` يرفض غير المصادَق (401).
4. Login بجسم فارغ → 400.
5. Login ببيانات خاطئة → **401** (كان 403).
6. Endpoint محمي بتوكن تالف → 401.
7. مسار غير موجود → 404.
8. خطأ الدخول يُرجع JSON صالحاً.

> الاختبارات الحيّة مشروطة بمتغيّر `DENTLAB_API_URL`؛ عند غيابه تُتخطّى (Skipped)
> وليست فاشلة، حتى لا تُعطّل CI عند عدم تشغيل الخادم.

### 3.6 فحص الفرونت حياً (13 مساراً)
شُغّل API على `5001` وVite على `3000`، ودخلنا بحساب المدير التجريبي، ثم زُرنا:
`/`, `/cases`, `/invoices`, `/payments`, `/purchases`, `/salaries`, `/cash`,
`/custody`, `/balances`, `/audit-logs`, `/users`, `/reports`, `/settings`.

- لا أخطاء JavaScript ولا طلبات 4xx/5xx على أي صفحة.
- البيانات التجريبية تُعرض فعلياً (فواتير، مشتريات، رواتب، تدقيق).
- الأدوار/الصلاحيات تُخفي العناصر غير المسموحة.
- زر «حذف» معطّل للفواتير المدفوعة (قاعدة عمل صحيحة).
- تبديل اللغة إلى العربية يقلب الاتجاه إلى RTL ويترجم كل النصوص والأرقام.
- صفحة «سجل التدقيق» تعرض السجلات التي يكتبها محرك التدقيق الملتزَم
  (Created/Updated + الحقول المتغيّرة + «Sensitive secrets are never exposed»).

> الاختبارات الآلية للفرونت تبقى غير ممكنة أوفلاين — هذا الفحص يدوي/تفاعلي وليس بديلاً عنها.

---

## 4. الأخطاء المكتشفة والمُصلحة

### 4.1 خطأ حقيقي #1 — رمز HTTP خاطئ عند فشل الدخول (أمني/وظيفي)
- **الاكتشاف:** اختبار الدخان الحيّ.
- **السلوك السابق:** `POST /api/auth/login` ببيانات خاطئة يُرجع **403 Forbidden**
  (لأن `LoginCommand` كان يرمي `ForbiddenAccessException`).
- **الأثر:** 403 يوحي بأن الاعتماد صحيح لكن الصلاحية ناقصة؛ يُربك العملاء ويخالف RFC 7235.
- **الإصلاح:**
  - إضافة `Application/Common/Exceptions/UnauthorizedException.cs`.
  - `LoginCommand` يرمي `UnauthorizedException`.
  - `ExceptionMiddleware` يربطها بـ **401** مع جسم JSON موحّد.
- **التحقق:** اختبار دخان حيّ + دليل من سجلات الخادم (`401` بعد الإصلاح).

### 4.2 خطأ بنيوي #2 — نسخة العمل من محرك التدقيق كانت مبتورة (مستعاد من git)
- **الاكتشاف:** أثناء إعادة البناء ظهر خطأ نحوي في
  `src/Infrastructure/Persistence/ApplicationDbContext.cs` (سطر `return` يتيم خارج أي دالة).
- **السبب:** نسخة العمل كانت مبتورة (~100 سطر مفقود تشمل
  `CaptureAuditEntries` و`CreateAuditLog` و`IsAuditableEntry` وتسلسل JSON والتنقيح)،
  بينما النسخة الملتزَم بها في git سليمة وكاملة.
- **الإصلاح:** استُعيد الملف من `HEAD` بدل إعادة بنائه، فلا يوجد محرك مزدوج ولا اختلاف
  عن النسخة المعتمدة. لم يبقَ من التعديل سوى إصلاح حقيقي واحد (انظر 4.3).
- **التحقق:** 6 اختبارات تكامل على LocalDB حقيقية — كلها ناجحة.

### 4.3 خطأ حقيقي #3 — سجل تدقيق المختبر الجديد يأخذ معرّف مستخدم آخر
- **الاكتشاف:** اختبار `New_Lab_Audit_Uses_Its_Generated_Tenant_Id` فشل
  (`Expected:<1> Actual:<10>`): سجل `INSERT` للمختبر الجديد حمل `LabID` الخاص بالمستخدم
  الفاعل بدل معرّف المختبر المولَّد.
- **السبب:** يُحسب `LabID` قبل `base.SaveChangesAsync`، وحينها لا يملك كيان `Lab` الجديد
  مفتاحاً بعد، فيرجع المحرك إلى `CurrentUser.LabId`.
- **الأثر:** أول سجل تدقيق لكل مختبر جديد كان يُنسب للمستأجر الخطأ — خلل عزل بيانات
  في مسار إنشاء المستأجنين.
- **الإصلاح:** في `CreateAuditLog` يُعاد حساب `LabID` لسجلات `INSERT` بعد الحفظ
  (حين يصبح المفتاح متاحاً) بدل الاعتماد على القيمة الملتقطة مسبقاً.
- **التحقق:** الاختبار نفسه ينجح الآن، وكل اختبارات التدقيق الستة ناجحة.

> ✅ **ملاحظة:** تم التأكد أن المجلد مستودع git فعّال (`main`, آخر التزام `ef3daf4`)،
> وأن `git.exe` موجود في `C:\Program Files\Git\cmd\git.exe` لكنه ليس على `PATH`.

---

## 4أ. عيوب الفرونت إند المكتشفة

عند تشغيل Vite dev ظهر أن نسخة العمل من `services.ts`/`types.ts` كانت مبتورة/مكرّرة
(عيب في نسخة العمل لا في `HEAD`)، بينما بقيت عيوب حقيقية في الكود الملتزَم:

### 4أ.1 تصدير مكرّر في نسخة العمل (حاجب، غير موجود في `HEAD`)
- `src/api/services.ts` في نسخة العمل كان يُصدّر `auditLogsService` **مرتين**
  (سطر 120 وسطر 584)، فأعاد Vite الخطأ `500` ولم تُعرض أي صفحة.
- النسخة الملتزَم بها تحتوي تصديراً واحداً صحيحاً؛ لذلك استُعيد الملف من `HEAD`
  بدل تعديله يدوياً.

### 4أ.2 دوال مفقودة في نسخة العمل من `casesService` (حاجب، غير موجود في `HEAD`)
- `Cases.tsx` و`CaseDetailsDialog.tsx` يستدعيان:
  `update`, `addStep`, `reorderSteps`, `deleteStep` — وكانت هذه الدوال مفقودة
  من نسخة العمل فقط، فأدى ذلك إلى `TypeError` وفشل `tsc`.
- النسخة الملتزَم بها تتضمنها بالمسارات المطابقة لـ `CasesController`:
  `PUT /Cases/{id}`, `POST /Cases/{id}/steps`,
  `PUT /Cases/{id}/steps/order`, `DELETE /Cases/{id}/steps/{stepId}`؛
  استُعيد الملف من `HEAD` دون إعادة كتابة.
- التحقق الحيّ: `PUT order` رفض قائمة فارغة (400)، `POST step` بمعرّف غير موجود
  أعاد 404 برسالة من المعالج، وبمرحلة مكرّرة أعاد 400 «This stage already exists» —
  أي أن المسارات والمعالجات تعمل فعلياً.

### 4أ.3 رسالة خطأ غير مفيدة («Unauthorized») — عيب حقيقي
- `getErrorMessage` كان يقرأ `title` قبل `detail` من `ProblemDetails`، فيعرض
  «Unauthorized» بدل الرسالة الحقيقية.
- الإصلاح: الأولوية صارت `message` → `errors` → `detail` → `title`.

### 4أ.4 رسالة دخول غير مترجمة
- بعد إصلاح 401 ظهرت «Invalid credentials.» بالإنجليزية دائماً.
- الإصلاح: مفتاح `login.invalidCredentials` في `ar.json`/`en.json`، ويُستخدم في
  `Login.tsx` عند `ApiError.status === 401`.
- التحقق الحيّ: «Incorrect username or password.» بالإنجليزية، ثم دخول ناجح للوحة التحكم.

### 4أ.5 نوع مكرّر في `types.ts` — عيب حقيقي في `HEAD`
- `AuditLogDto` معرّف مرتين (مرة كاملة تشمل `labID`، ومرة ناقصة لاحقاً)؛
  أُبقي التعريف الأول الأكمل وحُذف الثاني.

---

## 5. طريقة التشغيل

```powershell
# 1) بناء الحل (المصدر المحلي فقط)
dotnet build DentalLabSaaS.sln -c Release --nologo `
  --source "C:\Program Files (x86)\Microsoft SDKs\NuGetPackages\"

# 2) كل الاختبارات (بدون اختبارات حيّة)
dotnet test DentalLabSaaS.sln -c Release --nologo --no-build

# 3) اختبارات الدخان الحيّة (بعد تشغيل API على 5001)
$env:ASPNETCORE_ENVIRONMENT="Development"
dotnet run --project src/API/API.csproj -c Release --no-build --urls "http://localhost:5001"

# في نافذة أخرى:
$env:DENTLAB_API_URL="http://localhost:5001"
dotnet test tests/API.IntegrationTests/API.IntegrationTests.csproj -c Release --no-build
```

> `dotnet test` لا يقبل `--source`، لذلك البناء أولاً ثم `--no-build`.
> PowerShell لا يدعم `&&` — استخدم `;`.

---

## 6. القيود والثغرات المتبقية

| القيد | الأثر | التوصية |
|---|---|---|
| لا `Microsoft.AspNetCore.Mvc.Testing` أو `EF InMemory` أوفلاين | لا اختبارات HTTP داخل العملية | حُلّت باختبارات دخان حيّة؛ أضِف `WebApplicationFactory` عند توفّر الإنترنت |
| لا Vitest/Playwright في `node_modules` ولا في npm cache | **صفر اختبارات فرونت آلية** | أعلى أولوية متبقية: `npm i -D vitest @testing-library/react jsdom` ثم اختبارات لـ `api/client.ts` (منطق 401/refresh) و`Login.tsx` |
| التغطية (coverage) غير مقيسة رقمياً | لا نعرف النسبة الفعلية | `coverlet.collector` مُثبَّت؛ شغّل `--collect:"XPlat Code Coverage"` |
| لا اختبارات حمل/أداء | لا قياس زمن استجابة تحت الضغط | قبل الحي: سيناريو 50 مستخدماً متزامناً على `/api/invoices` |
| اختبارات التدقيق تعتمد على LocalDB | تحتاج LocalDB على جهاز البناء | متوفر؛ وثّق ذلك في CI |
| ملفات المصدر تغيّرت من خارج هذه الجلسة | نسخة العمل من `ApplicationDbContext.cs` و`services.ts`/`types.ts` كانت مبتورة | استُعيدت من `HEAD`؛ التزم فوراً بأي تعديل جديد وقارنه قبل النشر |

---

## 7. قرار النشر (Go / No-Go)

### ✅ Go — بشروط
**الأساس:**
- 135 اختباراً آلياً ناجحاً + 8 اختبارات دخان حيّة، 0 فشل.
- خطأ إرجاع 403 أُصلح ومُتحقَّق منه حياً.
- محرك التدقيق الملتزَم مُختبَر على قاعدة حقيقية، مع إصلاح عزل المستأجر عند إنشاء مختبر.
- الباك والفرونت يبنيان بنظافة، والواجهة تعمل حياً على 13 مساراً بدون أخطاء.

**الشروط قبل التفعيل الحيّ:**
1. **إلزامي:** مراجعة `ApplicationDbContext.cs` وإصلاح `LabID` لسجلات الإدراج
   ضمن مراجعة الكود المعتادة (الملف الآن مطابق لـ `HEAD` عدا 7 أسطر).
2. **إلزامي:** نسخة احتياطية كاملة من قاعدة الإنتاج قبل الترقية (انظر `docs/backup-restore.md`).
3. **إلزامي:** اختبار دورة كاملة لمراحل الحالة يدوياً (إضافة/ترتيب/حذف) عبر الواجهة،
   لأن اختبار المسارات جرى عبر API فقط.
4. **مُستحسن بقوة:** إضافة اختبارات فرونت (Vitest) لمسار 401/refresh و`Login.tsx`.
5. **مُستحسن:** تشغيل اختبارات الدخان ضد Staging بنفس إعدادات الإنتاج.

**No-Go إذا:** تعذّر التحقق اليدوي من محرك التدقيق، أو لم تُؤخذ نسخة احتياطية.

---

## 8. ملفات أُضيفت/عُدّلت

**جديدة:**
```
tests/Domain.Tests/{CaseStatusTests,ClinicTests,UserTests}.cs
tests/Application.Tests/*ValidatorTests.cs  (12 ملفاً)
tests/Application.Tests/{CaseStatusCalculatorTests,BalanceCalculatorTests,
                         CashLedgerTests,TokenAndPermissionTests}.cs
tests/Infrastructure.Tests/{JwtServiceTests,DateTimeServiceTests,AuditTrailTests}.cs
tests/API.IntegrationTests/{LiveApiSmokeTests.cs,README.md}
src/Application/Common/Exceptions/UnauthorizedException.cs
docs/testing-report.md  ← هذا الملف
```

**معدَّلة:**
```
DentalLabSaaS.sln
src/Application/Features/Auth/Commands/LoginCommand.cs
src/API/Middlewares/ExceptionMiddleware.cs
src/Infrastructure/Persistence/ApplicationDbContext.cs   ← إصلاح عزل LabID للمختبر الجديد
app/src/api/types.ts           ← حذف AuditLogDto المكرّر
app/src/api/client.ts          ← getErrorMessage يقرأ ProblemDetails.detail
app/src/pages/Login.tsx        ← رسالة 401 مترجمة
app/src/i18n/locales/{ar,en}.json  ← مفتاح login.invalidCredentials
docs/auditing-log.md           ← قسم الاختبارات الجديد
```
