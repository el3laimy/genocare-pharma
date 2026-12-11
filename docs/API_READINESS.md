# جاهزية خدمة GenoCare

المشروع `GenoCare.Api` هو نقطة بداية معزولة للمرحلة 7. يوفر endpoints versioned لفحص الصحة والسياسة ومسودة الفاتورة.

- `GET /api/v1/health`
- `GET /api/v1/capabilities`
- `GET /api/v1/sync/policy`
- `GET /api/v1/products?q=...` مع `X-Api-Key`
- `POST /api/v1/drafts` مع `X-Api-Key` و`X-Client-Operation-Id`
- `GET /api/v1/outbox/{clientOperationId}`

## اختبار محلي سريع

شغّل الخدمة على منفذ محلي ثم نفّذ:

```bash
curl --fail http://127.0.0.1:5187/api/v1/health
curl --fail http://127.0.0.1:5187/api/v1/capabilities
curl --fail http://127.0.0.1:5187/api/v1/sync/policy
```

يجب أن يعيد endpoint الصحة `status: ok`، ويعرض endpoint القدرات اعتماد السياسة المؤقتة.
يعرض endpoint القدرات أيضًا `storageMode: temporary-file` و`productionReady: false` حتى تكتمل قاعدة البيانات المركزية والهوية الإنتاجية.

السياسة المؤقتة تعتمد API كمصدر حقيقة مركزي، ومفتاح API للهوية، وserver-wins للتعارض، وclient-operation-id لإعادة المحاولة. يقرأ المفتاح من `GENOCARE_API_KEY` ويستخدم `dev-only-key` محليًا عند غيابه. يجب استبداله بمزود هوية فعلي قبل الإنتاج، ويرفض التطبيق البدء في بيئة `Production` عند استخدام المفتاح الافتراضي.

تُحفظ عمليات المسودة مؤقتًا في ملف `data/outbox.json` داخل مجلد بيانات الخدمة. هذا يثبت العقد وسلوك التكرار عبر إعادة تشغيل العملية، لكنه لا يحقق بعد تخزينًا مركزيًا متعدد النسخ. يجب ترحيله إلى قاعدة بيانات مركزية وإضافة عامل مزامنة قبل الإنتاج.

## Smoke test محلي

بعد تشغيل الخدمة مع `GENOCARE_API_KEY` مضبوط، يمكن التحقق من المسار الأساسي:

```bash
curl --fail http://127.0.0.1:5187/api/v1/health
curl --fail -H 'X-Api-Key: $GENOCARE_API_KEY' http://127.0.0.1:5187/api/v1/products
curl --fail -H 'X-Api-Key: $GENOCARE_API_KEY' \
  -H 'X-Client-Operation-Id: smoke-op' \
  -H 'Content-Type: application/json' \
  -d '{"customerId":"smoke-customer","lines":[]}' \
  http://127.0.0.1:5187/api/v1/drafts
```

## بوابة التخزين المركزي

قبل رفع `productionReady` يجب تنفيذ العناصر التالية معًا:

1. قاعدة مشتركة لمخزن الكتالوج وOutbox وAudit بدل ملفات `data/*.json`.
2. معاملات idempotent وفهرس فريد على `ClientOperationId`.
3. ترحيل واختبار الاستعادة مع نسخة احتياطية.
4. عامل مزامنة قابل للاستئناف مع حالات `Pending` و`Sent` و`Failed` و`Conflict`.
5. اختبار جهازين متزامنين وانقطاع الشبكة قبل اعتماد الهاتف.
