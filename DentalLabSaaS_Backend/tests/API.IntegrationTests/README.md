# API.IntegrationTests

اختبارات تكامل/دخان تعمل ضد نسخة API **قيد التشغيل** (لا تحتاج `Microsoft.AspNetCore.Mvc.Testing`، غير المتوفرة في المصدر غير المتصل).

## التشغيل

```powershell
# 1) شغّل الـ API أولاً
cd DentalLabSaaS_Backend\src\API
dotnet run

# 2) في طرفية أخرى، حدّد العنوان ثم شغّل الاختبارات
$env:DENTLAB_API_URL = "http://localhost:5001"
dotnet test .\tests\API.IntegrationTests\API.IntegrationTests.csproj -c Release
```

بدون تعيين `DENTLAB_API_URL` تصبح كل الاختبارات `Inconclusive` (وليست فاشلة)، لذا لا تؤثر على تشغيل الاختبارات الوحدوية.

## ما تتحقق منه

- الوصول إلى الـ API.
- أن نقاط النهاية المالية (`/api/balances/summary` و`/api/invoices`) تُرجع **401** بدون رمز.
- رفض رمز JWT غير صالح بـ **401**.
- رفض تسجيل دخول بجسم فارغ أو بيانات خاطئة (400/401).
- إرجاع 404 للمسارات غير الموجودة، وأن استجابة الخطأ JSON صالحة.

الاختبارات **للقراءة فقط** ولا تُنشئ أو تُعدّل بيانات.
