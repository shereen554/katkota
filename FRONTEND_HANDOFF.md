# دليل الفرونت الشامل

> آخر تحديث: 13 ديسمبر 2026، من الكود الحالي.
> **الملف ده هو المرجع الوحيد للفرونت**: فكرة المشروع، كل الـ Endpoints، الـ Bodies، قواعد الحقول، الأخطاء، وإزاي الـ APIs بتعتمد على بعض.
> Swagger (في Development بس): `/swagger`، وملف OpenAPI: `/openapi/v1.json`.

## المحتويات

1. فكرة المشروع والأدوار
2. قواعد عامة لكل الـ requests
3. الأخطاء وإزاي تتعامل معاها
4. خريطة البيانات
5. Auth والحساب
6. المتجر للعميل (من غير login)
7. العميل: السلة
8. العميل: العناوين
9. العميل: الطلبات
10. العميل: طلبات SHEIN
11. الشات والإشعارات
12. لوحة الشركة (Company)
13. لوحة الأدمن
14. سلاسل الاعتماد
15. Enums
16. كل أكواد الأخطاء
17. الحاجات اللي مش موجودة لسه
18. حسابات الديمو

---

## 1. فكرة المشروع والأدوار

متجر إلكتروني **Marketplace** فيه أكتر من **شركة (Company)** بتبيع نفس المنتجات بأسعار مختلفة، وكمان خدمة **طلبات SHEIN**.

- **الأدمن** بيبني الكتالوج: شركات، تصنيفات، براندات، منتجات، اختيارات (لون/مقاس)، ونُسخ المنتج (Variants).
- **الشركة** (أو الأدمن نيابة عنها) بتحط **عرضها (Offer)** لكل Variant: السعر والمخزون والخصم.
- **العميل** بيتصفح، يختار Variant + الشركة اللي هيشتري منها، يحط في السلة، يختار عنوان، ويعمل Checkout ← **Order واحد** (دفع عند الاستلام).
- الـ Order بيتقسم داخليًا لـ **Parts** (جزء لكل شركة). كل شركة تجهّز جزءها وتبعته **لمخزننا**، والأدمن يستلم كل الأجزاء ويشحن **طرد واحد** للعميل.
- لو منتج فيه مشكلة، العميل يقرر: **يستنى** أو **يشيله**.
- **SHEIN**: العميل يبعت لينك منتج ← الأدمن يبعت عرض سعر ← العميل يقبل ويدفع عربون ← الأدمن يجمع الطلبات في **Batch** ويطلبها ← توصل ← تتسلم.
- فيه **شات** بين العميل والأدمن على كل Order وكل طلب SHEIN، و**إشعارات** داخل التطبيق.

### الأدوار

| الدور | بيعمل إيه |
| --- | --- |
| Anonymous | يتصفح المنتجات، يشوف المحافظات ودول SHEIN، يسجل حساب |
| Customer | السلة، العناوين، الطلبات، SHEIN، الشات |
| Company | البراندات بتاعته، الـ Offers، تجهيز أجزاء الطلبات |
| Admin | كل حاجة، ويقدر يفتح مسارات أي شركة |
| أي حد عامل login | الإشعارات و `/api/auth/me` |

**المسارات حسب الدور:**

- Anonymous: `/api/storefront/*`، `/api/delivery`، `/api/shein/countries`، `/api/auth/*`
- Customer: `/api/cart`، `/api/addresses`، `/api/orders`، `/api/shein/requests`، `/api/conversations`
- Company: `/api/companies/{companyId}/...`
- Admin: `/api/admin/*` + مسارات الكتالوج + مسارات أي شركة

> الصلاحية بتتراجع من الداتابيز في **كل request** (المستخدم لازم يكون نشط ومش مقفول). Customer بيفتح مسار Admin ← `403`. إخفاء الأزرار في الفرونت للشكل بس.

---

## 2. قواعد عامة لكل الـ requests

| الموضوع | القاعدة |
| --- | --- |
| Base URL | محلي `http://localhost:5188`، وعلى السيرفر الدومين الحقيقي |
| أسماء الحقول | camelCase |
| Enums | بتتبعت وترجع **بالاسم** كـ string، زي `"Pending"` |
| التواريخ | ISO 8601 بتوقيت UTC |
| الفلوس | بحد أقصى رقمين عشريين |
| الصور | صور المنتجات **بتترفع كملف** على السيرفر (قسم 13.1). باقي الصور (لوجو، تصنيف، SHEIN، شات) لينكات https |

**Headers:**

```http
Content-Type: application/json
Accept: application/json
Accept-Language: ar          (أو en — الافتراضي إنجليزي)
Authorization: Bearer <accessToken>   (في المسارات المحمية)
```

**أنواع الـ IDs:**

- **int**: Company, Brand, Category, Product, DeliveryZone, SheinCountry, SheinRequest, SheinBatch.
- **GUID string**: User, Role, Attribute, AttributeValue, Variant, CartItem, Address, Order, OrderItem, OrderPart, Notification, Conversation.

**القوائم والـ Paging:**

- بترجع **array مباشرة** (مش `{data: ...}`). النتيجة الفاضية `[]` مع 200.
- اللي فيه paging بياخد `page` (من 1) و `pageSize` (من 1 لـ 100، الافتراضي 20). لو رجع أقل من `pageSize` يبقى دي آخر صفحة.
- **Total count:** في قائمة المتجر (`/api/storefront/products`) وقائمة المستخدمين للأدمن (`/api/admin/users`) وقائمة المنتجات للأدمن (`/api/products`) بس، العدد الكلي بيرجع في header اسمه `X-Total-Count`. باقي القوائم من غيره.
- **البحث في كل القوائم** (المتجر، التصنيفات، المنتجات، منتجات الشركة، المستخدمين، الطلبات، المحادثات) بيتجاهل اختلاف الحروف: أ/إ/آ زي ا، ى/ئ زي ي، ة زي ه، ؤ زي و، التشكيل والتطويل، الأرقام العربي (٠١٢) زي (012)، والحروف الكبيرة والصغيرة. ولو كتبت أكتر من كلمة، كل كلمة لازم تكون موجودة بأي ترتيب ("شاشة 55" بتلاقي "شاشة سامسونج 55 بوصة"). مش محتاج تعمل أي تطبيع في الفرونت، ابعت النص زي ما المستخدم كتبه.

**PUT والحذف:**

- PUT **بيستبدل كل الحقول**: ابعت الـ object كامل. الحقل الاختياري اللي مش هتبعته هيرجع null أو الـ default. مفيش PATCH.
- متبعتش `id` ولا `createdAt` ولا `isDeleted` في الـ body.
- الكتالوج والعناوين soft delete: السجل بيختفي ومفيش restore. `isActive: false` تعطيل مش حذف.

**أكواد النجاح:**

| الكود | المعنى |
| --- | --- |
| 200 | نجاح، فيه body |
| 201 | اتعمل، فيه body (وغالبًا Location header) |
| 204 | نجاح **من غير body**: متعملش `response.json()` |

### مثال fetch helper

```javascript
const baseUrl = "http://localhost:5188";

async function api(path, { method = "GET", body, token, lang = "ar" } = {}) {
  const headers = { Accept: "application/json", "Accept-Language": lang };
  if (body !== undefined) headers["Content-Type"] = "application/json";
  if (token) headers.Authorization = `Bearer ${token}`;

  const res = await fetch(baseUrl + path, {
    method, headers,
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  const raw = await res.text();
  const data = raw ? JSON.parse(raw) : null;   // null مع 204
  if (!res.ok) {
    const err = new Error(data?.message ?? `HTTP ${res.status}`);
    err.status = res.status;
    err.code = data?.code;
    err.fieldErrors = data?.errors ?? [];
    throw err;
  }
  return data;
}

// لو محتاج headers زي X-Total-Count أو X-Did-You-Mean:
async function apiWithHeaders(path, { lang = "ar", token } = {}) {
  const headers = { Accept: "application/json", "Accept-Language": lang };
  if (token) headers.Authorization = `Bearer ${token}`;
  const res = await fetch(baseUrl + path, { headers });
  const data = await res.json();
  if (!res.ok) throw Object.assign(new Error(data.message), { status: res.status, code: data.code });
  const dym = res.headers.get("X-Did-You-Mean");
  return {
    data,
    total: Number(res.headers.get("X-Total-Count") ?? 0),
    didYouMean: dym ? decodeURIComponent(dym) : null,
  };
}
```

**Swagger:** في Authorize الصق الـ accessToken بس من غير كلمة Bearer.

---

## 3. الأخطاء وإزاي تتعامل معاها

كل الأخطاء (4xx و 5xx) ليها نفس الشكل:

```json
{
  "code": "validation_failed",
  "message": "فيه حقول مش صحيحة. راجع قائمة errors.",
  "traceId": "0HNQ9FU2CLM6M:00000001",
  "errors": [
    { "field": "phone", "message": "أدخل رقم موبايل صحيح." }
  ]
}
```

| الحقل | المعنى |
| --- | --- |
| `code` | ثابت ومش بيتترجم ← استخدمه في الكود |
| `message` | للعرض، بلغة `Accept-Language` |
| `traceId` | نفس الـ `X-Trace-Id` header، ابعته للدعم |
| `errors` | أخطاء الحقول. `field` = اسم الحقل، أو `null` للـ body كله |
| `retryAfterSeconds` | مع `429` بس |

**التصرف حسب الحالة:**

| الحالة | تعمل إيه |
| --- | --- |
| 400 `validation_failed` | اعرض كل رسالة تحت الحقل بتاعها |
| 400 / 404 / 409 بكود تاني | قاعدة بيزنس: اعرض `message` واستخدم `code` للحالات الخاصة |
| 401 | اعمل refresh **مرة واحدة**، لو فشل اعمل logout |
| 403 | مش مسموح، متعيدش المحاولة |
| 409 `concurrent_update` | حد عدّل نفس السجل في نفس اللحظة: reload وخلي المستخدم يعيد |
| 429 | اقفل الزرار لمدة `retryAfterSeconds` |
| 500 / 503 | رسالة عامة + `traceId`، ومتفترضش إن العملية نجحت |

**رسائل التحقق:**

- JSON نوعه غلط (زي `"quantity": "abc"`) ← رسالة على الحقل.
- Enum اسمه غلط ← الرسالة بتعدد القيم المسموحة.
- JSON بايظ أو body ناقص ← `invalid_request`.
- `Content-Type` غلط ← `415 unsupported_media_type`.
- ID غلط في الـ path ← `404 not_found`. ID غلط في الـ query أو الـ body ← `400`.

قائمة كل الأكواد في **القسم 16**.

---

## 4. خريطة البيانات

```text
Company  ──N:N── Brand           (البراند مشترك بين شركات)
Category ──1:N── Category        (شجرة: parentCategoryId)
Category ──1:N── Product
Brand    ──1:N── Product         (البراند اختياري)
Product  ──1:N── Variant         (SKU + اختيارات، من غير سعر)
Attribute ──1:N── AttributeValue (Color ← Black, White)
Variant  ──N:N── AttributeValue  (attributeValueIds)

Company + Variant ──► Offer      (السعر + المخزون + الخصم)

Customer ──► Address ──► DeliveryZone   (المحافظة ← رسوم التوصيل)
Customer ──► Cart ──► CartItem          (variantId + companyId + quantity)
Cart + Address ──checkout──► Order ──► OrderItems
                               └──► OrderParts (جزء لكل شركة)
Order / SheinRequest ──► Conversation ──► Messages
SheinCountry ──► SheinRequest ──► SheinBatch
```

**أهم 4 نقط:**

1. **السعر والمخزون مش على المنتج ولا الـ Variant**، على الـ **Offer**. نفس الـ Variant ممكن يكون ليه سعرين من شركتين.
2. **مفيش ربط للمنتج كله بشركة**. الربط بيتم لكل Variant لوحده عن طريق Offer.
3. **سطر السلة = Variant + Company**. نفس الـ Variant من شركتين = سطرين.
4. **منتج من غير اختيارات** لازم يكون ليه Variant واحد بـ `attributeValueIds: []` عشان يتعمل عليه Offer.

---

## 5. Auth والحساب

| Endpoint | الرد |
| --- | --- |
| `POST /api/auth/register` | 201 `{id, fullName, email, roles}` |
| `POST /api/auth/login` | 200 توكنات |
| `POST /api/auth/refresh` | 200 توكنات جديدة |
| `GET /api/auth/me` | المستخدم الحالي |
| `POST /api/auth/forgot-password` | 204 (كود 6 أرقام على الإيميل) |
| `POST /api/auth/reset-password` | 204 (باسورد جديدة بالكود) |

**Register** (Anonymous، بيعمل حساب Customer ومش بيعمل login):

```json
{
  "fullName": "أحمد محمد",
  "email": "customer@example.com",
  "password": "ExamplePass123",
  "confirmPassword": "ExamplePass123"
}
```

- `fullName` لحد 150 حرف. `email` صحيح ولحد 256 حرف.
- `password` من 8 لـ 128 حرف، فيها حرف إنجليزي كبير وصغير ورقم. `confirmPassword` لازم تطابقها.
- إيميل مستخدم ← `400 registration_failed`.

**Login:**

```json
{ "email": "customer@example.com", "password": "ExamplePass123" }
```

```json
{
  "tokenType": "Bearer",
  "accessToken": "<jwt>",
  "expiresIn": 900,
  "refreshToken": "<opaque>"
}
```

- بيانات غلط أو حساب مقفول/غير نشط ← `401 invalid_credentials`.

**Refresh:** `{ "refreshToken": "..." }` ← نفس شكل login، والـ refresh القديم يتلغى. فشل ← `401 invalid_refresh_token`.

**Me:**

```json
{
  "id": "guid", "fullName": "Demo North", "email": "demo-north@example.com",
  "roles": ["Company"],
  "companies": [{ "id": 9, "name": "Demo North Company", "isActive": true }]
}
```

**قواعد التوكن:**

- accessToken = JWT صالح **15 دقيقة**. refreshToken صالح **7 أيام** ويتستخدم **مرة واحدة**. login جديد بيلغي الـ refresh القديم.
- لو أكتر من request رجع 401 في نفس الوقت، اعمل **refresh واحد بس** وخلي الباقي يستنى نتيجته.
- **Logout**: مفيش endpoint، امسح التوكنات.
- **Logout من السيرفر** مش موجود: امسح التوكنات من الجهاز.

**نسيت الباسورد (شاشتين):**

1. شاشة الإيميل ← `POST /api/auth/forgot-password` بـ `{ "email": "..." }` ← دايمًا **204** سواء الإيميل موجود ولا لأ (عشان محدش يعرف مين عنده حساب). اعرض: "لو فيه حساب بالإيميل ده، بعتناله كود".
2. شاشة الكود ← `POST /api/auth/reset-password`:

```json
{
  "email": "customer@example.com",
  "code": "123456",
  "newPassword": "NewPass123",
  "confirmPassword": "NewPass123"
}
```

- `code` = 6 أرقام وصالح **حوالي 6 دقايق**. الباسورد بنفس قواعد Register.
- نجاح ← 204: ودّي المستخدم لصفحة login. كل الأجهزة التانية بتطلع (الـ refresh القديم بيبطل)، وأي حظر login بيتشال.
- كود غلط أو انتهى أو اتستخدم قبل كده، أو إيميل مش موجود ← `400 invalid_reset_code` (نفس الرد عشان الأمان). اعرض زرار "ابعت كود جديد".
- إعادة الإرسال: مرة كل **60 ثانية** لنفس الإيميل، غير كده `429 too_many_requests` + `retryAfterSeconds` (اعمل عداد على الزرار).
- 5 أكواد غلط لنفس الإيميل ← `429 too_many_attempts` لمدة 15 دقيقة. وكمان حد 10 طلبات forgot/reset لكل جهاز (IP) كل 15 دقيقة.
- ⚠️ لحد ما يتربط مزود إيميل حقيقي، الإيميل **مش بيتبعت فعلًا**: بيتكتب في لوج السيرفر بس (وفي Development الكود نفسه بيظهر في اللوج عشان التست).

**بعد `/me` حدد الواجهة حسب `roles`:**

- `Admin` ← لوحة الأدمن.
- `Company` ← لوحة الشركة. `companies[].id` هو الـ `companyId`. لو أكتر من شركة اعرض picker. الشركة غير النشطة بتظهر بس مينفعش تتدار.
- `Customer` ← المتجر.

**حدود الطلبات (Rate limits):** لما تعدي الحد بيرجع `429` بكود `too_many_attempts` أو `too_many_requests` و `retryAfterSeconds`. الافتراضي: 5 محاولات login غلط لنفس الإيميل من نفس الجهاز خلال 15 دقيقة ← حظر 15 دقيقة، 5 حسابات جديدة للجهاز في الساعة، 20 رسالة شات في الدقيقة، 30 refresh في الدقيقة. الأدمن يقدر يغيرهم (قسم 13.6).

---

## 6. المتجر للعميل (من غير login)

| Endpoint | الرد |
| --- | --- |
| `GET /api/storefront/products` | array منتجات + `X-Total-Count` |
| `GET /api/storefront/products/{productId}` | منتج بالـ variants والـ offers والصور |
| `GET /api/storefront/search/suggestions?q=` | اقتراحات وهو بيكتب |
| `GET /api/storefront/categories` | التصنيفات النشطة + عدد المنتجات |
| `GET /api/storefront/brands?categoryId=` | البراندات اللي ليها منتجات |
| `GET /api/delivery` | المحافظات ورسوم التوصيل |
| `GET /api/shein/countries` | دول SHEIN |

**Query للقائمة (كله اختياري):**

| الـ Query | المعنى |
| --- | --- |
| `search` | البحث الذكي (لحد 100 حرف) |
| `categoryId` | التصنيف ده **وكل اللي تحته** |
| `brandId` | براند معين |
| `companyId` | اللي ليها Offer نشط من الشركة دي |
| `minPrice`, `maxPrice` | على سعر "يبدأ من" |
| `featured` | `true` = المميزة بس |
| `sort` | `relevance`, `name`, `price_asc`, `price_desc`, `newest` |
| `page`, `pageSize` | الـ paging العادي |

- كذا فلتر = لازم كلهم يتطابقوا. ID مش موجود ← `[]`.
- مع `companyId` الرد بيعرض offers كل الشركات برضه.
- الترتيب الافتراضي: `relevance` مع البحث، و `name` من غيره.
- العدد الكلي في header `X-Total-Count` (للـ pagination أو "120 نتيجة").
- أخطاء: ID أو سعر سالب ← `400 invalid_filter`، `minPrice > maxPrice` ← `400 invalid_price_range`، sort غلط ← `400 invalid_sort`، بحث أطول من 100 ← `400 invalid_search`.

**البحث الذكي** (`search` في القائمة و `q` في الاقتراحات) بيدور في: اسم المنتج، البراند، الـ SKU، التصنيف وأبوه، الاختيارات (زي اللون)، والوصف القصير. وبيفهم:

| المستخدم كتب | بيلاقي |
| --- | --- |
| `samsnug` أو `galxy` | Samsung Galaxy (غلطة إملائية) |
| `sams` | Samsung (لسه بيكتب) |
| `أيفون` / `إيفون` | ايفون (أ إ آ = ا، ة = ه، ى = ي) |
| `ايفوون` | ايفون |
| `hdt,k` | ايفون (الكيبورد كان إنجليزي) |
| `١٥` | 15 |

- لو البحث صحّح الكلام، الـ header `X-Did-You-Mean` بيرجع النص المصحح (اعمله `decodeURIComponent`). اعرض: **"هل تقصد: ايفون؟"**، والنتايج بتكون للنص المصحح أصلًا.
- النتايج مترتبة بالأقرب. مفيش نتايج ← `[]` و `X-Total-Count: 0`: اعرض "مفيش نتايج" واقترح التصنيفات.
- ⚠️ التغييرات في الكتالوج (منتج جديد اتنشر، سعر أو خصم اتغير، منتج اتقفل أو خلص مخزونه) بتأثر على **مين يظهر في القائمة وترتيبها والعدد الكلي** بعد دقيقة بالكتير، في البحث وفي القائمة من غير بحث. ده مقصود عشان سرعة المتجر مع الداتا الكبيرة. بيانات الكارت نفسها (السعر والمخزون والصور) بتتقري لحظيًا، والمنتج اللي اتقفل بيختفي من الصفحة على طول، فممكن صفحة تطلع 19 منتج بدل 20 لمدة دقيقة.

**الاقتراحات وهو بيكتب (Autocomplete):** `GET /api/storefront/search/suggestions?q=sam&take=5`

- ابعت بعد ما يبطل كتابة بـ ~250ms (debounce). `q` من 1 لـ 100 حرف، `take` من 1 لـ 10 (الافتراضي 5).

```json
{
  "query": "samsnug",
  "didYouMean": "samsung",
  "products": [{
    "id": 19, "name": "Samsung Galaxy S24", "slug": "samsung-s24",
    "brandName": "Samsung", "categoryName": "Phones",
    "startingPrice": 45000, "startingOriginalPrice": 50000,
    "mainImageUrl": "/uploads/products/19/9b1c….jpg"
  }],
  "categories": [{ "id": 3, "name": "Phones" }],
  "brands": [{ "id": 2, "name": "Samsung" }]
}
```

- الضغط على منتج ← صفحة المنتج. على تصنيف ← القائمة بـ `categoryId`. على براند ← `brandId`. Enter ← القائمة بـ `search`.

**التصنيفات:** `GET /api/storefront/categories` ← list **flat** مترتبة بالاسم:

```json
[{ "id": 3, "name": "Phones", "slug": "phones", "imageUrl": null,
   "parentCategoryId": 1, "productCount": 12 }]
```

- ابني الشجرة من `parentCategoryId` (null = رئيسي). `productCount` = المنتجات المتاحة فيه وفي كل اللي تحته؛ ممكن تخفي اللي بـ 0.

**البراندات:** `GET /api/storefront/brands?categoryId=3` ← `[{ "id": 2, "name": "Samsung", "logoUrl": null, "productCount": 5 }]`. من غير `categoryId` = كل البراندات اللي ليها منتجات. استخدمه لفلتر البراند في صفحة التصنيف.

**شكل المنتج:**

```json
{
  "id": 5, "name": "Demo Phone", "slug": "demo-phone",
  "shortDescription": "…", "description": "…",
  "categoryId": 3, "categoryName": "Phones",
  "brandId": 2, "brandName": "Demo Brand",
  "startingPrice": 80, "startingOriginalPrice": 100,
  "startingDiscountPercent": 20,
  "isFeatured": false,
  "isAvailable": true,
  "mainImageUrl": "/uploads/products/5/3f2a….jpg",
  "images": [{ "id": "guid", "url": "/uploads/products/5/3f2a….jpg",
               "altText": "front", "variantId": null, "isMain": true }],
  "variants": [{
    "id": "variant-guid", "sku": "DEMO-PHONE-128",
    "options": [{ "attributeId": "…", "attributeName": "Color",
                  "valueId": "…", "value": "Black" }],
    "offers": [{
      "companyId": 1, "companyName": "North",
      "price": 80, "stockQuantity": 10,
      "originalPrice": 100, "discountPercent": 20,
      "discountEndsAt": "2026-12-31T00:00:00Z"
    }]
  }]
}
```

- `price` = اللي العميل هيدفعه دلوقتي. `originalPrice` و `discountPercent` و `discountEndsAt` بيظهروا بس وقت الخصم.
- اعرض `startingPrice` كـ "يبدأ من". لو `startingOriginalPrice` مش null اعرضه مشطوب مع `-startingDiscountPercent%`.
- الـ offers مترتبة الأرخص الأول.
- **المنتج اللي خلص مخزونه:** لو كل الـ offers بتاعته `stockQuantity: 0` بيرجع `isAvailable: false`. اعرضه بعلامة "غير متاح" وامنع "أضف للسلة". بيفضل ظاهر كده لمدة محددة من إعدادات السيرفر (الافتراضي 7 أيام من وقت ما خلص)، وبعدها بيختفي من القائمة والبحث، وصفحته بترجع `404`. لو رجع له مخزون بيظهر تاني عادي.
- **عرض الصور:** صور المنتجات اللي اترفعت بيرجع لها عنوان على السيرفر بيبدأ بـ `/` (زي `/uploads/products/5/3f2a….jpg`)، فحط الـ Base URL قبله:

```javascript
const imageSrc = (url) => (url && url.startsWith("/") ? baseUrl + url : url);
// <img src={imageSrc(product.mainImageUrl) ?? "/placeholder.png"} />
```

- **الصور:** `mainImageUrl` للكارت (ممكن `null` ← اعرض placeholder). `images[]` في صفحة المنتج (الرئيسية الأول). الصورة اللي فيها `variantId` تخص الـ Variant ده (زي اللون الأسود): لما العميل يختاره اعرض صوره.
- المنتج بيظهر بس لو: **منشور (Published)** + منتج نشط + تصنيف نشط + براند نشط (لو موجود) + Variant نشط + Offer نشط من شركة نشطة.

**في صفحة المنتج:** العميل يختار الاختيارات ← تلاقي الـ variant المطابق ← تعرض `offers[]` ← يختار الشركة ← تبعت `variant.id` + `offer.companyId` للسلة.

**المحافظات:**

```json
{ "zones": [{ "id": 1, "name": "Cairo", "fee": 50 }], "freeDeliveryThreshold": 1000 }
```

`freeDeliveryThreshold: null` = مفيش توصيل مجاني.

**دول SHEIN:** `[{ "id": 1, "name": "UAE", "currencyCode": "AED" }]`

---

## 7. العميل: السلة

كل مسارات الأقسام 7 و 8 و 9 و 10 **Customer بس** (Admin و Company بياخدوا 403).

| Endpoint | الرد |
| --- | --- |
| `GET /api/cart` | `CartView` (فاضية لو مفيش) |
| `POST /api/cart/items` | 200 `CartView` |
| `PUT /api/cart/items/{itemId}` | 200 `CartView` |
| `DELETE /api/cart/items/{itemId}` | 204 |
| `DELETE /api/cart` | 204 (تفضية السلة) |

**Bodies:**

- إضافة: `{ "productVariantId": "guid", "companyId": 1, "quantity": 2 }` (الكمية الافتراضية 1). الـ IDs من `GET /api/storefront/products/{id}`.
- تعديل: `{ "quantity": 3 }`.

**CartView:**

```json
{
  "id": "cart-guid",
  "items": [{
    "id": "item-guid", "productId": 5, "productName": "Demo Phone",
    "productSlug": "demo-phone", "productVariantId": "…", "sku": "…",
    "options": [], "companyId": 1, "companyName": "North",
    "unitPrice": 80, "originalUnitPrice": 100, "discountPercent": 20,
    "quantity": 2, "lineTotal": 160, "availableStock": 10,
    "isAvailable": true, "hasEnoughStock": true
  }],
  "totalQuantity": 2, "subtotal": 160, "canCheckout": true
}
```

**القواعد:**

- إضافة نفس الـ variant من نفس الشركة **بتزوّد الكمية** على نفس السطر.
- السعر **مش متخزن** في السلة، بيتحسب لايف كل مرة (بالخصم لو موجود).
- `isAvailable: false` ← المنتج بقى مش متاح ومش داخل في `subtotal`. اعرضه وخلي العميل يشيله.
- `hasEnoughStock: false` ← قلل الكمية.
- زرار Checkout يتفعل بس لو `canCheckout: true`.

**الأخطاء:** `400 invalid_quantity`، `400 offer_unavailable`، `404 cart_item_not_found`، `409 insufficient_stock`، `409 cart_conflict` (حاول تاني).

---

## 8. العميل: العناوين

| Endpoint | الرد |
| --- | --- |
| `GET /api/addresses` | array (الافتراضي الأول) |
| `GET /api/addresses/{addressId}` | عنوان |
| `POST /api/addresses` | 201 عنوان |
| `PUT /api/addresses/{addressId}` | 200 عنوان |
| `DELETE /api/addresses/{addressId}` | 204 |

**Body:**

```json
{
  "title": "Home",
  "fullName": "Ahmed",
  "phone": "+20 100 000 0000",
  "country": "Egypt",
  "city": "Nasr City",
  "area": null,
  "street": "1 Test St",
  "building": null, "floor": null, "apartment": null,
  "isDefault": false,
  "deliveryZoneId": 1
}
```

| الحقل | القاعدة |
| --- | --- |
| `fullName` | مطلوب، لحد 200 |
| `phone` | مطلوب، 7–30 حرف، أرقام/مسافات/شرطات و `+` اختياري |
| `country`, `city` | مطلوبين، لحد 100 |
| `street` | مطلوب، لحد 250 |
| `deliveryZoneId` | مطلوب، من `GET /api/delivery` |
| `title`, `area` | اختياري، لحد 100 |

- الرد فيه كمان `governorate` (اسم المحافظة).
- أول عنوان بيبقى default تلقائي. `isDefault: true` بينقل الـ default للعنوان ده. حذف الـ default بيخلي أحدث عنوان هو الـ default.
- عنوان قديم `deliveryZoneId: null` لازم يتعدل قبل الـ checkout (`address_zone_required`).
- تعديل أو حذف عنوان **مبيغيرش** الطلبات القديمة.

**الأخطاء:** `400 invalid_address`، `400 invalid_delivery_zone`، `404 address_not_found`.

---

## 9. العميل: الطلبات

| Endpoint | الوظيفة |
| --- | --- |
| `GET /api/orders/checkout-preview?addressId=` | ملخص قبل الطلب (مش بيغير حاجة) |
| `POST /api/orders/checkout` | 201 Order، والسلة بتتفضى |
| `GET /api/orders` | طلباتي (الأحدث الأول) |
| `GET /api/orders/{orderId}` | طلب واحد |
| `POST /api/orders/{orderId}/cancel` | إلغاء، **بس وهو `Pending`** |
| `POST /api/orders/{orderId}/items/{itemId}/decision` | قرار العميل في منتج عليه مشكلة |

**Bodies و Query:**

- checkout: `{ "addressId": "guid", "notes": "اختياري" }`
- القائمة: `status?, page, pageSize`
- decision: `{ "decision": "Wait" }` أو `"Remove"`

**رد الـ preview:**

```json
{
  "itemsTotal": 160, "deliveryFee": 50, "total": 210,
  "governorate": "Cairo", "freeDeliveryThreshold": 1000,
  "isFreeDelivery": false, "amountToFreeDelivery": 840,
  "canCheckout": true
}
```

**شكل الـ Order للعميل:**

```text
id, orderNumber ("ORD-000123"), status, subtotal, shippingCost, total,
paymentMethod ("CashOnDelivery"), paymentStatus, notes, address{…},
items[{ id, productName, variantDescription, sku, companyName, unitPrice,
        originalUnitPrice, discountPercent, quantity, total, status,
        problem, problemNote }],
needsDecision, carrierName, trackingNumber,
createdAt, confirmedAt, shippedAt, deliveredAt, cancelledAt
```

- `needsDecision: true` ← اعرض تنبيه يختار فيه Wait أو Remove للمنتج اللي حالته `ProblemReported`.
- Remove ← الإجمالي بيقل. لو الطلب فضي خالص بيتلغي.
- العميل **مبيشوفش** الـ Parts ولا تقسيم الشركات، بيشوف طلب واحد.
- رسوم التوصيل بتتثبت وقت الـ checkout.

**أخطاء الـ checkout:**

| الكود | تعمل إيه |
| --- | --- |
| `cart_empty` | ارجع للمتجر |
| `insufficient_stock`, `offer_unavailable` | ارجع للسلة |
| `address_zone_required` | ارجع لتعديل العنوان |
| `address_not_found` | اختار عنوان تاني |

---

## 10. العميل: طلبات SHEIN

| Endpoint | الشرط |
| --- | --- |
| `POST /api/shein/requests` | — |
| `GET /api/shein/requests` | `status?, page, pageSize` |
| `GET /api/shein/requests/{requestId}` | — |
| `POST /api/shein/requests/{requestId}/accept` | الحالة `Quoted` وقبل `quoteExpiresAt` |
| `POST /api/shein/requests/{requestId}/reject` | الحالة `Quoted` |
| `POST /api/shein/requests/{requestId}/cancel` | `Submitted/Quoted/Confirmed` **وقبل دفع العربون** |

**إنشاء طلب:**

```json
{
  "countryId": 1,
  "productUrl": "https://…",
  "imageUrls": ["https://…"],
  "size": "M", "color": "Black",
  "quantity": 1,
  "notes": "…",
  "contactName": "Ahmed", "contactPhone": "+20…"
}
```

- `countryId` من `GET /api/shein/countries`. `imageUrls` من 1 لـ 5 لينكات https. `quantity` من 1 لـ 1000.
- `size` و `color` لحد 50 حرف، `notes` لحد 1000. الاسم والموبايل إجباريين.

**Accept:** `{ "addressId": "guid" }` من `/api/addresses`، والعنوان بيتنسخ في الطلب.

**العميل بيشوف:** `unitPrice, itemsTotal, localShippingFee, total, depositRequired, depositPaid, remaining, quoteExpiresAt, status`. مبيشوفش سعر SHEIN ولا سعر الصرف.

**الحالات:**

```text
Submitted ► Quoted ► Confirmed ► OrderedFromShein ► Arrived ► Delivered
                  └► Rejected                            └► Failed
أي وقت قبل العربون ► Cancelled
```

**الأخطاء المهمة:** `409 quote_expired`، `409 deposit_paid`، `409 invalid_status`، `400 invalid_images`، `400 invalid_product_url`.

---

## 11. الشات والإشعارات

مفيش real-time، كله **Polling**.

### شات العميل

| Endpoint | الوظيفة |
| --- | --- |
| `GET /api/orders/{orderId}/messages` | رسايل الطلب |
| `POST /api/orders/{orderId}/messages` | بعت رسالة |
| `GET/POST /api/shein/requests/{requestId}/messages` | نفس الكلام لطلب SHEIN |
| `GET /api/conversations` | كل محادثاتي مع `unreadCount` |
| `GET /api/conversations/unread-count` | العدد للـ badge |

- Query للرسايل: `after?, before?, take` (الافتراضي 50، الأقصى 100).
- Body: `{ "text": "…", "imageUrl": "https://…" }`. نص لحد 2000 حرف و/أو لينك صورة https.

**الرد:**

```json
{
  "conversationId": "guid أو null قبل أول رسالة",
  "reference": "ORD-000123",
  "isClosed": false,
  "messages": [{
    "id": "guid", "sender": "Admin", "kind": "Text",
    "text": "…", "imageUrl": null,
    "quoteUnitPrice": null, "quoteTotal": null,
    "quoteDeposit": null, "quoteExpiresAt": null,
    "createdAt": "…"
  }]
}
```

- **Polling**: ابعت `after` = آخر `createdAt` عندك. للرسايل الأقدم ابعت `before` = أقدم `createdAt`. من غيرهم بيرجع أحدث `take` رسالة مترتبين من القديم للجديد.
- فتح المحادثة بيعلّمها مقروءة.
- `kind: SheinQuote` = عرض سعر SHEIN ← اعرض فيها زراير قبول/رفض بتنادي `/accept` و `/reject`.
- المحادثة المقفولة read-only ← `409 conversation_closed`.
- الأخطاء: `400 invalid_message`، `400 invalid_image_url`، `404 order_not_found`، `404 shein_request_not_found`.

### الإشعارات (لأي مستخدم)

| Endpoint | الرد |
| --- | --- |
| `GET /api/notifications` | array إشعارات |
| `GET /api/notifications/unread-count` | العدد للـ badge |
| `POST /api/notifications/{notificationId}/read` | 204 |
| `POST /api/notifications/read-all` | 204 |

- Query: `unreadOnly?, page, pageSize`.
- الإشعار: `{id, type, message, orderId, orderItemId, reference, productName, createdAt, readAt}`.

| `type` | تعمل إيه |
| --- | --- |
| `ItemProblem` | افتح الطلب عشان العميل يختار |
| `OrderPartLate` | افتح جزء الطلب (شركة/أدمن) |
| `OrderShipped`, `OrderCancelled` | افتح الطلب |
| `NewMessage` | افتح الشات |

---

## 12. لوحة الشركة (Company)

- كل المسارات تحت `/api/companies/{companyId}/...`، و **`companyId` من `/api/auth/me` ← `companies[].id`**.
- **الأدمن يقدر يفتح نفس المسارات لأي شركة نشطة.** شركة تانية ← 403. شركة غير نشطة ← مينفعش.

### 12.1 البراندات

| Endpoint | الوظيفة |
| --- | --- |
| `GET .../brands` | براندات الشركة |
| `POST .../brands` | إنشاء براند أو ربط براند موجود بنفس الاسم |
| `PUT .../brands/{brandId}` | ربط براند موجود (من غير body) |
| `DELETE .../brands/{brandId}` | فك الربط |

Body الإنشاء: `{ "name": "…", "logoUrl": null, "description": null, "isActive": true }`.
الشركة مبتقدرش تغير بيانات براند مشترك.

### 12.2 المنتجات اللي الشركة تقدر تبيعها

```http
GET /api/companies/{companyId}/products
```

بيرجع **كل المنتجات والـ Variants اللي الشركة تقدر تعمل عليها Offer**، سواء عاملة Offer ولا لأ:

- المنتجات **من غير براند**.
- المنتجات اللي **براندها مربوط بالشركة** (قسم 12.1).
- منتجات البراندات المش مربوطة بالشركة **مش بتظهر**.

كل Variant جواه **Offer الشركة دي بس**، أو `offer: null` لو لسه مش بتبيعه. Offers الشركات التانية مش بتظهر.

**Query (كله اختياري):**

| الـ Query | المعنى |
| --- | --- |
| `search` | كلمات من اسم المنتج أو الـ SKU |
| `categoryId` | التصنيف ده وكل اللي تحته |
| `brandId` | منتجات براند معين |
| `hasOffer` | `true` = اللي عاملة عليها Offer، `false` = اللي لسه لأ |
| `page`, `pageSize` | الـ paging العادي (من 1 لـ 100، الافتراضي 20) |

**الرد:**

```json
[{
  "id": 8, "name": "Demo Phone", "slug": "demo-phone",
  "categoryId": 3, "categoryName": "Phones",
  "brandId": 2, "brandName": "Demo Shared Brand",
  "isActive": true,
  "variants": [{
    "id": "variant-guid", "sku": "DEMO-PHONE-128", "barcode": null,
    "isActive": true,
    "options": [{ "attributeId": "…", "attributeName": "Color",
                  "valueId": "…", "value": "Black" }],
    "offer": {
      "companyId": 9, "productVariantId": "variant-guid",
      "price": 100, "stockQuantity": 10, "isActive": true,
      "discountPrice": null, "discountStartsAt": null, "discountEndsAt": null,
      "discountPercent": null, "isDiscountActive": false, "effectivePrice": 100
    }
  }]
}]
```

- استخدم `id` المنتج و `variants[].id` في `PUT .../products/{productId}/offers/{variantId}` (قسم 12.3).
- المنتجات والـ Variants غير النشطة بتظهر بـ `isActive: false` (مش هتظهر للعميل حتى لو عليها Offer).
- كل منتج فيه `isPublished`: لو `false` الأدمن لسه ما نشرهوش، فالعميل مش هيشوفه حتى لو الشركة عملت Offer.
- مترتبة بالاسم. ID صفر أو سالب ← `400 invalid_filter`، و paging غلط ← `400 invalid_pagination`.
- الأدمن يقدر يستخدمه لأي شركة نشطة.

### 12.3 العروض (Offers) = ربط الـ Variant بالشركة

| Endpoint | الوظيفة |
| --- | --- |
| `GET .../products/{productId}/offers` | عروض الشركة للمنتج |
| `PUT .../products/{productId}/offers/{variantId}` | إنشاء أو تعديل العرض |
| `DELETE .../products/{productId}/offers/{variantId}` | حذف العرض (وبيتشال من كل السلات) |

```json
{
  "price": 100,
  "stockQuantity": 10,
  "isActive": true,
  "discountPrice": 80,
  "discountStartsAt": null,
  "discountEndsAt": "2026-12-31T00:00:00Z"
}
```

**الشروط:**

- الأدمن لازم يكون عمل الـ Product والـ Variant.
- لو المنتج ليه براند، لازم يكون مربوط بالشركة الأول، وإلا ← `400 invalid_company_variant`.
- PUT بيستبدل العرض كله: لو مبعتتش `discountPrice` الخصم بيتشال.

| حقل الخصم | القاعدة |
| --- | --- |
| `discountPrice` | أكبر من 0 وأقل من `price` (`invalid_discount_price`) |
| `discountStartsAt` | اختياري، فاضي = يبدأ دلوقتي. محتاج `discountPrice` |
| `discountEndsAt` | اختياري، فاضي = لحد ما يتشال. بعد البداية وفي المستقبل |

الرد فيه كمان: `discountPercent, isDiscountActive, effectivePrice`.

### 12.4 أجزاء الطلبات (Order Parts)

| Endpoint | الوظيفة |
| --- | --- |
| `GET .../order-parts` | أجزاء الشركة (`status?, late?, page, pageSize`) |
| `GET .../order-parts/{partId}` | جزء واحد |
| `PUT .../order-parts/{partId}/status` | تغيير الحالة |
| `PUT .../order-parts/{partId}/delay` | تسجيل سبب تأخير |
| `POST .../order-parts/{partId}/items/{itemId}/problem` | الإبلاغ عن مشكلة في منتج |
| `POST .../order-parts/{partId}/items/{itemId}/resolve` | المشكلة اتحلت |

**Bodies:**

```json
{ "status": "Preparing", "carrierName": null, "trackingNumber": null, "note": null }
```

```json
{ "reason": "SupplierDelay", "note": "…" }
```

```json
{ "problem": "OutOfStock", "note": "…" }
```

- `status`: `Preparing` أو `SentToWarehouse`.
- `reason`: `OutOfStock, SupplierDelay, CarrierDelay, CompanyNotResponding, Other` (`Other` محتاج note).
- `problem`: `OutOfStock, Damaged, Other` (`Other` محتاج note).
- الشركة بتشوف الأجزاء بس **بعد ما الأدمن يعمل confirm**، وكل جزء ليه `dueAt` و `isLate` و `lateByHours`.
- رقم الجزء زي `ORD-000123-A`، اكتبه على الطرد.
- **الشركة مبتشوفش بيانات العميل.**
- جزء عليه مشكلة مفتوحة مينفعش يتبعت ← `409 part_has_open_problems`.


---

## 13. لوحة الأدمن

كل المسارات هنا **Admin بس، حتى الـ GET**. القوائم بتشمل غير النشط، ومترتبة بالاسم.

### 13.1 الكتالوج (بالترتيب)

ابني الكتالوج بالترتيب ده:

1. الشركات
2. حسابات الشركات
3. التصنيفات
4. البراندات
5. الاختيارات وقيمها
6. المنتجات
7. الـ Variants
8. الـ Offers

#### 1) الشركات

| Endpoint | الرد |
| --- | --- |
| `GET /api/companies` | array |
| `GET /api/companies/{companyId}` | شركة |
| `POST /api/companies` | 201 شركة |
| `PUT /api/companies/{companyId}` | 200 شركة |
| `DELETE /api/companies/{companyId}` | 204 |

```json
{
  "name": "Example Company",
  "logoUrl": "https://example.com/logo.png",
  "description": "…",
  "website": "https://example.com",
  "isActive": true,
  "preparationDays": 2
}
```

- `name` مطلوب، لحد 200، ومش متكرر. `logoUrl` لحد 1000 و `website` لحد 500 (لينكات صحيحة).
- `preparationDays` من 0 لـ 60 (الافتراضي 2): الأيام اللي الشركة محتاجاها توصل جزءها للمخزن.
- الرد فيه كمان `id, createdAt, updatedAt`.
- الحذف ممنوع لو ليها براندات ← `409 company_in_use`. الاسم المتكرر ← `409 duplicate_company`.

#### 2) حسابات الشركات

| Endpoint | الوظيفة |
| --- | --- |
| `POST /api/companies/{companyId}/users` | عمل حساب Company جديد |
| `GET /api/companies/{companyId}/users` | array من **userIds (GUID)** |
| `PUT /api/companies/{companyId}/users/{userId}` | ربط حساب موجود |
| `DELETE /api/companies/{companyId}/users/{userId}` | فك الربط |

Body: `{ "fullName", "email", "password", "confirmPassword" }` (نفس قواعد Register). الحساب ممكن يتربط بأكتر من شركة.

#### 3) التصنيفات

| Endpoint | الرد |
| --- | --- |
| `GET /api/categories?search=` | array (**flat**) |
| `GET /api/categories/{categoryId}` | تصنيف |
| `POST /api/categories` | 201 |
| `PUT /api/categories/{categoryId}` | 200 |
| `DELETE /api/categories/{categoryId}` | 204 |

```json
{
  "name": "إلكترونيات",
  "slug": "electronics",
  "description": "…",
  "imageUrl": "https://example.com/c.png",
  "parentCategoryId": null,
  "isActive": true
}
```

- `name` مطلوب لحد 200. `slug` مطلوب لحد 220، حروف/أرقام وشرطات من غير مسافات، ومش متكرر.
- `parentCategoryId`: null للرئيسي. مينفعش التصنيف يبقى تابع لنفسه أو لحد من أبنائه (`category_cycle`).
- القائمة flat: ابني الشجرة بنفسك من `parentCategoryId`. الـ `search` بحث عربي ذكي.
- الحذف ممنوع لو فيه أبناء أو منتجات ← `409 category_in_use`.

#### 4) البراندات

| Endpoint | الوظيفة |
| --- | --- |
| `GET /api/brands?companyId=` | القائمة (فلتر الشركة اختياري) |
| `GET /api/brands/{brandId}` | براند |
| `POST /api/brands` | إنشاء براند وربطه بأول شركة |
| `PUT /api/brands/{brandId}` | تعديل + التأكد إن `companyId` مربوط |
| `DELETE /api/brands/{brandId}` | حذف |
| `PUT /api/brands/{brandId}/companies/{companyId}` | ربط براند بشركة |
| `DELETE /api/brands/{brandId}/companies/{companyId}` | فك الربط |

```json
{
  "name": "Example Brand",
  "companyId": 1,
  "logoUrl": "https://example.com/logo.png",
  "description": "…",
  "isActive": true
}
```

- البراند **مشترك**: اسمه مش متكرر على مستوى الكتالوج كله، وممكن يتربط بأكتر من شركة.
- الرد بيرجع `companyIds[]` بدل `companyId`.
- اسم موجود ← `409 duplicate_brand`: دور على البراند واستخدم endpoint الربط.
- الحذف بس بعد فك كل الشركات والمنتجات ← غير كده `409 brand_in_use`.

#### 5) الاختيارات وقيمها

| Endpoint | الوظيفة |
| --- | --- |
| `GET/POST /api/attributes` | القائمة / إنشاء |
| `GET/PUT/DELETE /api/attributes/{attributeId}` | اختيار واحد |
| `GET/POST /api/attributes/{attributeId}/values` | القيم / إضافة قيمة |
| `GET/PUT/DELETE .../values/{valueId}` | قيمة واحدة |

- اختيار: `{ "name": "Color", "displayName": "Color", "isActive": true }`. الاسم مش متكرر.
- قيمة: `{ "value": "Black", "sortOrder": 0 }`. مش متكررة جوه نفس الاختيار.
- حذف اختيار فيه قيم ← `409 attribute_in_use`. حذف قيمة مستخدمة ← `409 value_in_use`.

#### 6) المنتجات

| Endpoint | الرد |
| --- | --- |
| `GET /api/products?categoryId=&search=&page=&pageSize=` | array + `X-Total-Count` |
| `GET /api/products/{productId}` | منتج |
| `POST /api/products` | 201 |
| `PUT /api/products/{productId}` | 200 |
| `DELETE /api/products/{productId}` | 204 |

- ⚠️ **اتغيرت (13 ديسمبر):** القائمة بقت بصفحات. `page` من 1، و`pageSize` من 1 لـ 100 (الافتراضي 20). العدد الكلي في `X-Total-Count`، والـ paging الغلط بيرجع `400 invalid_pagination`. قبل كده كانت بترجع كل المنتجات مرة واحدة، فلازم الشاشة تعمل pagination.

```json
{
  "name": "هاتف جديد",
  "slug": "new-phone",
  "shortDescription": "…",
  "description": "…",
  "categoryId": 1,
  "brandId": 2,
  "isActive": true,
  "isFeatured": false
}
```

- `name` مطلوب لحد 250. `slug` مطلوب لحد 280 ومش متكرر. `shortDescription` لحد 1000.
- `categoryId` مطلوب. `brandId` اختياري (null = من غير براند).
- منتج عليه Offers مينفعش يتنقل لبراند تاني (بس ينفع يبقى من غير براند).
- `?categoryId=` هنا بيجيب المنتجات المربوطة **مباشرة** بالتصنيف بس.
- الرد بيرجع **IDs بس** للبراند والتصنيف: اعمل lookup من قوائمهم عشان تعرض الأسماء.
- الحذف ممنوع لو ليه variants أو صور ← `409 product_in_use`.
- الرد فيه كمان `isPublished` و `publishedAt`.

**النشر (Publish):** ⚠️ **المنتج الجديد بيتعمل مش منشور** (`isPublished: false`) ومش بيظهر للعميل لحد ما الأدمن ينشره. المنتجات اللي كانت نشطة قبل التحديث اتنشرت تلقائي.

| Endpoint | الرد |
| --- | --- |
| `POST /api/products/{productId}/publish` | 200 المنتج |
| `POST /api/products/{productId}/unpublish` | 200 المنتج |

- النشر محتاج: المنتج نشط + التصنيف نشط + البراند نشط (لو موجود) + Variant نشط واحد على الأقل. غير كده ← `409 product_not_ready` و `errors[]` فيها سطر لكل حاجة ناقصة (اعرضهم كـ checklist).
- بعد النشر، المنتج بيظهر للعميل **لما يكون عليه Offer نشط**. الصور مش شرط.
- إلغاء النشر بيخفي المنتج، وسطوره في السلات بتبقى `isAvailable: false`. الطلبات القديمة مش بتتأثر.
- الترتيب المقترح في شاشة المنتج: بيانات ← Variants ← صور ← Offers ← زرار **نشر**.

**صور المنتج (رفع ملف):** الصورة بتترفع للـ API، بتتحفظ في فولدر على السيرفر باسم عشوائي جديد، وعنوانها بيتسجل في الداتابيز ويرجع في `url`.

| Endpoint | الرد |
| --- | --- |
| `GET /api/products/{productId}/images` | array (الرئيسية الأول) |
| `POST /api/products/{productId}/images` | 201 صورة (رفع ملف) |
| `PUT /api/products/{productId}/images/{imageId}` | 200 صورة (بيانات بس) |
| `DELETE /api/products/{productId}/images/{imageId}` | 204 (والملف بيتمسح) |

**الرفع:** `multipart/form-data` (مش JSON):

| الحقل | القاعدة |
| --- | --- |
| `file` | **مطلوب**. JPEG أو PNG أو WebP، لحد 5 ميجا |
| `altText` | اختياري، لحد 300 حرف |
| `productVariantId` | اختياري: لصورة تخص Variant |
| `sortOrder` | اختياري، من 0 لـ 10000 |
| `isMain` | اختياري، `true` يخليها الرئيسية |

```javascript
const form = new FormData();
form.append("file", fileInput.files[0]);
form.append("altText", "Black phone, front");
// متحطش Content-Type بإيدك: المتصفح بيحطه مع الـ boundary
const res = await fetch(`${baseUrl}/api/products/${productId}/images`, {
  method: "POST",
  headers: { Authorization: `Bearer ${token}`, "Accept-Language": "ar" },
  body: form,
});
```

**الرد:**

```json
{
  "id": "guid", "productId": 5, "productVariantId": null,
  "url": "/uploads/products/5/3f2a9c….jpg",
  "altText": "Black phone, front", "isMain": true, "sortOrder": 0,
  "createdAt": "2026-12-08T10:00:00Z", "updatedAt": null
}
```

- اعرض الصورة بـ `baseUrl + url` (شوف `imageSrc` في قسم 6). لو الـ `url` بيبدأ بـ `https` (صور قديمة) استخدمه زي ما هو.
- **نوع الملف بيتعرف من محتواه مش من اسمه**: ملف تاني متسمي `.png` بيترفض.
- **أول صورة بتبقى الرئيسية تلقائي.** `isMain: true` على صورة تانية بينقل الرئيسية ليها. حذف الرئيسية ← اللي بعدها تبقى رئيسية.
- `productVariantId` لازم يكون من نفس المنتج، غير كده `400 invalid_image_variant`.
- **PUT** بيبعت JSON: `{ "altText", "productVariantId", "sortOrder", "isMain" }` وبيستبدلهم. **الملف نفسه مش بيتغير**: عشان تغير الصورة ارفع جديدة واحذف القديمة.
- الأخطاء: من غير ملف ← `400 image_required`، أكبر من 5 ميجا ← `400 image_too_large` (ولو أكبر بكتير ممكن `400 invalid_request`)، نوع مش مسموح ← `400 invalid_image_type`، صورة مش موجودة ← `404 product_image_not_found`.
- اعمل check على الحجم والنوع في الفرونت قبل الرفع، واعرض preview و progress.

#### 7) الـ Variants

| Endpoint | الوظيفة |
| --- | --- |
| `GET/POST /api/products/{productId}/variants` | القائمة / إنشاء |
| `GET/PUT/DELETE .../variants/{variantId}` | Variant واحد |

```json
{
  "sku": "PHONE-BLACK-128",
  "barcode": null,
  "isActive": true,
  "attributeValueIds": ["value-guid-1", "value-guid-2"]
}
```

- الـ Variant **مالوش سعر ولا مخزون**.
- القيم لازم تكون من اختيارات مختلفة ونشطة ومن غير تكرار (`invalid_options`).
- `[]` مسموح لمنتج من غير اختيارات (Variant واحد بس).
- SKU مش متكرر على مستوى الكتالوج، والباركود لو اتبعت. نفس تركيبة الاختيارات مينفعش تتكرر في نفس المنتج.
- الرد فيه `options[]` بالأسماء: `{attributeId, attributeName, valueId, value}`.
- Variant مستخدم في سلة أو طلب مينفعش يتحذف ← `409 variant_in_use`.

#### 8) الـ Offers (ربط الـ Variant بشركة)

**الأدمن يقدر يعمل Offer لأي شركة نشطة** بنفس endpoints الشركة (قسم 12.3). عشان تلاقي المنتجات والـ Variants المتاحة لشركة معينة استخدم `GET /api/companies/{companyId}/products` (قسم 12.2):

```http
PUT /api/companies/{companyId}/products/{productId}/offers/{variantId}
```

- `companyId` من (1)، `productId` من (6)، `variantId` من (7).
- لو المنتج ليه براند، اربطه بالشركة الأول من (4).
- نفس الـ Variant ممكن يكون ليه Offers من أكتر من شركة.

### 13.2 الطلبات (Orders)

| Endpoint | الشرط |
| --- | --- |
| `GET /api/admin/orders` | — |
| `GET /api/admin/orders/{orderId}` | — |
| `POST /api/admin/orders/{orderId}/confirm` | الحالة `Pending` |
| `POST /api/admin/orders/{orderId}/cancel` | قبل `Shipped` |
| `POST /api/admin/orders/{orderId}/ship` | **كل الأجزاء `ReceivedAtWarehouse`** |
| `POST /api/admin/orders/{orderId}/deliver` | الحالة `Shipped` (الدفع بيبقى Paid) |
| `GET /api/admin/order-parts` | — |
| `POST /api/admin/order-parts/{partId}/receive` | الشركة بعتت الجزء |
| `PUT /api/admin/order-parts/{partId}/delay` | — |
| `POST .../order-parts/{partId}/items/{itemId}/problem` | — |
| `POST .../order-parts/{partId}/items/{itemId}/resolve` | — |

**Query و Bodies:**

- قائمة الطلبات: `status?, late?, from?, to?, search? (رقم الطلب), page, pageSize`.
- قائمة الأجزاء: `companyId?, status?, late? (الأكتر تأخير الأول), page, pageSize`.
- cancel: `{ "note": "…" }`. ship: `{ "carrierName": "…", "trackingNumber": "…" }`.
- delay و problem: نفس bodies الشركة (قسم 12.4).

**في الرد:**

- القائمة: `partsReceived` من `partsTotal` (مثلًا 2 من 3)، `isLate`، `needsCustomerDecision`.
- التفاصيل: `items`، `parts[]`، `address`، `customerEmail`، `history[]` (كل تغيير بالوقت والمستخدم والملاحظة).

**أخطاء:** `409 invalid_order_status`، `409 parts_not_received`، `409 part_has_open_problems`.

### 13.3 التوصيل

| Endpoint | Body |
| --- | --- |
| `GET/POST /api/admin/delivery-zones` | `{name, fee, isActive}` |
| `GET/PUT/DELETE .../delivery-zones/{zoneId}` | — |
| `GET/PUT /api/admin/delivery-settings` | `{freeDeliveryThreshold}` |

- اسم المحافظة مش متكرر، و `fee` صفر أو أكتر.
- `freeDeliveryThreshold: null` = مفيش توصيل مجاني.
- التغييرات بتأثر على الطلبات الجديدة بس.

### 13.4 SHEIN

**الدول:**

| Endpoint | الوظيفة |
| --- | --- |
| `GET/POST /api/admin/shein/countries` | القائمة / إضافة |
| `GET/PUT /api/admin/shein/countries/{countryId}` | دولة / تعديل |

Body: `{ "name": "UAE", "currencyCode": "AED", "exchangeRate": 13.5, "isActive": true }`. `exchangeRate` = العملة المحلية لكل وحدة واحدة (لحد 6 أرقام عشرية)، وتغييره بيأثر على العروض والـ batches الجديدة بس.

**الطلبات:**

| Endpoint | الشرط |
| --- | --- |
| `GET /api/admin/shein/requests` | — |
| `GET /api/admin/shein/requests/{requestId}` | — |
| `PUT .../requests/{requestId}/quote` | `Submitted` أو `Quoted` |
| `PUT .../requests/{requestId}/deposit` | `Confirmed` |
| `POST .../requests/{requestId}/deliver` | `Arrived` |
| `POST .../requests/{requestId}/fail` | `OrderedFromShein` أو `Arrived` |
| `POST .../requests/{requestId}/refund` | `refundStatus: Pending` |

- Query القائمة: `status?, batchId?, from?, to?, page, pageSize`.
- التفاصيل فيها كمان: `customerEmail, sheinUnitPrice, quoteExchangeRate, shippingShare`.

```json
{
  "sheinUnitPrice": 50,
  "unitPrice": 800,
  "localShippingFee": 60,
  "deposit": 300,
  "quoteExpiresAt": "2026-12-20T00:00:00Z"
}
```

- ده body الـ quote، وبيبعت رسالة `SheinQuote` في الشات.
- `total = unitPrice × quantity + localShippingFee`، و `remaining = total − depositPaid`.
- `unitPrice` لازم يكون **أكبر** من `sheinUnitPrice × سعر الصرف`، وإلا `400 price_below_cost`.
- `deposit`: مطلوب في الوضع الحالي (Manual). لو الإعداد اتغير لـ Percentage، متبعتوش (`deposit_is_calculated`).

**Bodies تانية:**

- deposit: `{ "amount", "paidAt", "paymentMethod", "note" }`
- fail: `{ "reason": "NotArrived | WrongOrDamaged | BatchProblem", "note" }`. لو العربون مدفوع بيبقى `refundStatus: Pending`.
- refund: `{ "refundedAt", "note" }`

**الـ Batches:**

| Endpoint | الوظيفة |
| --- | --- |
| `GET/POST /api/admin/shein/batches` | القائمة / إنشاء |
| `GET /api/admin/shein/batches/{batchId}` | batch بطلباته و `financials` |
| `PUT .../batches/{batchId}/costs` | تعديل التكاليف |
| `POST .../batches/{batchId}/arrived` | `{arrivedAt}`، مرة واحدة بس |

```json
{
  "requestIds": [1, 2, 3],
  "orderedAt": "2026-12-08T00:00:00Z",
  "sheinOrderNumber": "…",
  "notes": "…",
  "exchangeRate": null,
  "totalPaidToShein": null,
  "totalShipping": null
}
```

- كل الطلبات لازم تكون `Confirmed` + العربون مدفوع + مش في batch تاني + **من نفس الدولة**.
- `exchangeRate` فاضي = سعر الدولة الحالي. التكاليف ممكن تتدخل بعدين من `/costs`.
- body الـ costs: `exchangeRate, totalPaidToShein, totalShipping, sheinOrderNumber, notes`.

**`financials`:**

| الحقل | المعنى |
| --- | --- |
| `itemCount` | مجموع الكميات |
| `expectedSheinTotal` | المتوقع من العروض |
| `totalPaidToShein`, `paidDifference` | المدفوع فعلًا، والفرق |
| `totalShipping`, `shippingPerItem` | الشحن ونصيب كل قطعة |
| `costLocal` | التكلفة بالعملة المحلية |
| `revenue` | الإيراد (من غير الطلبات الفاشلة) |
| `localShippingCollected` | الشحن المحلي (مش ربح) |
| `profit` | `revenue − costLocal` |

### 13.5 الشات (Inbox)

| Endpoint | الوظيفة |
| --- | --- |
| `GET /api/admin/conversations` | الـ Inbox |
| `GET /api/admin/conversations/unread-count` | العدد للـ badge |
| `GET/POST /api/admin/orders/{orderId}/messages` | شات طلب |
| `GET/POST /api/admin/shein/requests/{requestId}/messages` | شات SHEIN |
| `POST /api/admin/conversations/{conversationId}/close` | قفل (read-only) |
| `POST /api/admin/conversations/{conversationId}/reopen` | فتح تاني |

- Query الـ Inbox: `needsReply?` (آخر رسالة من العميل)، `closed?`، `search?` (رقم الطلب أو `SHEIN-<id>`)، `page, pageSize`.
- الرسايل: نفس Query و Body العميل (قسم 11). الأدمن يقدر يبدأ المحادثة.
- أي أدمن يقرا المحادثة بتتعلم مقروءة لكل الأدمنز.

### 13.6 الأدوار والأمان والنظام

| Endpoint | ملاحظة |
| --- | --- |
| `GET/POST /api/roles` | Body: `{name}` |
| `GET/PUT/DELETE /api/roles/{roleId}` | Admin و Customer مينفعش يتعدلوا |
| `GET /api/admin/users` | المستخدمين + `X-Total-Count` |
| `GET /api/admin/users/{userId}` | مستخدم واحد |
| `GET /api/users/{userId}/roles` | أدوار مستخدم |
| `PUT/DELETE /api/users/{userId}/roles/{roleId}` | من غير body، 204 |
| `GET/PUT /api/admin/security/rate-limits` | حدود الطلبات |
| `GET /api/system/ping` | Anonymous: الـ API شغال؟ |
| `GET /api/system/database` | Anonymous: الداتابيز متصلة؟ (503 لو لأ) |

**قائمة المستخدمين:** `GET /api/admin/users?search=&role=&page=&pageSize=`

- `search` (لحد 100 حرف): كلمات من الاسم أو الإيميل بأي ترتيب. `role`: اسم دور زي `Admin` أو `Company` أو `Customer`.
- الأحدث الأول. العدد الكلي في `X-Total-Count`.

```json
[{
  "id": "guid", "fullName": "Demo North", "email": "demo-north@example.com",
  "isActive": true, "isLockedOut": false,
  "roles": ["Company"],
  "companies": [{ "id": 9, "name": "Demo North Company", "isActive": true }]
}]
```

- `isLockedOut: true` = محظور مؤقتًا بسبب باسورد غلط كتير.
- استخدم `id` في endpoints الأدوار وربط الحسابات بالشركات. مش موجود ← `404 user_not_found`.
- حذف دور مستخدم ← `409 role_in_use`. شيل آخر Admin ← `409 last_admin`.
- بعد تغيير الأدوار، المستخدم يعمل refresh أو login عشان التوكن يتحدث.

**Body الـ rate-limits:**

```json
{
  "loginMaxFailures": 5,
  "loginWindowMinutes": 15,
  "loginBlockMinutes": 15,
  "registerPerHour": 5,
  "chatMessagesPerMinute": 20,
  "refreshPerMinute": 30
}
```

محاولات الدخول من 1 لـ 100، والدقايق من 1 لـ 1440، والباقي من 1 لـ 10000. التغيير بيطبق فورًا.

---

## 14. سلاسل الاعتماد

### أ) من الكتالوج لحد ما المنتج يتباع

```text
POST /api/companies ──► POST /api/companies/{id}/users
        │
        └──► POST /api/brands {companyId}
             (أو PUT /api/brands/{id}/companies/{companyId})

POST /api/categories ─┐
                      ├──► POST /api/products {categoryId, brandId?}
POST /api/brands ─────┘            │
                                   │
POST /api/attributes ──► POST /api/attributes/{id}/values
                                   │
                                   ▼
          POST /api/products/{productId}/variants
                                   │
                                   ▼
   الأدمن أو الشركة:
   PUT /api/companies/{companyId}/products/{productId}/offers/{variantId}
                                   │
                                   ▼
          POST /api/products/{productId}/images   (اختياري)
                                   │
                                   ▼
          POST /api/products/{productId}/publish
                                   │
                                   ▼
          GET /api/storefront/products  ← المنتج يظهر للعميل
```

### ب) رحلة الشراء للعميل

```text
POST /auth/register ► POST /auth/login ► GET /auth/me
                                             │
GET /storefront/products ► GET /storefront/products/{id}
                                             │ variants[].id + offers[].companyId
                                             ▼
                      POST /cart/items ► GET/PUT/DELETE /cart
                                             │
GET /delivery ► POST /addresses {deliveryZoneId}
                                             │ addressId
                                             ▼
                 GET /orders/checkout-preview?addressId=
                                             ▼
                 POST /orders/checkout {addressId}
                                             ▼
          GET /orders, GET /orders/{id}, /orders/{id}/messages
```

### ج) دورة حياة الطلب

```text
checkout ► Pending ─(Admin confirm)► Confirmed ─(الشركة تبدأ)► Processing
             │
             └─ العميل cancel (بس وهو Pending)

كل Part:
Pending ─(Company)► Preparing ─(Company)► SentToWarehouse
        ─(Admin receive)► ReceivedAtWarehouse

كل الأجزاء اتستلمت ► Admin ship ► Shipped ► Admin deliver ► Delivered

مشكلة في منتج:
Company/Admin problem ► ProblemReported ► إشعار للعميل ► decision
  Wait   ► CustomerWaiting ─(Company resolve)► Active
  Remove ► Removed (الإجمالي يقل)

Admin cancel متاح لحد قبل Shipped.
```

### د) SHEIN

```text
GET /shein/countries ► POST /shein/requests
        ► (Admin) PUT .../quote ► رسالة SheinQuote في الشات
        ► GET /addresses ► POST /shein/requests/{id}/accept (أو reject)
        ► (Admin) PUT .../deposit
        ► (Admin) POST /admin/shein/batches {requestIds}
        ► POST .../batches/{id}/arrived
        ► POST .../requests/{id}/deliver   (أو fail ► refund)
```

### هـ) إيه اللي بيأثر على إيه

| لما يحصل ده | بيأثر على |
| --- | --- |
| حذف Offer | السطر بيتشال من **كل السلات** |
| تغيير السعر/الخصم | السلة فورًا، والطلبات القديمة لأ |
| تعطيل منتج/تصنيف/براند/شركة | يختفي من المتجر، والسلة `isAvailable: false` |
| إلغاء نشر منتج | نفس اللي فوق |
| إضافة/تعديل منتج | البحث بيشوفه بعد دقيقة بالكتير |
| reset password | كل الأجهزة بتطلع (refresh بيبطل) |
| تعديل/حذف عنوان | الطلبات القديمة مش بتتغير |
| تغيير رسوم محافظة | الطلبات الجديدة بس |
| الأدمن يعمل confirm | الشركات تشوف أجزاءها، وكل جزء ليه `dueAt` |
| الأدمن يبعت quote لـ SHEIN | رسالة System في الشات + العميل يقدر يقبل |
| رسالة شات جديدة | إشعار `NewMessage` + `unreadCount` يزيد |
| جزء متأخر | إشعار `OrderPartLate` للشركة والأدمنز (مرة واحدة) |

---

## 15. Enums

| Enum | القيم |
| --- | --- |
| OrderStatus | `Pending, Confirmed, Processing, Shipped, Delivered, Cancelled` |
| OrderItemStatus | `Active, ProblemReported, CustomerWaiting, Removed` |
| ShipmentStatus (Part) | `Pending, Preparing, SentToWarehouse, ReceivedAtWarehouse, Cancelled` |
| DelayReason | `OutOfStock, SupplierDelay, CarrierDelay, CompanyNotResponding, Other` |
| OrderItemProblem | `OutOfStock, Damaged, Other` |
| Decision | `Wait, Remove` |
| PaymentMethod | `CashOnDelivery, OnlineGateway` |
| PaymentStatus | `Pending, Paid, Failed, Refunded` |
| NotificationType | `ItemProblem, OrderPartLate, OrderShipped, OrderCancelled, NewMessage` |
| SheinRequestStatus | `Submitted, Quoted, Confirmed, Rejected, OrderedFromShein, Arrived, Delivered, Cancelled, Failed` |
| SheinFailureReason | `NotArrived, WrongOrDamaged, BatchProblem` |
| SheinRefundStatus | `Pending, Refunded` |
| ChatSender | `Customer, Admin, System` |
| ChatMessageKind | `Text, SheinQuote` |

---

## 16. كل أكواد الأخطاء

الـ `message` بيرجع من الـ API بلغة `Accept-Language`. الجدول ده عشان تعرف تتعامل مع كل `code`.

### عامة

| code | HTTP | المعنى |
| --- | --- | --- |
| `validation_failed` | 400 | فيه حقول مش صحيحة، شوف `errors` |
| `invalid_request` | 400 | الطلب مش صحيح (JSON بايظ مثلًا) |
| `unauthorized` | 401 | التوكن مش موجود أو غلط أو انتهى |
| `forbidden` | 403 | مش مسموح |
| `not_found` | 404 | العنوان مش موجود في الـ API |
| `company_not_found` | 404 | الشركة مش موجودة |
| `method_not_allowed` | 405 | الـ HTTP method غلط |
| `concurrent_update` | 409 | حد عدّل نفس البيانات في نفس الوقت |
| `unsupported_media_type` | 415 | ابعت JSON |
| `too_many_requests` | 429 | طلبات كتير |
| `server_error` | 500 | مشكلة عندنا، ابعت الـ traceId |

### Auth والأدوار

| code | HTTP | المعنى |
| --- | --- | --- |
| `registration_failed` | 400 | فشل إنشاء الحساب (إيميل مستخدم مثلًا) |
| `invalid_company_user` | 400 | اختار حساب موجود ونشط |
| `role_operation_failed` | 400 | العملية فشلت |
| `invalid_credentials` | 401 | بيانات الدخول غلط |
| `invalid_refresh_token` | 401 | الـ refresh غلط أو انتهى ← logout |
| `company_user_not_found` | 404 | الحساب مش مربوط بالشركة |
| `user_not_found` | 404 | المستخدم مش موجود |
| `role_not_found` | 404 | الدور مش موجود |
| `duplicate_role` | 409 | اسم الدور موجود |
| `last_admin` | 409 | مينفعش تشيل آخر أدمن |
| `role_in_use` | 409 | شيل الدور من المستخدمين الأول |
| `system_role` | 409 | Admin و Customer مينفعش يتعدلوا |
| `too_many_attempts` | 429 | محاولات دخول أو أكواد reset غلط كتير |
| `invalid_reset_code` | 400 | كود الـ reset غلط أو انتهى |
| `password_reset_failed` | 400 | الباسورد ما اتغيرتش، جرب غيرها |
| `invalid_rate_limits` | 400 | أرقام الحدود برة المسموح |

### الكتالوج

| code | HTTP | المعنى |
| --- | --- | --- |
| `invalid_brand` | 400 | البراند مش موجود |
| `invalid_brand_name` | 400 | اكتب اسم البراند |
| `invalid_category` | 400 | التصنيف مش موجود |
| `invalid_company` | 400 | الشركة مش موجودة |
| `invalid_company_variant` | 400 | براند المنتج مش مربوط بالشركة |
| `invalid_parent` | 400 | التصنيف الأب مش موجود |
| `category_cycle` | 400 | التصنيف مينفعش يتبع نفسه أو أبناءه |
| `invalid_options` | 400 | قيم الاختيارات غلط أو متكررة |
| `invalid_filter` | 400 | IDs الفلاتر والأسعار لازم موجبة |
| `invalid_price_range` | 400 | أقل سعر أكبر من أعلى سعر |
| `invalid_sort` | 400 | قيمة sort مش معروفة |
| `invalid_search` | 400 | البحث أطول من 100 حرف |
| `image_required` | 400 | اختار ملف صورة |
| `image_too_large` | 400 | الصورة أكبر من 5 ميجا |
| `invalid_image_type` | 400 | JPEG أو PNG أو WebP بس |
| `invalid_image_variant` | 400 | الـ Variant مش من المنتج ده |
| `product_image_not_found` | 404 | الصورة مش موجودة |
| `product_not_ready` | 409 | المنتج مش جاهز للنشر، شوف `errors` |
| `invalid_discount_price` | 400 | سعر الخصم غلط |
| `discount_price_required` | 400 | تواريخ خصم من غير سعر خصم |
| `invalid_discount_period` | 400 | نهاية الخصم قبل بدايته |
| `discount_already_ended` | 400 | نهاية الخصم لازم في المستقبل |
| `attribute_not_found` | 404 | الاختيار مش موجود |
| `value_not_found` | 404 | القيمة مش موجودة |
| `brand_not_found` | 404 | البراند مش موجود |
| `company_brand_not_found` | 404 | البراند مش موجود |
| `category_not_found` | 404 | التصنيف مش موجود |
| `product_not_found` | 404 | المنتج مش موجود |
| `variant_not_found` | 404 | الـ Variant مش موجود |
| `company_offer_not_found` | 404 | العرض مش موجود |
| `duplicate_company` | 409 | اسم الشركة موجود |
| `duplicate_brand` | 409 | اسم البراند موجود |
| `duplicate_company_brand` | 409 | اسم البراند موجود |
| `duplicate_slug` | 409 | الـ slug مستخدم |
| `duplicate_attribute` | 409 | اسم الاختيار مستخدم |
| `duplicate_value` | 409 | القيمة موجودة في الاختيار |
| `duplicate_sku` | 409 | SKU أو باركود أو تركيبة مستخدمة |
| `duplicate_barcode` | 409 | نفس اللي فوق |
| `duplicate_selection` | 409 | نفس اللي فوق |
| `duplicate_variant` | 409 | نفس اللي فوق |
| `duplicate_company_offer` | 409 | العرض موجود بالفعل |
| `company_in_use` | 409 | الشركة ليها براندات |
| `brand_in_use` | 409 | البراند ليه شركات أو منتجات |
| `company_brand_in_use` | 409 | نفس اللي فوق |
| `category_in_use` | 409 | التصنيف فيه أبناء أو منتجات |
| `product_in_use` | 409 | المنتج ليه variants أو صور |
| `attribute_in_use` | 409 | الاختيار فيه قيم |
| `value_in_use` | 409 | القيمة مستخدمة في variant |
| `variant_in_use` | 409 | الـ Variant في سلة أو طلب |

### العناوين والسلة والتوصيل

| code | HTTP | المعنى |
| --- | --- | --- |
| `invalid_address` | 400 | بيانات العنوان ناقصة |
| `invalid_delivery_zone` | 400 | اختار محافظة متاحة |
| `invalid_quantity` | 400 | الكمية لازم أكبر من صفر |
| `offer_unavailable` | 400 | العرض مش متاح للشراء |
| `invalid_delivery_settings` | 400 | حد التوصيل المجاني غلط |
| `address_not_found` | 404 | العنوان مش موجود |
| `cart_item_not_found` | 404 | السطر مش في السلة |
| `delivery_zone_not_found` | 404 | المحافظة مش موجودة |
| `insufficient_stock` | 409 | الكمية أكبر من المخزون |
| `cart_conflict` | 409 | السلة اتعدلت في نفس الوقت |
| `duplicate_delivery_zone` | 409 | اسم المحافظة موجود |

### الطلبات

| code | HTTP | المعنى |
| --- | --- | --- |
| `address_zone_required` | 400 | العنوان محتاج محافظة |
| `invalid_decision` | 400 | اختار Wait أو Remove |
| `invalid_delay` | 400 | سبب التأخير ناقص |
| `invalid_item_problem` | 400 | نوع المشكلة ناقص |
| `invalid_part_status` | 400 | اختار Preparing أو SentToWarehouse |
| `notification_not_found` | 404 | الإشعار مش موجود |
| `order_item_not_found` | 404 | المنتج مش في الطلب |
| `order_part_not_found` | 404 | الجزء مش موجود |
| `cart_empty` | 409 | السلة فاضية |
| `invalid_order_status` | 409 | الإجراء مش مسموح في الحالة دي |
| `part_has_open_problems` | 409 | فيه مشكلة لسه ما اتحلتش |
| `parts_not_received` | 409 | لازم كل الأجزاء توصل المخزن |

### الشات

| code | HTTP | المعنى |
| --- | --- | --- |
| `invalid_message` | 400 | الرسالة فاضية أو أطول من 2000 |
| `invalid_image_url` | 400 | لينك الصورة لازم https |
| `invalid_pagination` | 400 | page أو pageSize برة المسموح |
| `order_not_found` | 404 | الطلب مش موجود |
| `shein_request_not_found` | 404 | طلب SHEIN مش موجود |
| `conversation_not_found` | 404 | المحادثة مش موجودة |
| `conversation_closed` | 409 | المحادثة مقفولة |
| `chat_conflict` | 409 | الرسالة ما اتبعتتش، حاول تاني |

### SHEIN

| code | HTTP | المعنى |
| --- | --- | --- |
| `invalid_shein_request` | 400 | بيانات الطلب غلط |
| `invalid_images` | 400 | من 1 لـ 5 لينكات https |
| `invalid_product_url` | 400 | لينك المنتج غلط |
| `shein_country_unavailable` | 400 | الدولة مش متاحة |
| `invalid_shein_country` | 400 | بيانات الدولة غلط |
| `invalid_quote` | 400 | بيانات عرض السعر غلط |
| `price_below_cost` | 400 | سعر العميل أقل من التكلفة |
| `invalid_price` | 400 | السعر النهائي لازم أكبر من صفر |
| `deposit_required` | 400 | اكتب قيمة العربون |
| `deposit_is_calculated` | 400 | العربون بيتحسب تلقائي |
| `invalid_deposit` | 400 | قيمة العربون غلط |
| `invalid_deposit_payment` | 400 | العربون المدفوع غلط |
| `invalid_batch` | 400 | بيانات الـ batch غلط |
| `batch_mixed_countries` | 400 | الطلبات من دول مختلفة |
| `invalid_failure` | 400 | سبب الفشل غلط |
| `invalid_refund` | 400 | تاريخ الرد في المستقبل |
| `shein_country_not_found` | 404 | الدولة مش موجودة |
| `shein_batch_not_found` | 404 | الـ batch مش موجود |
| `duplicate_shein_country` | 409 | اسم الدولة موجود |
| `invalid_status` | 409 | الإجراء مش مسموح في الحالة دي |
| `quote_expired` | 409 | عرض السعر انتهى |
| `deposit_paid` | 409 | العربون اتدفع، مينفعش إلغاء |
| `batch_request_not_eligible` | 409 | طلب مش جاهز للـ batch |
| `batch_already_arrived` | 409 | الوصول اتسجل قبل كده |
| `refund_not_pending` | 409 | مفيش رد عربون معلّق |

---

## 17. الحاجات اللي مش موجودة لسه (متبنيش عليها)

- رفع ملفات لغير صور المنتجات: لوجو الشركة والبراند وصورة التصنيف وصور SHEIN والشات لسه لينكات https.
- total count في باقي القوائم (موجود في المتجر والمستخدمين بس).
- إرسال الإيميل فعلًا (forgot password بيكتب في اللوج لحد ما يتربط مزود)، وLogout من السيرفر.
- دفع أونلاين (Cash on Delivery بس).
- Real-time (WebSocket): كله Polling.
- رسايل WhatsApp لسه بتتسجل في اللوج بس.
- إلغاء طلب SHEIN بعد دفع العربون.
- انتهاء صلاحية السلة، حجز المخزون في السلة، والشراء من غير حساب.

---

## 18. حسابات الديمو (Development بس، بعد `--seed-demo`)

| Email | الدور |
| --- | --- |
| `demo-admin@example.com` | Admin |
| `demo-north@example.com` | Company (Demo North) |
| `demo-south@example.com` | Company (Demo South) |
| `demo-customer@example.com` | Customer |

- الباسورد في `appsettings.Development.json` (`DemoData:Password`).
- فيه منتجين: `Demo Phone` (الشركتين بأسعار مختلفة) و `Demo Generic Charger` (من غير براند).
