# عميل الهاتف التجريبي

يحتوي `GenoCare.MobileClient` على عميل HTTP typed لعقود المرحلة 7 الحالية.

- `ListPickTasksAsync` لاستعادة طابور التجهيز.
- `ListProductsAsync` لقراءة الكتالوج من API.
- `SendScanAsync` لإرسال المسح مع `X-Client-Operation-Id`.
- `MobileOutboxStore` لحفظ المسح دون اتصال ثم تفريغه عند عودة الشبكة.

العميل لا يخصم المخزون ولا يعتمد الفاتورة. مفتاح API مؤقت ويجب استبداله بجلسة هوية فعلية قبل الاستخدام الإنتاجي.
