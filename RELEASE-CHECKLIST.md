# Release review / مراجعة الإصدار

**Draft only · مسودة للمراجعة** · [Test record / سجل التحقق](docs/TEST-EVIDENCE.md)

- [x] Confirm pinned foundation, detached source, licenses and reviewed migration. طابِق مصدر التثبيت والتراخيص والترحيل.
- [x] Review CISO Assistant, Probo and Unicis from maintainer sources. راجعنا مصادر المشاريع الثلاثة الرسمية.
- [x] Run Release build, architecture and Shield unit checks. نجح البناء واختبار المعمارية ووحدات المنتج.
- [x] Run scoped HTTP checks with PostgreSQL and exercise the owner and reviewer with live browser sessions. تحققنا من النطاق والمراجعة بجلستين مستقلتين.
- [x] Apply twice, list pending migrations and restore a synthetic database into a separate target. اختبرنا تكرار التطبيق والاستعادة في قاعدة منفصلة.
- [ ] Repeat full clean startup on Linux and Windows. Recheck readiness and restart with persistent storage. أعِد فحص البداية النظيفة وإعادة التشغيل والتخزين الدائم على النظامين.
- [x] Four live roles, expiry, revocation, 12 keyboard layouts and cross-tenant and cross-unit HTTP checks. تحققنا من الأدوار وانتهاء الجلسة وسحبها وعزل الوحدات والمستأجرين.
- [ ] Repeat the complete walkthrough in each layout with screen readers and field devices. استكمل كل المسارات مع قارئ الشاشة وعلى الأجهزة الميدانية.
- [ ] Verify sustained load, backup policy and recovery on the target infrastructure. تحقّق من الأداء تحت حمل مستمر وسياسة النسخ والتعافي في البيئة المستهدفة.
- [ ] Coordinator to verify required Actions on the exact release candidate and record the run IDs. يتولى المنسق التحقق من بوابات النسخة المرشحة وتسجيل معرّفات التشغيل.
- [ ] Obtain review and release decision. تظل المراجعة وقرار الإصدار لدى المنسق.

Product CI now covers pushes to `codex/shield-release` and reviews targeting `build/initial-foundation`. The base runs for [preparation](https://github.com/GhaylStack/ghayl-shield/actions/runs/49101459828) and [CI](https://github.com/GhaylStack/ghayl-shield/actions/runs/49101459803) failed. The coordinator reported a billing block. Local evidence cannot fulfill these gates.

تشمل القواعد الحالية دفع التغييرات إلى فرع التنفيذ ومراجعات فرع التأسيس. تعثّر تشغيلا الفرع الأساس وأفاد المنسق بوجود عائق فوترة. تظل بوابات الإصدار مطلوبة.

- [x] Verified both deadline orders, overdue queue and CSV on PostgreSQL at 4a4c001. See [S01–S10](docs/ACCEPTANCE.md). تحققنا من استقلال الموعدين ومن قائمة المتأخرات والتصدير.


## Windows review · 0ca4b5b

- [x] Release build, both clients, scoped tests, authenticated bilingual smoke and isolated database inventory restore. [Evidence](docs/TEST-EVIDENCE.md)
- [ ] Confirm clean-host startup, full P0/P1 journeys, production recovery, off-host recovery, accessibility, performance and CI at the final candidate.

- [x] Populated rollback impact and same-host database and object-store restore with tenant denials at acfeecf. [Evidence](docs/TEST-EVIDENCE.md)
- [ ] Verify independent-host recovery and the exact reviewed commit in CI.

- [x] Theme lifetime review · 746d435. Release compiled with zero warnings. Passed the scoped product, tenant, permissions and cache-lifetime tests. [Evidence](docs/TEST-EVIDENCE.md)

- [x] Both client builds and lint exited 0 at 4f1d830. All 40 primary button color and focus states passed. [Details](docs/TEST-EVIDENCE.md)
