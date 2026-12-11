# جاهزية خدمة GenoCare

المشروع `GenoCare.Api` هو نقطة بداية معزولة للمرحلة 7. يوفر حاليًا endpoint versioned لفحص الصحة وقدرات الخدمة فقط.

- `GET /api/v1/health`
- `GET /api/v1/capabilities`
- `GET /api/v1/sync/policy`

## اختبار محلي سريع

شغّل الخدمة على منفذ محلي ثم نفّذ:

```bash
curl --fail http://127.0.0.1:5187/api/v1/health
curl --fail http://127.0.0.1:5187/api/v1/capabilities
```

يجب أن يعيد endpoint الصحة `status: ok`، ويعرض endpoint القدرات اعتماد السياسة المؤقتة.

السياسة المؤقتة تعتمد API كمصدر حقيقة مركزي، ومفتاح API للهوية، وserver-wins للتعارض، وclient-operation-id لإعادة المحاولة. يجب استبدال مفتاح API بمزود هوية فعلي قبل الإنتاج.
