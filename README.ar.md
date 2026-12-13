# غيل شيلد

[English](README.md) · [GitHub](https://github.com/GhaylStack/ghayl-shield) · [Actions](https://github.com/GhaylStack/ghayl-shield/actions)

يرفع مالك الضابط مرجع الدليل لمراجعة مستقلة ويتابع أسباب إعادته.

**نسخة تطوير خاصة** · الحوكمة والمخاطر والضوابط · `/shield`

## التشغيل المحلي

استخدم نسخة المصدر المجهزة التي تتضمن الحل والترحيل. ثبّت حزمة تطوير ‎.NET بالإصدار 11.0.101 وNode.js بالإصدار 26.14.0 وشغّل Docker بحاويات لينكس.

- Windows · `.\run-local.cmd`
- Bash · `bash run-local.sh`
- رابط لوحة المؤسسة الافتراضي · `http://localhost:5174/shield` · راجع المنفذ المخصص في Aspire.

استخدم مستأجرًا غير الجذر. امنح المسؤول والمراجع المستقل صلاحيتَي العرض والإدارة في الدور وفي نطاق الوحدة التنظيمية النشطة. تشمل صلاحية AccessAll كل الوحدات النشطة في المستأجر. يُمنع التعديل والتنزيل عند انتحال الحسابات.

`Permissions.Shield.Records.View` · `Permissions.Shield.Records.Manage`

## أول تجربة

قدّم المرجع EV-007 بصفتك مالك الضابط AC-1 وتحقّق من منع المراجعة الذاتية واطلب من المراجع المعيّن إعادته بسبب واضح.

تبقى الأدلة في مستودعها المعتمد. يُعرض السجل على دفعات من ٢٠ حدثًا. حدّد نطاق التصدير بما لا يتجاوز ٢٠٠٠ ضابط. لكل ضابط إجراء تصحيحي جارٍ واحد. يخص الاعتماد مراجعة الدليل وحدها ويظل الخطر قائمًا دون شهادة امتثال.

## الدليل

[مقدمة](docs/ar/introduction.md) · [التشغيل السريع](docs/ar/quickstart.md) · [دليل الاستخدام](docs/ar/product.md) · [المعمارية](docs/ar/architecture.md) · [التطوير](docs/ar/development.md) · [الاختبارات](docs/ar/testing.md) · [النشر](docs/ar/deployment.md) · [القيود المعروفة](docs/ar/known-limitations.md) · [خطة التطوير](docs/ar/roadmap.md)

لبناء الدليل المحلي استخدم `npm install --ignore-scripts` ثم `npm run docs:build`. افتح `site/index.html`.

[دراسة المنافسين](docs/research/competitors.md) · [حالة التحقق](docs/TEST-EVIDENCE.md) · [GhaylStack 1.1.0](https://github.com/GhaylStack/ghaylstack/tree/8de49efb83121816f5842628946ce6a6096fc94b)

احتفظ بالرخصة الأصلية وملف الإشعارات وإشعارات الأطراف الأخرى وتراخيص الخطوط عند توزيع المصدر.
