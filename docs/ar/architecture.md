# المعمارية

تستدعي لوحة المؤسسة مسارات بإصدارات محددة داخل تطبيق واحد مقسّم إلى وحدات ASP.NET Core.

## مسار الطلب

1. `/shield` → `clients/dashboard/src/pages/shield.tsx`
2. `GET /api/v1/shield/records` · `POST /api/v1/shield/records`
3. `src/Modules/Shield/Modules.Shield` → `ShieldDbContext` → PostgreSQL 18.7

تضم الصفحة 20 سجلًا على الأكثر.

## الصلاحيات والتخزين

`Permissions.Shield.Records.View` · `Permissions.Shield.Records.Manage`

استخدم مستأجرًا غير الجذر. امنح المسؤول والمراجع المستقل صلاحيتَي العرض والإدارة في الدور وفي نطاق الوحدة التنظيمية النشطة. تشمل صلاحية AccessAll كل الوحدات النشطة في المستأجر. يُمنع التعديل والتنزيل عند انتحال الحسابات.

تفرض PostgreSQL فرادة الرمز الموحّد داخل الوحدة والمستأجر. يبدأ السجل بالإصدار 0. عند الخطأ 409 اجلب أحدث إصدار وراجع العملية قبل إعادة المحاولة.

يشترك الخادم وDbMigrator في تسجيل الوحدات. نفّذ الترحيلات عبر DbMigrator واستخدم مشاريع العقود للمراجع بين الوحدات.

[GitHub](https://github.com/GhaylStack/ghayl-shield/tree/codex/ghayl-experience/src/Modules/Shield) · [التطوير](development.md)
