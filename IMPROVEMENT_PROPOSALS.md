# مقترحات التحسين — Zamzami Dent Lab System

**تاريخ الإعداد:** 2026-12-07
**مرجع الخطة:** `.opencode/plan/dental-lab-missing-modules-plan.md`
**مرجع الفحص:** `PLAN_AUDIT_REPORT.md`

> هذه الوثيقة **مقترحات تصميم وتنفيذ**، وليست تغييرات مطبّقة. الهدف ترتيب الأولويات وتقديم تفاصيل كافية للتنفيذ المباشر.

---

## 1) ملخص الأولويات

| الأولوية | البند | الأثر | الجهد التقديري |
|---|---|---|---|
| P0 | النسخ الاحتياطي والاستعادة | حماية البيانات من الفقدان | 2–3 أيام |
| P0 | الإشعارات (API + واجهة + تفضيلات) | متابعة العمليات اليومية | 4–6 أيام |
| P1 | Refresh Tokens كاملة | أمان الجلسات وتجربة الاستخدام | 1–2 يوم |
| P1 | اختبارات آلية + CI | منع الانكسارات مستقبلاً | 4–6 أيام |
| P1 | ترقية AutoMapper / معالجة NU1903 | إغلاق ثغرة معروفة | 0.5 يوم |
| P2 | تقسيم حزمة الفرونت | سرعة التحميل | 1 يوم |
| P2 | فلترة المختبر العامة + تدقيق أمني | تقليل الاعتماد على التحقق اليدوي | 2–3 أيام |
| P2 | سجل تدقيق (Audit Log) | المساءلة والامتثال | 2–3 أيام |
| P3 | تنظيف المجلدات الميتة والتحذيرات | صيانة | 0.5 يوم |

---

## 2) الإشعارات (P0)

### 2.1 الوضع الحالي

البنية التحتية موجودة جزئيًا:

- الكيان: `Domain/Entities/Notification.cs` (LabID, UserID, Type, Title, Body, RelatedEntity, RelatedID, IsRead).
- الأنواع: `NotificationType` (CaseReady, CaseDue, StockLow, ReworkRequest, PaymentReceived, InvoiceOverdue, SystemAlert).
- الخدمة: `INotificationService` + `NotificationService` (إرسال، تعليم كمقروء، تعليم الكل).
- DTO: `Application/DTOs/NotificationDto.cs`.
- مُنتِج واحد فعلي: `UpdateCaseStatusCommand` يرسل إشعار `CaseReady`.

**الفجوات:**

1. لا يوجد `NotificationsController` ولا استعلامات قراءة.
2. `MarkAsReadAsync` لا يتحقق من ملكية الإشعار للمستخدم/المختبر.
3. جرس الإشعارات في `AppNavbar.tsx` ثابت على `0` والقائمة تعرض «لا توجد بيانات».
4. مفاتيح تفضيلات الإشعارات في `Settings.tsx` واجهة فقط وغير محفوظة.
5. لا توجد وظائف مجدولة لإشعارات الاستحقاق/المخزون المنخفض/الفواتير المتأخرة.

### 2.2 تصميم الـ API المقترح

**Controller:** `API/Controllers/NotificationsController.cs`

| Method | Route | الوظيفة |
|---|---|---|
| GET | `/api/Notifications?unreadOnly=&page=&pageSize=` | قائمة إشعارات المستخدم الحالي + إشعارات المختبر العامة |
| GET | `/api/Notifications/unread-count` | عدد غير المقروء (لشارة الجرس) |
| PUT | `/api/Notifications/{id}/read` | تعليم إشعار كمقروء |
| PUT | `/api/Notifications/read-all` | تعليم كل إشعارات المستخدم كمقروءة |
| GET | `/api/Notifications/preferences` | تفضيلات المستخدم |
| PUT | `/api/Notifications/preferences` | حفظ التفضيلات |

**قواعد العزل:**

```csharp
var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
var userId = _currentUser.UserId;

var query = await _unitOfWork.Repository<Notification>().FindAsync(n =>
    n.LabID == labId &&
    (n.UserID == null || n.UserID == userId));
```

- `UserID == null` = إشعار عام لكل مستخدمي المختبر.
- تعليم كمقروء يجب أن يمر بنفس شرط العزل، وإلا يُرجع 404.
- الصلاحية المقترحة: `notifications.view` للقراءة، و`notifications.manage` اختياري للإشعارات العامة.

### 2.3 تفضيلات الإشعارات

إضافة كيان `NotificationPreference`:

```csharp
public class NotificationPreference : AuditableEntity
{
    public int NotificationPreferenceID { get; set; }
    public int UserID { get; set; }
    public NotificationType Type { get; set; }
    public bool InAppEnabled { get; set; } = true;
    public bool EmailEnabled { get; set; } = false;
}
```

أو بديل أبسط: عمود `PreferencesJson` في `User` إن أردت تجنب Migration إضافية. **المفضّل** الكيان المستقل لوضوحه.

- `NotificationService.SendNotificationAsync` يتحقق من التفضيل قبل الإضافة.
- واجهة الإعدادات ترسل التفضيلات إلى الـ API بدل `Switch defaultChecked`.

### 2.4 مصادر الإشعارات المقترحة

| النوع | مكان الإنتاج | التوقيت |
|---|---|---|
| `CaseReady` | `UpdateCaseStatusCommand` / `UpdateCaseStepCommand` | عند انتقال الحالة إلى Ready |
| `CaseDue` | وظيفة مجدولة يومية | للحالات المستحقة غدًا/اليوم |
| `StockLow` | `RecordInventoryMovementCommand` + `ReceivePurchaseCommand` | عند نزول الكمية تحت الحد الأدنى |
| `ReworkRequest` | `UpdateCaseStepCommand` | عند `QCPassed == false` |
| `PaymentReceived` | `RecordPaymentCommand` | بعد نجاح الدفعة (اختياري للإدارة) |
| `InvoiceOverdue` | وظيفة مجدولة يومية | للفواتير غير المسددة بعد الاستحقاق |
| `SystemAlert` | النسخ الاحتياطي/أخطاء النظام | عند فشل مهمة حرجة |

### 2.5 الوظائف المجدولة

خياران:

1. **`BackgroundService` داخل الـ API** (أبسط نشرًا):
   - `NotificationSchedulerService : BackgroundService`
   - يعمل مرة يوميًا (مثلاً 07:00 بتوقيت الخادم).
   - يستدعي خدمات: `GenerateDueCaseNotifications`, `GenerateOverdueInvoiceNotifications`, `GenerateLowStockNotifications`.
2. **Hangfire / Quartz** إذا أردت لوحة مراقبة وإعادة المحاولة. مناسب لاحقًا عند تعدد المهام.

**مهم:** منع التكرار عبر مفتاح منطقي، مثل التحقق من وجود إشعار بنفس `(Type, RelatedEntity, RelatedID, LabID)` خلال آخر 24 ساعة.

### 2.6 الواجهة

**`AppNavbar.tsx`:**

- استبدال `useState(0)` باستدعاء `GET /api/Notifications/unread-count`.
- تحديث العداد كل 60 ثانية وعند تغيير المسار/بعد العمليات.
- قائمة منسدلة تعرض آخر 8 إشعارات مع عنوان/وقت/أيقونة حسب النوع.
- زر «تعليم الكل كمقروء» + رابط «عرض الكل».
- عند الضغط على إشعار: تعليم كمقروء ثم الانتقال إلى `RelatedEntity` (Case → `/cases/{id}`, Invoice → `/invoices`...).

**صفحة اختيارية `Notifications.tsx`:** قائمة كاملة مع فلترة (الكل/غير المقروء) وترقيم صفحات.

**الترجمة:** إضافة مفاتيح `notifications.*` و`settings.notifSaved` إلى `ar.json` و`en.json` مع الحفاظ على التطابق.

### 2.7 معايير القبول

- [ ] شارة الجرس تعرض العدد الفعلي وتتحدث تلقائيًا.
- [ ] تعليم إشعار كمقروء يقلل العدد فورًا.
- [ ] مستخدم مختبر آخر لا يستطيع قراءة أو تعديل إشعارات مختبر 1.
- [ ] إشعار `CaseReady` يظهر عند تحويل حالة إلى Ready.
- [ ] تفضيلات الإشعارات تُحفظ وتبقى بعد إعادة تسجيل الدخول.
- [ ] لا تكرار لإشعارات الوظائف المجدولة في نفس اليوم.
- [ ] ترجمة كاملة عربي/إنجليزي.

---

## 3) النسخ الاحتياطي والاستعادة (P0)

### 3.1 الوضع الحالي

- قاعدة البيانات: SQL Server (LocalDB في التطوير).
- لا يوجد أي سكربت أو مهمة نسخ احتياطي في المشروع.
- لا توجد خطة استعادة موثقة.

### 3.2 الأهداف المقترحة

| المؤشر | القيمة |
|---|---|
| RPO (أقصى فقدان بيانات مقبول) | 15 دقيقة |
| RTO (زمن الاستعادة المستهدف) | أقل من ساعتين |
| الاحتفاظ اليومي | 14 يومًا |
| الاحتفاظ الأسبوعي | 12 أسبوعًا |
| الاحتفاظ الشهري | 12 شهرًا |
| النسخ خارج الموقع | نسخة مشفّرة يوميًا على الأقل |

### 3.3 الاستراتيجية

افتراض نموذج الاستعادة `FULL`:

| النوع | التكرار | الوقت المقترح |
|---|---|---|
| Full Backup | أسبوعيًا | الجمعة 01:00 |
| Differential | يوميًا | 01:00 |
| Transaction Log | كل 15 دقيقة | 24/7 |
| Copy-only Full | قبل أي ترقية/ترحيل | يدويًا |

> إن كان حجم القاعدة صغيرًا وsimplicity أهم، يمكن البدء بـ Full يومي + Log كل ساعة، ثم التوسع.

### 3.4 سكربتات SQL أساسية

```sql
-- مجلد النسخ (يُفضّل قرص منفصل عن قاعدة البيانات)
BACKUP DATABASE [DentalLabSaaS]
TO DISK = N'D:\Backups\DentalLabSaaS_FULL_20261207_0100.bak'
WITH INIT, COMPRESSION, CHECKSUM, STATS = 10;
GO

BACKUP DATABASE [DentalLabSaaS]
TO DISK = N'D:\Backups\DentalLabSaaS_DIFF_20261208_0100.bak'
WITH DIFFERENTIAL, COMPRESSION, CHECKSUM, STATS = 10;
GO

BACKUP LOG [DentalLabSaaS]
TO DISK = N'D:\Backups\DentalLabSaaS_LOG_20261208_0115.trn'
WITH COMPRESSION, CHECKSUM, STATS = 10;
GO

RESTORE VERIFYONLY
FROM DISK = N'D:\Backups\DentalLabSaaS_FULL_20261207_0100.bak'
WITH CHECKSUM;
GO
```

### 3.5 الجدولة

**الخيار المفضل — SQL Server Agent** (على SQL Server الكامل):

- Job للنسخ الكامل الأسبوعي.
- Job للنسخ التفاضلي اليومي.
- Job لسجل المعاملات كل 15 دقيقة.
- Step أخير في كل Job: `RESTORE VERIFYONLY` + كتابة نتيجة في جدول `BackupLog`.

**بديل — Windows Task Scheduler:**

```powershell
sqlcmd -S localhost -E -Q "BACKUP DATABASE [DentalLabSaaS] TO DISK='D:\Backups\DentalLabSaaS_FULL_$(Get-Date -Format yyyyMMdd_HHmm).bak' WITH INIT, COMPRESSION, CHECKSUM"
```

**بديل داخل التطبيق:** `BackupSchedulerService : BackgroundService` يستدعي أمر `BACKUP DATABASE` عبر اتصال إداري. مفيد عند عدم توفر SQL Agent، لكنه يزيد صلاحيات حساب التطبيق — لذا يُفضّل الخياران الأولان.

### 3.6 التخزين والحماية

- نسخ محلية على قرص مختلف عن أقراص البيانات.
- نسخة خارج الموقع: S3/Wasabi/Azure Blob أو مجلد شبكة مؤمّن.
- تشفير النسخ إن كانت تحتوي بيانات مرضى:
  ```sql
  BACKUP DATABASE ... WITH ENCRYPTION (ALGORITHM = AES_256, SERVER CERTIFICATE = BackupCert);
  ```
- تقييد الوصول للمجلدات لحساب خدمة SQL فقط + حساب النسخ.
- عدم وضع كلمات المرور في السكربتات؛ استخدام `sqlcmd -E` أو Credential Manager.

### 3.7 دليل الاستعادة (Runbook)

1. إيقاف التطبيق/الـ API لمنع الكتابة.
2. التحقق من صلاحية آخر نسخة: `RESTORE VERIFYONLY`.
3. استعادة آخر Full مع `NORECOVERY`:
   ```sql
   RESTORE DATABASE [DentalLabSaaS_RestoreTest]
   FROM DISK = N'D:\Backups\...FULL....bak'
   WITH NORECOVERY, REPLACE, STATS = 10;
   ```
4. استعادة أحدث Differential مع `NORECOVERY`.
5. استعادة سجلات المعاملات بالترتيب مع `RECOVERY` في الأخير.
6. تشغيل فحوصات سلامة:
   ```sql
   DBCC CHECKDB ([DentalLabSaaS_RestoreTest]) WITH NO_INFOMSGS;
   ```
7. اختبار دخول + فتح لوحة التحكم + التأكد من عدد المستندات/الأرصدة.
8. إعادة توجيه التطبيق للقاعدة المستعادة أو إعادة تسميتها.
9. توثيق زمن الاستعادة والنتيجة.

### 3.8 المراقبة

- تنبيه عند فشل أي Job (بريد/SMS/إشعار `SystemAlert`).
- تقرير أسبوعي بحالة النسخ وآخر نسخة ناجحة.
- **اختبار استعادة شهري** على بيئة منفصلة؛ النسخة غير المُختبرة لا تُعد نسخة موثوقة.

### 3.9 معايير القبول

- [ ] نسخة Full أسبوعية + Diff يومي + Log كل 15 دقيقة تعمل آليًا.
- [ ] `RESTORE VERIFYONLY` ينجح لكل نسخة.
- [ ] نسخة خارج الموقع مشفرة ويومية.
- [ ] استعادة تجريبية ناجحة على قاعدة منفصلة خلال أقل من ساعتين.
- [ ] تنبيه فوري عند فشل النسخ.
- [ ] Runbook موثق ومجرّب.

---

## 4) تحسينات أمنية (P1)

### 4.1 Refresh Tokens كاملة

**الوضع:** `POST /api/Auth/refresh` يُرجع 501، والواجهة لا تستخدم التوكن.

**المقترح:**

- جدول `RefreshToken` (TokenHash, UserID, ExpiresAt, CreatedAt, RevokedAt, ReplacedByTokenHash, IP, UserAgent).
- تخزين **Hash** فقط (SHA-256) وليس التوكن الخام.
- Rotation عند كل تجديد + كشف إعادة الاستخدام (Revoke Family).
- Endpoints: `POST /api/Auth/refresh`, `POST /api/Auth/revoke`.
- مدة: Access 60 دقيقة، Refresh 14 يومًا (قابلة للضبط).
- الفرونت: Axios interceptor يعيد المحاولة مرة واحدة عند 401، مع Single-flight لمنع تجديد متزامن.

### 4.2 تقليل الاعتماد على التحقق اليدوي

- إضافة Global Query Filter على الكيانات التي تحتوي `LabID` باستخدام `ICurrentUserService` (أو `ITenantContext`) لضمان العزل افتراضيًا.
- الإبقاء على التحقق الصريح في الأوامر الحساسة (Defense in depth).
- إضافة اختبارات عزل لكل Controller.

### 4.3 حماية الدخول

- Rate limiting على `/api/Auth/login` (مثلاً 5 محاولات/دقيقة/IP).
- قفل حساب مؤقت بعد 5 محاولات فاشلة متتالية.
- تسجيل محاولات الدخول الفاشلة.
- فرض كلمة مرور أقوى عند الإنشاء/التغيير.

### 4.4 سجل تدقيق (Audit Log)

- كيان `AuditLog` (UserID, LabID, Action, Entity, EntityID, OldValues, NewValues, IP, Timestamp).
- Behavior في MediatR للأوامر الحساسة (Post/Cancel/Delete/Pay).
- صفحة إدارية للبحث والفلترة.

### 4.5 رؤوس HTTP وCORS

- مراجعة سياسة CORS للإنتاج (قائمة أصل محددة بدل السماح الواسع).
- إضافة HSTS، `X-Content-Type-Options`, `Referrer-Policy`, وCSP مناسبة.

---

## 5) الجودة والاختبارات (P1)

### 5.1 مشروع اختبارات آلي

إنشاء `tests/Application.Tests` (xUnit + FluentAssertions) و`tests/API.IntegrationTests` (WebApplicationFactory + Testcontainers/SQL LocalDB).

**أولوية الحالات:**

1. `CashLedger`: رصيد = افتتاحي + مقبوضات − مدفوعات.
2. تحويل بين حسابين: خصم وإيداع متوازنان.
3. استلام مشتريات: كميات + حركات مخزون + متوسط تكلفة مرجّح.
4. منع الاستلام المزدوج.
5. إلغاء مشتريات مستلمة: عكس المخزون.
6. دفع مورد زائد: 400.
7. سند قبض/صرف: ترحيل ثم إلغاء = عكس صافٍ صفر.
8. مصروف: حركة نقدية واحدة.
9. راتب: توليد نفس الشهر مرتين لا يكرر.
10. عهدة: تسوية لا تنشئ حركة نقدية ثانية.
11. `ClinicBalanceCalculator` بعد فاتورة/دفعة/حذف.
12. عزل المختبر لكل endpoint (lab 2 → 403/404).

### 5.2 اختبارات واجهة

- Playwright: تسجيل دخول، فتح كل مسار، إنشاء عنصر أساسي، التأكد من عدم وجود أخطاء Console.
- اختبار RTL والترجمة على أهم الصفحات.

### 5.3 CI

GitHub Actions:

```yaml
- dotnet restore/build/test
- npm ci && npm run build
- npm run lint
- (اختياري) Playwright smoke على بيئة مؤقتة
```

مع فرع محمي يمنع الدمج عند فشل أي خطوة.

---

## 6) الأداء والواجهة (P2)

### 6.1 تقسيم الحزمة

- تحويل المسارات إلى `React.lazy` + `Suspense`.
- `manualChunks` في Vite لفصل مكتبات UI/Charts/i18n.
- ميزانية أداء: الحزمة الأولية < 500 KB.
- قياس قبل/بعد عبر `npm run build` وLighthouse.

### 6.2 استعلامات القوائم

- توحيد الترقيم (Pagination) في القوائم الكبيرة (الحالات، الحركات، السندات).
- فهارس مقترحة: `Cases(LabID, Status, DueDate)`, `CashTransactions(LabID, TransactionDate)`, `Notifications(LabID, UserID, IsRead)`, `InventoryMovements(LabID, MovementDate)`.
- تجنب تحميل كل السجلات ثم الفلترة في الذاكرة حيث أمكن.

### 6.3 تفاصيل صغيرة

- إضافة `favicon.ico` لإزالة 404.
- تحسين حالات التحميل/الفراغ في الجداول.
- توحيد رسائل الأخطاء العربية.

---

## 7) الصيانة والنظافة (P2/P3)

| البند | الإجراء |
|---|---|
| `AutoMapper 16.2.0` + NU1903 | ترقية لأحدث إصدار آمن، أو إزالة AutoMapper إن كان الاستخدام محدودًا |
| مجلد `DentalLabSaaS_Backend/dental-lab-frontend` | حذف الملفين القديمين والمجلد |
| تحذيرات `CS0114` في `ApplicationDbContext` | إضافة `new` أو إعادة تسمية الخصائص |
| تحذيرات Nullability | معالجة تدريجية |
| `NU1603` | تثبيت إصدار AutoMapper الصحيح في `Directory.Packages.props` إن وجد |
| التوثيق | تحديث `FINAL_REPORT.md` وإضافة `docs/backup-restore.md` |

---

## 8) خارطة طريق مقترحة

### Sprint 1 (أسبوع) — حماية البيانات
- تنفيذ النسخ الاحتياطي المجدول + التنبيهات + Runbook.
- ترقية AutoMapper وإغلاق NU1903.
- تنظيف المجلد الميت.

### Sprint 2 (أسبوع–أسبوعان) — الإشعارات
- Controller + Queries + عزل + تفضيلات.
- ربط الجرس والإعدادات.
- الوظائف المجدولة الأولى (استحقاق الحالات والفواتير والمخزون).

### Sprint 3 (أسبوع) — الجلسات والاختبارات
- Refresh Tokens كاملة.
- مشروع اختبارات + أول 20 حالة حرجة.
- CI أساسي.

### Sprint 4 (أسبوع) — الأداء والتدقيق
- تقسيم الحزمة.
- Global Query Filters + Rate limiting.
- Audit Log للعمليات المالية.

---

## 9) توصية نهائية

ابدأ فورًا ببندين فقط: **النسخ الاحتياطي** و**الإشعارات**، لأنهما يقدّمان أكبر قيمة تشغيلية بأقل مخاطرة على منطق الأعمال القائم. أما Refresh Tokens والاختبارات الآلية فيُفضّل إدخالهما قبل أي توسّع وظيفي جديد، لأن تكلفتهما تزداد كلما كبر المشروع.
