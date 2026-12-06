# النسخ الاحتياطي والاستعادة — Database Backup & Restore

يغطي هذا الدليل ميزة النسخ الاحتياطي المضافة في `Phase8` (خدمة `SqlBackupService`) وكيفية الاستعادة اليدوية.

## نظرة عامة

- **المحرّك:** SQL Server native `BACKUP DATABASE ... WITH INIT` (يعمل مع LocalDB أيضاً).
- **الجدولة:** عامل خلفي (`BackupBackgroundService`) يعمل كل `Backup:IntervalMinutes`.
- **الاحتفاظ:** يحذف العامل النسخ الأقدم من `Backup:RetentionDays` بعد كل نسخة ناجحة.
- **المسار:** مجلد `Backup:Directory` نسبةً إلى مجلد تشغيل الـ API (`AppContext.BaseDirectory`)، والافتراضي `backups`.

## الإعدادات

في `DentalLabSaaS_Backend/src/API/appsettings.json`:

```json
"Backup": {
  "Enabled": true,
  "Directory": "backups",
  "IntervalMinutes": 720,
  "RetentionDays": 14
}
```

| المفتاح | المعنى |
|---|---|
| `Enabled` | تشغيل/إيقاف العامل التلقائي (لا يمنع النسخ اليدوي عبر API). |
| `Directory` | مجلد الحفظ، نسبةً إلى `AppContext.BaseDirectory`. |
| `IntervalMinutes` | الفاصل بين النسخ التلقائية بالدقائق (الافتراضي 720 = 12 ساعة). |
| `RetentionDays` | عمر النسخة قبل حذفها تلقائياً. |

> ملفات `.bak` مستثناة من Git عبر `.gitignore`.

## واجهات API

كلها تتطلب مصادقة وصلاحيات `backups.*`:

| الطريقة | المسار | الصلاحية | الوظيفة |
|---|---|---|---|
| `GET` | `/api/Backups` | `backups.view` | قائمة النسخ الموجودة. |
| `POST` | `/api/Backups/run?label=manual` | `backups.create` | إنشاء نسخة الآن. |
| `DELETE` | `/api/Backups/{fileName}` | `backups.delete` | حذف نسخة محددة. |

مثال:

```powershell
$login = Invoke-RestMethod -Method Post -Uri 'http://localhost:5001/api/Auth/login' `
  -ContentType 'application/json' `
  -Body (@{ username = 'admin'; password = 'Admin@123'; labId = 1 } | ConvertTo-Json)

$headers = @{ Authorization = "Bearer $($login.token)" }

# نسخة يدوية
Invoke-RestMethod -Method Post -Uri 'http://localhost:5001/api/Backups/run?label=manual' -Headers $headers

# القائمة
Invoke-RestMethod -Uri 'http://localhost:5001/api/Backups' -Headers $headers
```

اسم الملف الناتج بالشكل: `DentalLabSaaS5_yyyyMMdd_HHmmss_label.bak`.

## الاستعادة اليدوية

الاستعادة عملية يدوية (لا يعرّضها الـ API لتجنّب استبدال قاعدة الإنتاج بالخطأ).

1. **أوقف الـ API** حتى لا توجد اتصالات مفتوحة.
2. حدّد مسار ملف `.bak` الكامل (مثلاً `DentalLabSaaS_Backend/src/API/bin/Debug/net8.0/backups/DentalLabSaaS5_20261206_225547_manual.bak`).
3. نفّذ السكربت التالي عبر `sqlcmd` أو SSMS (استبدل المسار):

```sql
USE [master];
GO

-- أغلق الاتصالات المفتوحة (اختياري لكنه مفيد)
ALTER DATABASE [DentalLabSaaS5] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
GO

RESTORE DATABASE [DentalLabSaaS5]
FROM DISK = N'C:\path\to\backups\DentalLabSaaS5_20261206_225547_manual.bak'
WITH REPLACE, RECOVERY;
GO

ALTER DATABASE [DentalLabSaaS5] SET MULTI_USER;
GO
```

4. أعد تشغيل الـ API. لا حاجة لتطبيق Migrations لأن النسخة تحتوي المخطط والبيانات معاً.

### استعادة إلى قاعدة باسم آخر (للتحقق)

```sql
RESTORE DATABASE [DentalLabSaaS5_RestoreTest]
FROM DISK = N'C:\path\to\backups\DentalLabSaaS5_20261206_225547_manual.bak'
WITH MOVE 'DentalLabSaaS5' TO N'C:\Program Files\Microsoft SQL Server\MSSQL\DATA\DentalLabSaaS5_RestoreTest.mdf',
     MOVE 'DentalLabSaaS5_log' TO N'C:\Program Files\Microsoft SQL Server\MSSQL\DATA\DentalLabSaaS5_RestoreTest_log.ldf',
     RECOVERY;
GO
```

> استخدم `RESTORE FILELISTONLY FROM DISK = N'...bak'` لمعرفة الأسماء المنطقية الفعلية للملفات و`MDF`/`LDF` إن اختلفت.

## ملاحظات

- النسخ تُنشأ على مستوى **قاعدة البيانات كاملة**، أي أنها تشمل كل المختبرات (tenants) في نفس القاعدة.
- للتأكد من سلامة النسخة دورياً، استعدها إلى قاعدة اختبارية (`_RestoreTest`) وافتح النظام عليها.
- في الإنتاج يُفضّل توجيه `Backup:Directory` إلى قرص/مشاركة منفصلة عن قرص قاعدة البيانات.
