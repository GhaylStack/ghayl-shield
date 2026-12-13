# التطوير

ابنِ المنتج في نسخة مصدر مكتملة وطابق قواعد الخادم مع لغتَي لوحة المؤسسة.

## مرجع المصدر

[GhaylStack 1.1.0](https://github.com/GhaylStack/ghaylstack/tree/8de49efb83121816f5842628946ce6a6096fc94b) · `8de49efb83121816f5842628946ce6a6096fc94b`

تولّد مرحلة التجهيز الحل المستقل وتطبّق سكربت دمج المنتج وتوثّق مرجع المصدر في `.ghayl-foundation.json`. اعمل في فرع منفصل واحتفظ بالمصدر المولّد وإشعارات الرخص.

```sh
dotnet restore src/GhaylShield.slnx
dotnet build src/GhaylShield.slnx -c Release -warnaserror
npm ci --prefix clients/dashboard
npm run build --prefix clients/dashboard
npm run lint --prefix clients/dashboard
```

## إجراء تعديل

1. ابدأ بحالة اختبار تكشف المشكلة في `src/Tests/Shield.Tests`.
2. اجعل التحقق من صلاحيات المستأجر وصحة البيانات داخل وحدة الخادم `Modules.Shield`. تفرض PostgreSQL فرادة الرمز الموحّد داخل الوحدة والمستأجر. يبدأ السجل بالإصدار 0. عند الخطأ 409 اجلب أحدث إصدار وراجع العملية قبل إعادة المحاولة.
3. حدّث الصفحة ونصوص اللغتين معًا واختبر التنقل بلوحة المفاتيح بعرض شاشة هاتف. `clients/dashboard/src/pages/shield.tsx`
4. قدّم المرجع EV-007 بصفتك مالك الضابط AC-1 وتحقّق من منع المراجعة الذاتية واطلب من المراجع المعيّن إعادته بسبب واضح.

## بناء هذا الدليل

```sh
npm install --ignore-scripts
npm run docs:build
```

ينشئ التثبيت الأول ملف قفل الحزم في الجذر. عند توفره استخدم npm ci --ignore-scripts. يستعمل المولّد marked 17.0.5 والأصول المحلية وينسخ خط تجوّل مع رخصة OFL عند توفره وإلا يستخدم خط النظام. افتح site/index.html واختبر البحث وتبديل اللغة والمظهر.
