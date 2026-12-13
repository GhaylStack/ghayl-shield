# Release review / مراجعة الإصدار

**Draft only · مسودة للمراجعة** · [Test record / سجل التحقق](docs/TEST-EVIDENCE.md)

- [x] Confirm pinned foundation, detached source, licenses and reviewed migration. طابِق مصدر التثبيت والتراخيص والترحيل.
- [x] Review CISO Assistant, Probo and Unicis from maintainer sources. راجعنا مصادر المشاريع الثلاثة الرسمية.
- [x] Run Release build, architecture and Shield unit checks. نجح البناء واختبار المعمارية ووحدات المنتج.
- [x] Run scoped HTTP checks with PostgreSQL and exercise the owner and reviewer with live browser sessions. تحققنا من النطاق والمراجعة بجلستين مستقلتين.
- [x] Apply twice, list pending migrations and restore a synthetic database into a separate target. اختبرنا تكرار التطبيق والاستعادة في قاعدة منفصلة.
- [ ] Repeat full clean startup on Linux and Windows. Recheck readiness and restart with persistent storage. أعِد فحص البداية النظيفة وإعادة التشغيل والتخزين الدائم على النظامين.
- [ ] Complete all S01–S10 walkthroughs across roles and organizations, including timed session expiry and keyboard and screen reader checks. استكمل مصفوفة الأدوار والمؤسسات وانتهاء الجلسة بالوقت ولوحة المفاتيح وقارئ الشاشة.
- [ ] Verify sustained load, backup policy and recovery on the target infrastructure. تحقّق من الأداء تحت حمل مستمر وسياسة النسخ والتعافي في البيئة المستهدفة.
- [ ] Coordinator to verify required Actions on the exact release candidate and record the run IDs. يتولى المنسق التحقق من بوابات النسخة المرشحة وتسجيل معرّفات التشغيل.
- [ ] Obtain review and release decision. تظل المراجعة وقرار الإصدار لدى المنسق.

The current Product CI triggers exclude a draft targeting `build/initial-foundation`. The base runs for [preparation](https://github.com/GhaylStack/ghayl-shield/actions/runs/49101459828) and [CI](https://github.com/GhaylStack/ghayl-shield/actions/runs/49101459803) failed. The coordinator reported a billing block. Local evidence cannot fulfill these gates.

لا تُشغّل القواعد الحالية فحص المنتج تلقائيًا لهذه المسودة. تعثّر تشغيلا الفرع الأساس وأفاد المنسق بوجود عائق فوترة. تظل بوابات الإصدار مطلوبة.

- [ ] Run Shield.Tests, ProductBoundaryTests and tests/shield/records.spec.ts. Confirm both deadline orders, the overdue queue and filtered CSV on PostgreSQL. حافظنا على موعد إعادة الدليل وموعد الخطة المستقلة. يلزم تأكيد العرض والتصدير وحفظ القرارات على قاعدة حية.


## Windows review · 0ca4b5b

- [x] Release build, both clients, scoped tests, authenticated bilingual smoke and isolated database inventory restore. [Evidence](docs/TEST-EVIDENCE.md)
- [ ] Confirm clean-host startup, full P0/P1 journeys, production recovery, off-host recovery, accessibility, performance and CI at the final candidate.
