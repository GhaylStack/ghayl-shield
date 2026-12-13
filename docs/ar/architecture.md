# المعمارية

تستدعي لوحة المؤسسة مسارات بإصدارات محددة داخل تطبيق واحد مقسّم إلى وحدات ASP.NET Core.

## مسار الطلب

1. `/shield` → `clients/dashboard/src/pages/shield.tsx`
2. `GET /api/v1/shield/records` · `POST /api/v1/shield/records`
3. `src/Modules/Shield/Modules.Shield` → `ShieldDbContext` → PostgreSQL 18.7

تضم الصفحة 20 سجلًا على الأكثر.

## الصلاحيات والتخزين

`Permissions.Shield.Records.View` · `Permissions.Shield.Records.Manage`

تشترك المؤسسة المستأجرة في مساحة عمل واحدة. امنح الصلاحيات لمن يحق له الاطلاع على كامل سجلاتها فقط. استخدم مستأجرًا غير الجذر دون انتحال حساب آخر. استخدم مديرين مختلفين للتقديم والمراجعة.

تفرض PostgreSQL فرادة الرمز الموحّد داخل المستأجر. يبدأ السجل بالإصدار 0. عند الخطأ 409 اجلب أحدث إصدار وراجع العملية قبل إعادة المحاولة.

يشترك الخادم وDbMigrator في تسجيل الوحدات. نفّذ الترحيلات عبر DbMigrator واستخدم مشاريع العقود للمراجع بين الوحدات.

[GitHub](https://github.com/GhaylStack/ghayl-shield/tree/main/src/Modules/Shield) · [التطوير](development.md)
