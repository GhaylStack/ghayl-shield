# الاختبارات

نفّذ الفحوص على نسخة مصدر واحدة مع تشغيل Docker لاختبارات التكامل.

## الفحوص المحددة

```sh
dotnet build src/GhaylShield.slnx -c Release -warnaserror
dotnet test src/Tests/Shield.Tests/Shield.Tests.csproj -c Release
dotnet test src/Tests/Architecture.Tests/Architecture.Tests.csproj -c Release
dotnet test src/Tests/Integration.Tests/Integration.Tests.csproj -c Release --filter "FullyQualifiedName~ProductBoundaryTests"
npm ci --prefix clients/dashboard
npm run build --prefix clients/dashboard
npm run lint --prefix clients/dashboard
cd clients/dashboard
npx --no-install playwright install chromium
npm run test:e2e -- --project=chromium tests/shield/records.spec.ts
```

يُنفذ الأمران الأخيران داخل مجلد لوحة المؤسسة. تحاكي اختبارات Playwright استجابات الخادم. للتحقق من الحفظ الفعلي شغّل اختبارات التكامل وكرّر الخطوات في [التطبيق المحلي](quickstart.md).

## القبول اليدوي

1. قدّم المرجع EV-007 بصفتك مالك الضابط AC-1 وتحقّق من منع المراجعة الذاتية واطلب من المراجع المعيّن إعادته بسبب واضح.
2. سجّل الدخول بمستأجر آخر وتأكد من تعذر قراءة السجل الأول. كرّر الكتابة دون الصلاحية اللازمة وتحقق من الرفض.
3. أعد التحميل بعد إعادة تشغيل الخادم. اختبر اتجاه العربية والإنجليزية والمظهرين وعرض الهاتف ومؤشر التركيز بلوحة المفاتيح.

وثّق معرّف النسخة ورابط التشغيل والنتائج والفحوص المتجاوزة. يعرض الدليل أوامر الاختبار والسلوك المتوقع. تحقّق من النتائج في [GitHub Actions](https://github.com/GhaylStack/ghayl-shield/actions).
