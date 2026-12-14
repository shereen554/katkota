> **أرشيف — قديم ومش مطابق للكود.** المرجع الحالي للفرونت: [FRONTEND_HANDOFF.md](../../FRONTEND_HANDOFF.md).

# دليل ربط الفرونت بالـ Ecommerce API

> **ابدأ من [FRONTEND_HANDOFF.md](FRONTEND_HANDOFF.md)** (7 ديسمبر 2026): فكرة المشروع، كل الـ endpoints الحالية، وسلاسل الاعتماد بينها. القسم 12 هنا قديم: Cart وAddresses وCheckout وOrders وVariants وStorefront وSHEIN وChat كلها منفذة دلوقتي.

آخر مراجعة: 9 نوفمبر 2026. هذا الدليل يغطي مسارات الحسابات والكتالوج الأساسية. مسارات الاختيارات ونسخ المنتجات موثقة في `PRODUCT_OPTIONS_API.md`. أمثلة البيانات توضيحية وليست حسابات أو معرّفات حقيقية.

## 1. إعداد الاتصال والقواعد المشتركة

- عنوان التشغيل المحلي الحالي: `http://localhost:5188`. استخدم عنوان السيرفر الفعلي عند النشر؛ localhost على جهاز الفرونت يشير إلى جهازه هو.
- أرسل `Content-Type: application/json` مع JSON body، و`Accept: application/json`.
- لتحديد لغة رسائل البيزنس والتحقق: `Accept-Language: ar` أو `en`؛ الافتراضي الإنجليزي (من 2026-11-24)، فلو الفرونت عايز عربي لازم يبعت `ar`.
- في الطلبات المحمية أرسل `Authorization: Bearer <accessToken>`.
- أسماء خصائص JSON بصيغة camelCase. معرّفات Company وBrand وCategory وProduct أرقام int، ومعرّفات User وRole تبقى GUID strings؛ استبدل كل `{id}` بالمعرّف الحقيقي بدون الأقواس.
- جميع GET وDELETE في هذا الدليل لا تحتاج body. تعيين وإزالة الأدوار لا يحتاجان body أيضًا.
- التاريخ ISO 8601 وحقول التدقيق تُسجل بتوقيت UTC. `updatedAt` قد تكون null قبل أول تعديل.
- القوائم تُرجع array مباشرة، وليس `{ data: ... }`، ولا يوجد pagination أو search حاليًا. النتيجة الفارغة `[]` مع 200.
- كل إدارة Roles / User Roles / Brands / Categories / Products متاحة لـ **Admin فقط، بما فيها GET**. صلاحية Admin تُراجع من قاعدة البيانات في كل طلب، والمستخدم يجب أن يكون نشطًا وغير مقفل.
- `PUT` في تعديل الكيانات يستبدل كل الحقول القابلة للتعديل: أرسل البيانات كاملة. حذف حقل اختياري من الطلب قد يعيده إلى null أو القيمة الافتراضية. لا يوجد PATCH.
- لا ترسل `id` أو حقول التدقيق أو `isDeleted` في body؛ يحددها السيرفر.
- حذف Brand/Category/Product هو soft delete؛ السجل يختفي من APIs ولا يُتاح تعديله بعدها. لا يوجد restore endpoint.
- `isActive: false` تعطيل وليس حذفًا؛ يظهر السجل في قوائم الإدارة. لا تعتبر `isActive` نشرًا مكتملًا للمنتج.
- `logoUrl` و`imageUrl` روابط موجودة بالفعل، وليس ملفات أو Base64. لا توجد API رفع ملفات حاليًا.

## 2. Authentication

### POST `/api/auth/register` — إنشاء حساب عميل

**الاستخدام:** إرسال نموذج التسجيل. متاح بدون token. يعيّن Customer تلقائيًا؛ لا يقبل اختيار role من الفرونت، ولا يسجّل الدخول تلقائيًا.

```json
{
  "fullName": "أحمد محمد",
  "email": "customer@example.com",
  "password": "ExamplePass123",
  "confirmPassword": "ExamplePass123"
}
```

كل الحقول مطلوبة. fullName حتى 150 حرفًا، email بريد صحيح حتى 256 حرفًا وفريد. password من 8 إلى 128 حرفًا وتشمل حرفًا إنجليزيًا كبيرًا وصغيرًا ورقمًا. confirmPassword يجب أن تطابقها.

**201 response** — نفس شكل مستخدم `/me`:

```json
{
  "id": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  "fullName": "أحمد محمد",
  "email": "customer@example.com",
  "roles": ["Customer"]
}
```

**الأخطاء:** 400 validation أو `registration_failed` عند فشل إنشاء الحساب (مثل بريد مستخدم بالفعل). 500 مع `registration_failed` إذا فشل تعيين الدور. بعد النجاح انتقل لتسجيل الدخول.

### POST `/api/auth/login` — تسجيل الدخول

**الاستخدام:** تسجيل دخول العميل أو المسؤول بنفس الـ endpoint. متاح بدون token.

```json
{ "email": "customer@example.com", "password": "ExamplePass123" }
```

email مطلوب وبصيغة صحيحة، password مطلوبة.

**200 response** — مثال توضيحي لشكل التوكن:

```json
{
  "tokenType": "Bearer",
  "accessToken": "<jwt-access-token>",
  "expiresIn": 900,
  "refreshToken": "<opaque-refresh-token>"
}
```

استخدم قيمة `expiresIn` الفعلية بالثواني. توكن الدخول **JWT** صالح لمدة 15 دقيقة، وتوكن التجديد منفصل وصالح لمدة 7 أيام ويُستخدم مرة واحدة. استخدم `/me` لجلب بيانات المستخدم والأدوار الحالية.

**الأخطاء:** 400 validation؛ 401 مع `invalid_credentials` عند بيانات خاطئة، حساب غير نشط/مقفل، أو عدم اكتمال تسجيل الدخول. الحسابات التي فُعّل لها 2FA لا يدعم هذا المسار تسجيل دخولها حاليًا. المحاولات الخاطئة تُحسب في قفل Identity.

### POST `/api/auth/refresh` — تجديد التوكن

**الاستخدام:** عند انتهاء access token. لا يتطلب Authorization header؛ يتطلب refresh token في body.

```json
{ "refreshToken": "<refreshToken-from-login>" }
```

**200:** نفس شكل استجابة login؛ استبدل بيانات التوكن المخزنة بالقيم الجديدة. **400:** refreshToken مفقودة. **401:** غير صالحة/منتهية أو الحساب غير مسموح له بالتجديد. عند فشل التجديد أعد المستخدم لتسجيل الدخول. اجمع محاولات التجديد المتزامنة في طلب واحد ولا تدخل في حلقة إعادة طلب بلا نهاية.

### GET `/api/auth/me` — المستخدم الحالي

**الاستخدام:** بعد login، أو عند استعادة جلسة محفوظة، للحصول على الاسم والإيميل والأدوار. متاح لأي مستخدم بتوكن صالح.

**200:** شكل استجابة register أعلاه، مع الأدوار الحالية، وكمان `companies`: الشركات اللي المستخدم تبعها، كل واحدة فيها `id` و`name` و`isActive`. القائمة فاضية للعميل، وغالبًا فاضية للأدمن. مستخدم الشركة بيستخدم `companies[].id` كـ `companyId` في كل مسارات `/api/companies/{companyId}/...`، ولو عنده أكتر من شركة اعرض له شاشة يختار منها. الشركة غير النشطة بتظهر بس مايقدرش يديرها. **401:** التوكن مفقود/غير صالح، أو المستخدم غير موجود/غير نشط.

**تسجيل الخروج:** لا يوجد logout endpoint؛ امسح التوكنات وحالة المستخدم من الفرونت. هذا لا يلغي فورًا نسخة access token موجودة بالفعل، بل تنتهي بانتهاء صلاحيتها.

## 3. Roles — إدارة الأدوار

كل العمليات التالية Admin فقط. إنشاء دور جديد لا ينشئ تلقائيًا صلاحيات أو شاشة له؛ APIs الحالية تستخدم سياسة Admin المحددة في السيرفر.

**Role object:**

```json
{ "id": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb", "name": "Support" }
```

**Create/update body:** `{"name":"Support"}`. الاسم مطلوب، لا يتجاوز 256 حرفًا، ويجب ألا يكرر دورًا موجودًا.

| Method + URL | الوظيفة للفرونت | المدخلات | النجاح | الأخطاء الخاصة |
| --- | --- | --- | --- | --- |
| GET `/api/roles` | ملء قائمة الأدوار المتاحة أو جدول الإدارة | لا شيء | 200: array من Role objects مرتبة بالاسم | أخطاء الوصول المشتركة |
| GET `/api/roles/{roleId}` | تحميل دور لعرضه أو فتح نموذج تعديله | roleId في المسار | 200: Role object | 404 `role_not_found` |
| POST `/api/roles` | إنشاء دور جديد | name في JSON | 201: Role object + Location header | 400 validation/`role_operation_failed`، 409 `duplicate_role` |
| PUT `/api/roles/{roleId}` | تغيير اسم دور مخصص | roleId + name في JSON | 200: Role object | 404، 400، 409 `duplicate_role` أو `system_role` |
| DELETE `/api/roles/{roleId}` | حذف دور مخصص غير معيّن لمستخدمين | roleId | 204 بدون body | 404، 400 `role_operation_failed`، 409 `system_role` أو `role_in_use` |

لا يمكن تغيير اسم أو حذف Admin وCustomer. أزل تعيينات الدور أولًا قبل حذفه. حذف Role حذف فعلي بخلاف حذف بيانات الكتالوج.

## 4. User Roles — تعيين الأدوار لمستخدم

كل العمليات Admin فقط. `userId` هو GUID المستخدم وليس البريد الإلكتروني. لا توجد API عرض/بحث جميع المستخدمين حاليًا؛ يجب توفير userId من مصدر متاح، مثل نتيجة التسجيل.

| Method + URL | الوظيفة | المدخلات | النجاح | الأخطاء الخاصة |
| --- | --- | --- | --- | --- |
| GET `/api/users/{userId}/roles` | عرض الأدوار الحالية للمستخدم | userId في المسار | 200: array من `{id,name}` | 404 `user_not_found` |
| PUT `/api/users/{userId}/roles/{roleId}` | إضافة دور إلى المستخدم مع الاحتفاظ بأدواره الأخرى | userId وroleId؛ بدون body | 204 حتى لو الدور معيّن بالفعل | 404 `user_not_found`/`role_not_found`، 400 `role_operation_failed` |
| DELETE `/api/users/{userId}/roles/{roleId}` | إزالة هذا الدور فقط من المستخدم | userId وroleId؛ بدون body | 204 حتى لو التعيين غير موجود | 404، 400 `role_operation_failed`، 409 `last_admin` |

لا يمكن إزالة آخر مسؤول نشط. هذه APIs لا تحذف المستخدم نفسه. بعد التغيير أعد تحميل أدواره. refresh/login يعيد إنشاء claims للتوكن؛ صلاحية إدارة النظام تُراجع مباشرة من قاعدة البيانات حتى مع توكن قديم.

## 5. Companies — الشركات

كل العمليات Admin فقط. Company واحدة يمكن أن تحتوي أكثر من Brand. قائمة الشركات تُستخدم لاختيار `companyId` عند إنشاء أو تعديل Brand.

**Body للإضافة والتعديل:**

```json
{
  "name": "Example Company",
  "logoUrl": "https://example.com/company.png",
  "description": "وصف الشركة",
  "website": "https://example.com",
  "isActive": true
}
```

`name` مطلوب (حتى 200 حرف) وفريد بين الشركات غير المحذوفة. `logoUrl` و`website` روابط صحيحة اختيارية حتى 1000 و500 حرف على الترتيب. `description` اختياري، و`isActive` افتراضي true. PUT يستبدل كل الحقول القابلة للتعديل.

**Company response** يحتوي `id`, `name`, `logoUrl`, `description`, `website`, `isActive`, `createdAt`, `updatedAt`؛ `updatedAt` قد تكون null.

| Method + URL | الوظيفة | المدخلات | النجاح | الأخطاء الخاصة |
| --- | --- | --- | --- | --- |
| GET `/api/companies` | عرض الشركات لاختيارها في نموذج Brand | لا شيء | 200: array من Company responses | أخطاء الوصول المشتركة |
| GET `/api/companies/{companyId}` | تحميل تفاصيل الشركة للتعديل | companyId | 200: Company response | 404 `company_not_found` |
| POST `/api/companies` | إنشاء شركة | body أعلاه | 201: Company response + Location | 400 validation، 409 `duplicate_company` |
| PUT `/api/companies/{companyId}` | تعديل الشركة أو تعطيلها | companyId + body كامل | 200: Company response | 404، 400، 409 `duplicate_company` |
| DELETE `/api/companies/{companyId}` | حذف منطقي للشركة | companyId | 204 بدون body | 404، 409 `company_in_use` مع وجود Brands غير محذوفة |

القائمة تشمل غير النشط، مرتبة بالاسم ثم id، وتستبعد المحذوف. حذف الشركة لا يحذف Brands التابعة لها؛ انقلها أو احذفها أولًا، أو عطّل الشركة. يمكن إعادة استخدام اسم شركة حُذفت منطقيًا.

## 6. Brands — العلامات التجارية

كل العمليات Admin فقط. Company تحتوي عدة Brands، وكل Brand تتبع Company واحدة.

**Body للإضافة والتعديل:**

```json
{
  "name": "Example Brand",
  "companyId": 1,
  "logoUrl": "https://example.com/logo.png",
  "description": "وصف العلامة التجارية",
  "isActive": true
}
```

| الحقل | مطلوب؟ | المعنى والقواعد |
| --- | --- | --- |
| name | نعم | حتى 200 حرف؛ يتم حذف المسافات من البداية والنهاية؛ فريد داخل نفس الشركة بين السجلات غير المحذوفة |
| companyId | نعم | رقم شركة موجودة وغير محذوفة؛ يمكن تغييرها في PUT |
| logoUrl | لا | URL صحيح حتى 1000 حرف أو null؛ ليس رفع صورة |
| description | لا | وصف أو null |
| isActive | لا | boolean؛ الافتراضي true |

**Brand response** — مثال:

```json
{
  "id": 2,
  "name": "Example Brand",
  "logoUrl": "https://example.com/logo.png",
  "description": "وصف العلامة التجارية",
  "companyId": 1,
  "isActive": true,
  "createdAt": "2026-09-18T12:00:00Z",
  "updatedAt": null
}
```

| Method + URL | الوظيفة | المدخلات | النجاح | الأخطاء الخاصة |
| --- | --- | --- | --- | --- |
| GET `/api/brands` | جدول العلامات التجارية، أو خيارات العلامة في نموذج المنتج | query اختياري `companyId` لفلترة شركة واحدة | 200: array من Brand responses | 400 عند integer query غير صالح |
| GET `/api/brands/{brandId}` | تحميل تفاصيل العلامة للتعديل | brandId | 200: Brand response | 404 `brand_not_found` |
| POST `/api/brands` | إنشاء علامة تحت شركة موجودة | body أعلاه | 201: Brand response + Location | 400 validation/`invalid_company`، 409 `duplicate_brand` |
| PUT `/api/brands/{brandId}` | تعديل البيانات أو تغيير الشركة أو التعطيل | brandId + body كامل | 200: Brand response | 404، 400، 409 مثل الإضافة |
| DELETE `/api/brands/{brandId}` | حذف منطقي للعلامة | brandId | 204 بدون body | 404، 409 `brand_in_use` عند وجود منتجات غير محذوفة |

مثال فلترة: `/api/brands?companyId=1`. يرجع [] إذا لا توجد نتائج؛ لا يفحص وجود الشركة كطلب تفاصيل منفصل. القوائم تشمل غير النشط، ومرتبة بالاسم ثم id. يجوز تكرار الاسم في شركتين مختلفتين. استخدم `/api/companies` لعرض الشركات واختيار `companyId`.

## 7. Categories — التصنيفات

كل العمليات Admin فقط. قائمة التصنيفات مسطحة؛ ابنِ الشجرة باستخدام `parentCategoryId`، وليس children array من السيرفر.

**Body للإضافة والتعديل:**

```json
{
  "name": "إلكترونيات",
  "slug": "electronics",
  "description": "أجهزة وإكسسوارات",
  "imageUrl": "https://example.com/category.png",
  "parentCategoryId": null,
  "isActive": true
}
```

| الحقل | مطلوب؟ | المعنى والقواعد |
| --- | --- | --- |
| name | نعم | اسم التصنيف حتى 200 حرف |
| slug | نعم | معرّف نصي حتى 220 حرفًا؛ حروف/أرقام تفصلها شرطات؛ بدون مسافات، فريد بين التصنيفات غير المحذوفة، يُخزن lowercase |
| description | لا | وصف أو null |
| imageUrl | لا | URL صحيح حتى 1000 حرف أو null |
| parentCategoryId | لا | null للتصنيف الرئيسي، أو رقم تصنيف موجود وغير محذوف للفرعي |
| isActive | لا | boolean؛ الافتراضي true |

**Category response:**

```json
{
  "id": 3,
  "name": "إلكترونيات",
  "slug": "electronics",
  "description": "أجهزة وإكسسوارات",
  "imageUrl": "https://example.com/category.png",
  "parentCategoryId": null,
  "isActive": true,
  "createdAt": "2026-09-18T12:00:00Z",
  "updatedAt": null
}
```

| Method + URL | الوظيفة | المدخلات | النجاح | الأخطاء الخاصة |
| --- | --- | --- | --- | --- |
| GET `/api/categories` | جدول/شجرة التصنيفات وخيارات اختيار Category للمنتج | لا query مخصص حاليًا | 200: array من Category responses | أخطاء الوصول المشتركة |
| GET `/api/categories/{categoryId}` | تحميل التصنيف للتفاصيل/التعديل | categoryId | 200: Category response | 404 `category_not_found` |
| POST `/api/categories` | إنشاء تصنيف رئيسي أو فرعي | body أعلاه | 201: Category response + Location | 400 validation/`invalid_parent`/`category_cycle`، 409 `duplicate_slug` |
| PUT `/api/categories/{categoryId}` | تعديل البيانات/الأب أو التعطيل | categoryId + body كامل | 200: Category response | 404، 400، 409 مثل الإضافة |
| DELETE `/api/categories/{categoryId}` | حذف منطقي للتصنيف | categoryId | 204 بدون body | 404، 409 `category_in_use` لو فيه تصنيفات فرعية أو منتجات غير محذوفة |

لا تسمح باختيار التصنيف نفسه أو أحد أحفاده كأب؛ السيرفر يمنع الدورات. القوائم تشمل غير النشط ومرتبة بالاسم ثم id. الاسم نفسه ليس عليه قيد uniqueness؛ الـ slug هو الفريد.

## 8. Products — المنتجات

كل العمليات Admin فقط. هذه بيانات المنتج الأساسية؛ لا تحتوي على سعر أو مخزون أو خيارات أو صور مضمّنة.

**Body للإضافة والتعديل:**

```json
{
  "name": "هاتف جديد",
  "slug": "new-phone",
  "shortDescription": "هاتف ذكي",
  "description": "تفاصيل المنتج",
  "categoryId": 3,
  "brandId": 2,
  "isActive": true,
  "isFeatured": false
}
```

| الحقل | مطلوب؟ | المعنى والقواعد |
| --- | --- | --- |
| name | نعم | اسم حتى 250 حرفًا |
| slug | نعم | حتى 280 حرفًا؛ حروف/أرقام وشرطات بدون مسافات؛ فريد بين المنتجات غير المحذوفة ويُخزن lowercase |
| shortDescription | لا | وصف مختصر حتى 1000 حرف أو null |
| description | لا | وصف تفصيلي أو null |
| categoryId | نعم | رقم تصنيف موجود وغير محذوف |
| brandId | نعم | رقم علامة موجودة وغير محذوفة |
| isActive | لا | boolean؛ الافتراضي true |
| isFeatured | لا | تمييز المنتج؛ boolean افتراضي false |

**Product response:**

```json
{
  "id": "44444444-4444-4444-4444-444444444444",
  "name": "هاتف جديد",
  "slug": "new-phone",
  "shortDescription": "هاتف ذكي",
  "description": "تفاصيل المنتج",
  "brandId": 2,
  "categoryId": 3,
  "isActive": true,
  "isFeatured": false,
  "createdAt": "2026-09-18T12:00:00Z",
  "updatedAt": null
}
```

| Method + URL | الوظيفة | المدخلات | النجاح | الأخطاء الخاصة |
| --- | --- | --- | --- | --- |
| GET `/api/products` | عرض جدول إدارة المنتجات | query اختياري `categoryId` | 200: array من Product responses | 400 عند integer query غير صالح |
| GET `/api/products/{productId}` | تحميل بيانات منتج للتعديل | productId | 200: Product response | 404 `product_not_found` |
| POST `/api/products` | إنشاء منتج وربطه بالعلامة والتصنيف | body أعلاه | 201: Product response + Location | 400 validation/`invalid_category`/`invalid_brand`، 409 `duplicate_slug` |
| PUT `/api/products/{productId}` | تعديل المنتج بما فيه إعادة ربطه بتصنيف/علامة أخرى | productId + body كامل | 200: Product response | 404، 400، 409 مثل الإضافة |
| DELETE `/api/products/{productId}` | حذف منطقي للمنتج | productId | 204 بدون body | 404، 409 `product_in_use` عند وجود Variants أو صور غير محذوفة |

`/api/products?categoryId=3` يعرض المنتجات المرتبطة مباشرة بهذا التصنيف؛ لا يشمل منتجات تصنيفاته الفرعية تلقائيًا. القوائم تشمل غير النشط ومرتبة بالاسم ثم id. اسم التصنيف والعلامة غير مضمنين في الاستجابة؛ اربط المعرّفات بقوائم categories وbrands لعرض الأسماء.

لا يوجد assign-category endpoint منفصل: غيّر `categoryId` في PUT مع بقية البيانات. السعر والمخزون وSKU تخص ProductVariant في تصميم البيزنس، ولم تُنفذ APIs إدارتها بعد. النظام الحالي يسمح بإنشاء المنتج قبل إضافة Variant؛ هذا لا يعني أنه جاهز للبيع أو النشر.

## 9. System — فحص التشغيل

### GET `/api/system/ping`

متاح بدون توكن. يفحص أن الـ API يرد، وليس جاهزية قاعدة البيانات.

**200:**

```json
{ "message": "Ecommerce API is running.", "utc": "2026-09-18T12:00:00Z" }
```

### GET `/api/system/database`

متاح بدون توكن. يفحص إمكانية الاتصال بقاعدة البيانات، ولا يضمن أن كل وظائف النظام مكتملة.

**200:**

```json
{ "connected": true, "provider": "Microsoft.EntityFrameworkCore.SqlServer" }
```

**503 عند تعذر الاتصال:**

```json
{ "connected": false, "message": "API is running, but SQL Server connection/database is not ready." }
```

## 10. التعامل مع الاستجابات والأخطاء

| HTTP status | تصرف الفرونت |
| --- | --- |
| 200 | اقرأ JSON وحدّث العرض |
| 201 | العنصر اتعمل؛ اقرأ JSON وخزّن id أو أعد تحميل القائمة |
| 204 | نجاح بدون body؛ لا تستدعِ response.json()؛ حدّث القائمة محليًا أو أعد تحميلها |
| 400 | اعرض أخطاء الحقول أو message؛ لا تكرر نفس الطلب تلقائيًا |
| 401 | التحقق غير ناجح؛ مع جلسة منتهية حاول refresh مرة ثم أعد تسجيل الدخول عند الفشل |
| 403 | المستخدم لا يملك الصلاحية؛ اعرض منع الوصول؛ refresh لا يمنحه Admin |
| 404 | العنصر غير موجود/محذوف أو المسار غير مطابق؛ حدّث القائمة |
| 409 | تعارض مثل اسم مكرر أو ارتباط يمنع الحذف؛ اعرض رسالة توضح المطلوب |
| 500 / 503 | خطأ سيرفر/خدمة؛ اعرض رسالة مناسبة ولا تفترض نجاح عملية التعديل |

**شكل كل الأخطاء** (من 2026-11-24): كل الـ 4xx والـ 5xx بترجع بنفس الشكل، حتى 401 و403 و404 و429 و500:

```json
{
  "code": "validation_failed",
  "message": "فيه حقول مش صحيحة. راجع قائمة errors.",
  "traceId": "<request-trace-id>",
  "errors": [ { "field": "name", "message": "أدخل اسم العلامة التجارية." } ]
}
```

- `code` ثابت ومش بيتترجم، استخدمه في الكود. `message` للعرض بلغة `Accept-Language`.
- `errors` قائمة. `field` هو اسم الحقل في الـ JSON اللي بعته (camelCase)، أو `null` لو المشكلة في الـ body كله. والقائمة فاضية لو الخطأ مش متعلق بحقل.
- خطأ قاعدة بيزنس، مثلاً 409: `{ "code": "brand_in_use", "message": "...", "traceId": "...", "errors": [] }`.
- `retryAfterSeconds` بيظهر مع 429 بس.

الشرح الكامل وقائمة كل الأكواد في ERRORS_API.md. ID غير صالح في الـ path ممكن يرجّع 404 `not_found` بسبب route constraint، وفي الـ query أو الـ body بيرجّع 400.

## 11. مثال JavaScript للربط

هذا مثال استدعاء API، وليس إضافة frontend للمشروع. مرّر accessToken من آلية إدارة الجلسة الخاصة بتطبيقك. المثال لا ينفذ refresh تلقائيًا.

```javascript
const baseUrl = "http://localhost:5188";

async function api(path, { method = "GET", body, token, language = "ar" } = {}) {
  const headers = { Accept: "application/json", "Accept-Language": language };
  if (body !== undefined) headers["Content-Type"] = "application/json";
  if (token) headers.Authorization = `Bearer ${token}`;
  const response = await fetch(`${baseUrl}${path}`, {
    method,
    headers,
    body: body === undefined ? undefined : JSON.stringify(body)
  });
  const raw = await response.text();
  let data = null;
  if (raw) {
    try { data = JSON.parse(raw); } catch { data = { message: raw }; }
  }
  if (!response.ok) {
    const error = new Error(data?.message ?? data?.title ?? `HTTP ${response.status}`);
    error.status = response.status;
    error.details = data;
    throw error;
  }
  return data; // null for 204
}

// تسجيل الدخول ثم تحميل بيانات المستخدم وصلاحياته
const session = await api("/api/auth/login", {
  method: "POST", body: { email: "customer@example.com", password: "ExamplePass123" }
});
const user = await api("/api/auth/me", { token: session.accessToken });
// استدعاءات الإدارة التالية تتطلب أن user يمتلك Admin بالفعل.
```

## 12. ترتيب ربط الشاشات وحدود التنفيذ

1. Login → حفظ بيانات الجلسة → `/me` لمعرفة المستخدم والأدوار.
2. إدارة Company أولًا عبر `/api/companies`، ثم استخدم `id` الراجع كـ `companyId` في نموذج Brand.
3. إدارة Category تستخدم نفس قائمتها لاختيار التصنيف الأب.
4. نموذج Product يحمّل Brands وCategories، ثم يرسل BrandId وCategoryId عند الحفظ.
5. Role assignment يحتاج userId معلوم؛ Users listing/search غير منفذة.

لا توجد حاليًا APIs عامة لتصفح العميل للمنتجات، أو إدارة Attributes / Variants / Images، أو Cart / Checkout / Orders / Payments. لا توجد صفحات Razor؛ روابط `/Account/...` القديمة ليست endpoints حالية. دعم اللغة هنا لرسائل API؛ أسماء ووصف الكتالوج تُخزن بقيمة واحدة ولا تُترجم تلقائيًا.

مرجع البيزنس: [Notion PRD](https://app.notion.com/p/Ecommerce-Business-Product-Requirements-3dffabe142b081778460eb1506e87f13). تسجيل الدخول يستخدم JWT كما يطلب المستند، وتوجد إدارة متقدمة للأدوار أُضيفت بطلب صريح؛ هذا الدليل يصف ما يعمل حاليًا.

Swagger UI متاح في **Development فقط** على `/swagger`، ويعرض وصف العمليات والمدخلات وأمثلة الطلبات والاستجابات وزر Authorize. ملف OpenAPI على `/openapi/v1.json`. في Authorize ألصق accessToken فقط بدون كلمة Bearer. تشغيل localhost بدون launch profile قد يكون Production؛ راجع أمر التشغيل في README. إخفاء أزرار الإدارة في الفرونت لتحسين تجربة المستخدم فقط؛ السيرفر يفرض الصلاحيات فعليًا.
