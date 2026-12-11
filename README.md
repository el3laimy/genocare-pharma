# GenoCare

GenoCare نظام مكتبي محلي لإدارة مخزن وتوزيع الأدوية على الصيدليات والمخازن والجهات الطبية. يبدأ المشروع بحجم أقل من 500 صنف ومتوسط 31–100 فاتورة بيع يوميًا، مع تصميم يسمح بالتوسع لاحقًا.

## الهدف والنطاق

يوفر النظام دورة متصلة للأصناف والتشغيلات والمشتريات والاستلام والمبيعات والطلبات والتحصيل والمرتجعات والجرد، مع دقة مالية وسجل تدقيق ونسخ احتياطي واستيراد من Excel. التطبيق **offline-first** ويعمل حاليًا لمستخدم واحد على Windows.

## التقنية المعتمدة

C#/.NET 10، WinUI 3 وXAML وWindows App SDK، Fluent Design، MVVM عبر CommunityToolkit.Mvvm، SQLite مع Entity Framework Core، وClean Architecture داخل Modular Monolith.

## مبادئ المشروع

- لا تُفقد الفواتير القديمة عند تغيير الأسعار؛ تحفظ كل حركة قيمها وقت الترحيل.
- التشغيلات وتواريخ الصلاحية جزء من المخزون، مع اقتراح FEFO قابل للتعديل.
- كل تعديل مؤثر قابل للتتبع في Audit Log.
- المبالغ تستخدم دقة عشرية وسياسة تقريب معلنة قبل التنفيذ.
- المتطلبات المؤكدة منفصلة عن التوصيات والقرارات المعلقة؛ راجع [القرارات المفتوحة](docs/OPEN_DECISIONS.md).

## التخطيط وإدارة المشروع

**الخطة الرئيسية الشاملة هي المرجع الأعلى والوحيد لاتجاه المشروع وترتيب أولوياته.** لا تُعتمد خارطة أو خطة تنفيذ موازية خارج التسلسل الموضح فيها.

- [الخطة الرئيسية الشاملة — MASTER_PLAN](docs/MASTER_PLAN.md)
- [خطة التنفيذ المرحلية — ROADMAP](docs/ROADMAP.md)
- [خطة الجودة والاعتمادية وتجربة الاستخدام والإطلاق](docs/QUALITY_AND_RELEASE_PLAN.md)
- [خطة البيانات والاستيراد والترحيل والنسخ الاحتياطي](docs/DATA_AND_MIGRATION_PLAN.md)
- [خطة تطبيق الهاتف المساعد](docs/MOBILE_COMPANION_PLAN.md)
- [جاهزية API للمرحلة 7](docs/API_READINESS.md) · [جاهزية عميل الهاتف](docs/MOBILE_CLIENT_READINESS.md)

## المواصفات والوثائق المرجعية

- [المواصفات SRS](docs/SRS.md) · [مصدر متطلبات العميل](docs/CLIENT_REQUIREMENTS_SOURCE.md) · [القرارات المفتوحة](docs/OPEN_DECISIONS.md)
- [المعمارية](docs/ARCHITECTURE.md) · [نموذج المجال](docs/DOMAIN_MODEL.md) · [تصميم قاعدة البيانات](docs/DATABASE_DESIGN.md)
- [دورات العمل](docs/WORKFLOWS.md) · [خريطة الشاشات](docs/SCREEN_MAP.md)
- [تقرير مراجعة الكود](docs/CODE_REVIEW.md) · [دليل اختبار Windows اليدوي](docs/WINDOWS_MANUAL_TEST.md)

يحتوي `main` على طبقة SQLite وmigration واختبارات تكامل حقيقية، كما يحتوي على دورة مكتبية للمبيعات والمشتريات والمخزون والتقارير والنسخ والاستعادة. توسعة الهاتف موثقة كمرحلة API تجريبية منفصلة.

## بنية الحل الحالية

يحتوي الفرع `feature/002-solution-bootstrap` على `GenoCare.slnx` ومشاريع `Domain` و`Application` و`Infrastructure` و`Desktop`، واختبارات xUnit مستقلة عن Windows. مشروع Desktop هو WinUI 3 حقيقي بواجهة أولية RTL فقط؛ لا يحتوي وظائف أعمال.

### المتطلبات

يتطلب البناء .NET SDK 10.0.100 أو أحدث ضمن نفس feature band. بناء واختبار Domain وApplication وInfrastructure واختبارات البداية تم التحقق منها على Linux باستخدام SDK 10.0.100. بناء WinUI 3 يتطلب Windows وWindows App SDK، ويستخدم CI منصة x64؛ لا يُدّعى نجاحه على Linux.

### أوامر التطوير

```bash
dotnet restore src/GenoCare.Domain/GenoCare.Domain.csproj
dotnet build src/GenoCare.Domain/GenoCare.Domain.csproj
dotnet test tests/GenoCare.Domain.Tests/GenoCare.Domain.Tests.csproj
dotnet test tests/GenoCare.Application.Tests/GenoCare.Application.Tests.csproj
dotnet test tests/GenoCare.Infrastructure.Tests/GenoCare.Infrastructure.Tests.csproj
```

بناء `src/GenoCare.Desktop/GenoCare.Desktop.csproj` واختبار الحل الكامل موكلان إلى Windows CI في `.github/workflows/ci.yml`.

تشمل المرحلة 7 الحالية API تجريبية لعقود الكتالوج والمسودات وPick Tasks وOutbox، بالإضافة إلى عميل HTTP وطابور محلي لعمليات الهاتف. التخزين المركزي والهوية الإنتاجية وتطبيق Android الفعلي ما زالت مراحل لاحقة.

يجب أن يمرر المضيف مسار قاعدة البيانات إلى `AddGenoCareInfrastructure` داخل Windows Application Data، ثم يستدعي `DatabaseInitializer` لتطبيق migrations. لا تُخزن قاعدة SQLite بجوار binaries. SQLite يعمل offline، وتحتاج الكتابات المتزامنة إلى معاملات قصيرة. لا توجد مزامنة أجهزة في الإصدار الحالي؛ تفاصيلها المستقبلية ضمن [خطة تطبيق الهاتف](docs/MOBILE_COMPANION_PLAN.md).

## واجهة Task 005

تحتوي `GenoCare.Desktop` الآن على Shell عربية RTL عبر `NavigationView` وصفحتي الأصناف والتشغيلات. الصفحات تستخدم Application use cases وDI ولا تتعامل مع EF مباشرة. تهيئة SQLite تتم عند بدء التطبيق في Local Application Data؛ عند فشلها تظهر رسالة عربية بدل فتح شاشة غير صالحة. اختبار GUI الفعلي يحتاج Windows ولا يثبت بمجرد compilation.

لإنشاء حزمة اختبار Windows x64 يدويًا استخدم workflow `Windows x64 test build` عبر `workflow_dispatch`. الناتج unpackaged self-contained artifact وليس إصدار إنتاج أو حزمة موقعة. راجع [دليل الاختبار اليدوي](docs/WINDOWS_MANUAL_TEST.md).
