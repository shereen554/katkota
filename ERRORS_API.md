# API errors

Every error response (4xx and 5xx) has the same JSON shape, so the frontend can handle all errors in one place.

```json
{
  "code": "validation_failed",
  "message": "Some fields are not valid. Check the errors list.",
  "traceId": "0HNQ9FU2CLM6M:00000001",
  "errors": [
    { "field": "phone", "message": "Enter a valid phone number (7 to 30 digits, optional leading +)." },
    { "field": "deliveryZoneId", "message": "Choose an available governorate." }
  ]
}
```

| Field | Meaning |
| --- | --- |
| `code` | Stable code for program checks (`if (error.code === "insufficient_stock")`). Never translated. |
| `message` | Text to show the user, in English by default, or Arabic with `Accept-Language: ar`. |
| `traceId` | Request id; also in the `X-Trace-Id` header. Send it to support; it matches the server log. |
| `errors` | Per-field problems: `field` is the JSON name you sent (camelCase, e.g. `items[0].quantity`), or `null` for the whole body. Empty for non-field errors. |
| `retryAfterSeconds` | Only with `429`: seconds to wait (also the `Retry-After` header). |

## How to handle it in the frontend

1. **400 `validation_failed`**: show each `errors[i].message` under the input named `errors[i].field`; a `null`
   field is a form-level message.
2. **400 / 404 / 409 with another code**: business rule. Show `message`; use `code` for special flows
   (e.g. `insufficient_stock` → back to the cart, `address_zone_required` → edit the address).
3. **401 `unauthorized`**: refresh the token once (`POST /api/auth/refresh`); if that returns
   `invalid_refresh_token`, sign the user out.
4. **403 `forbidden`**: the user is signed in but not allowed; do not retry.
5. **409 `concurrent_update`**: someone changed the same record at the same moment; reload it and let the user retry.
6. **429**: disable the button for `retryAfterSeconds`.
7. **500 `server_error`**: generic message plus `traceId`; do not assume the action succeeded.

## Validation messages

- Missing or wrong fields (DataAnnotations): one entry per field with a clear message.
- Wrong JSON type, e.g. `"quantity": "abc"`: `This value has the wrong type or format.`
- Unknown enum name, in the body or the query string: `Use one of: OutOfStock, SupplierDelay, ...` (lists the
  allowed values).
- Broken JSON: `invalid_request` with `The request body is not valid JSON.`; missing body: `The request body is required.`
- Wrong `Content-Type`: `415 unsupported_media_type`.

## All error codes

Generated from the code on 2026-11-24. Messages with `{0}` are filled in by the API.

### General

| code | HTTP | message (en) | الرسالة (ar) |
| --- | --- | --- | --- |
| `company_not_found` | 404 | Company not found. | الشركة غير موجودة. |
| `concurrent_update` | 409 | This was changed by someone else at the same time. Reload and try again. | حد تاني عدّل نفس البيانات في نفس الوقت. حدّث الصفحة وحاول تاني. |
| `forbidden` | 403 | You do not have permission to do this. | مش مسموحلك تعمل الإجراء ده. |
| `invalid_request` | 400 | The request is not valid. | الطلب مش صحيح. |
| `method_not_allowed` | 405 | This HTTP method is not allowed for this address. | طريقة الطلب دي (HTTP method) مش مسموحة للعنوان ده. |
| `not_found` | 404 | This address does not exist in the API. | العنوان ده مش موجود في الـ API. |
| `server_error` | 500 | Something went wrong on our side. Try again; if it keeps happening, send the traceId to support. | حصلت مشكلة عندنا. حاول تاني، ولو اتكررت ابعت الـ traceId للدعم. |
| `too_many_requests` | 429 | Too many requests. Try again in {0} minute(s). | طلبات كتير. حاول تاني بعد {0} دقيقة. |
| `unauthorized` | 401 | Please sign in again: the access token is missing, invalid or expired. | من فضلك سجّل الدخول تاني: التوكن مش موجود أو غلط أو انتهى. |
| `unsupported_media_type` | 415 | Send the request body as JSON (Content-Type: application/json). | ابعت جسم الطلب بصيغة JSON (Content-Type: application/json). |
| `validation_failed` | 400 | Some fields are not valid. Check the errors list. | فيه حقول مش صحيحة. راجع قائمة errors. |

### Auth

| code | HTTP | message (en) | الرسالة (ar) |
| --- | --- | --- | --- |
| `company_user_not_found` | 404 | This account is not linked to the company. | هذا الحساب غير مرتبط بالشركة. |
| `duplicate_role` | 409 | A role with this name already exists. | يوجد دور بهذا الاسم بالفعل. |
| `invalid_company_user` | 400 | Choose an existing active account. | اختر حسابًا موجودًا ونشطًا. |
| `invalid_credentials` | 401 | Unable to sign in. Check your details or try again later. | تعذر تسجيل الدخول. تأكد من بياناتك أو حاول مرة أخرى لاحقًا. |
| `invalid_refresh_token` | 401 | The refresh token is invalid or expired. Please sign in again. | الـ refresh token غلط أو انتهى. سجّل الدخول تاني. |
| `last_admin` | 409 | The last active administrator cannot be removed. | لا يمكن إزالة آخر مسؤول نشط. |
| `registration_failed` | 400 | Unable to create your account. Check your email and password requirements, or sign in if you already have an account. | تعذر إنشاء الحساب. تأكد من صحة البريد الإلكتروني ومتطلبات كلمة المرور، أو سجّل الدخول إذا كان لديك حساب. |
| `role_in_use` | 409 | Remove user assignments before deleting the role. | أزل تعيينات المستخدمين قبل حذف الدور. |
| `role_operation_failed` | 400 | The operation failed. Check the input and try again. | تعذر تنفيذ العملية. تحقق من البيانات وحاول مرة أخرى. |
| `system_role` | 409 | The built-in Admin and Customer roles cannot be renamed or deleted. | لا يمكن تعديل أو حذف دور Admin أو Customer الأساسي. |
| `too_many_attempts` | 429 | Too many wrong attempts. Try again in {0} minute(s). | محاولات غلط كتير. حاول تاني بعد {0} دقيقة. |
| `user_not_found` | 404 | User not found. | المستخدم غير موجود. |

### Security

| code | HTTP | message (en) | الرسالة (ar) |
| --- | --- | --- | --- |
| `invalid_rate_limits` | 400 | Check the limits: login failures 1-100, minutes 1-1440, other limits 1-10000. | راجع الأرقام: محاولات الدخول من 1 لـ 100، والدقايق من 1 لـ 1440، وباقي الحدود من 1 لـ 10000. |

### Catalog

| code | HTTP | message (en) | الرسالة (ar) |
| --- | --- | --- | --- |
| `attribute_in_use` | 409 | Delete its values before deleting this attribute. | احذف قيم الاختيار أولًا. |
| `attribute_not_found` | 404 | Attribute not found. | الاختيار غير موجود. |
| `brand_in_use` | 409 | Remove company links and related products before deleting this brand, or deactivate it. | أزل ارتباط الشركات والمنتجات قبل حذف العلامة التجارية، أو عطّلها. |
| `brand_not_found` | 404 | Brand not found. | العلامة التجارية غير موجودة. |
| `category_cycle` | 400 | A category cannot be its own parent or a descendant of itself. | لا يمكن جعل التصنيف تابعًا لنفسه أو لأحد تصنيفاته الفرعية. |
| `category_in_use` | 409 | Move or delete related subcategories and products before deleting this category. | انقل أو احذف التصنيفات الفرعية والمنتجات المرتبطة قبل حذف التصنيف. |
| `category_not_found` | 404 | Category not found. | التصنيف غير موجود. |
| `company_brand_in_use` | 409 | Remove company links and related products before deleting this brand, or deactivate it. | أزل ارتباط الشركات والمنتجات قبل حذف العلامة التجارية، أو عطّلها. |
| `company_brand_not_found` | 404 | Brand not found. | العلامة التجارية غير موجودة. |
| `company_in_use` | 409 | Move or delete related brands before deleting this company, or deactivate it. | انقل أو احذف العلامات التجارية المرتبطة قبل حذف الشركة، أو عطّلها. |
| `company_offer_not_found` | 404 | Company offer not found. | عرض الشركة غير موجود. |
| `discount_already_ended` | 400 | The discount end date must be in the future. | تاريخ نهاية الخصم يجب أن يكون في المستقبل. |
| `discount_price_required` | 400 | Enter the discounted price when sending discount dates. | أدخل السعر بعد الخصم عند إرسال تواريخ الخصم. |
| `duplicate_attribute` | 409 | This attribute name is already in use. | اسم الاختيار مستخدم بالفعل. |
| `duplicate_barcode` | 409 | SKU, barcode, or this combination of options is already in use. | رمز النسخة أو الباركود أو تركيبة الاختيارات مستخدمة بالفعل. |
| `duplicate_brand` | 409 | This brand name is already in use. | اسم العلامة التجارية مستخدم بالفعل. |
| `duplicate_company` | 409 | This company name is already in use. | اسم الشركة مستخدم بالفعل. |
| `duplicate_company_brand` | 409 | This brand name is already in use. | اسم العلامة التجارية مستخدم بالفعل. |
| `duplicate_company_offer` | 409 | An offer for this company and variant already exists. | يوجد عرض بالفعل لهذه الشركة ونسخة المنتج. |
| `duplicate_selection` | 409 | SKU, barcode, or this combination of options is already in use. | رمز النسخة أو الباركود أو تركيبة الاختيارات مستخدمة بالفعل. |
| `duplicate_sku` | 409 | SKU, barcode, or this combination of options is already in use. | رمز النسخة أو الباركود أو تركيبة الاختيارات مستخدمة بالفعل. |
| `duplicate_slug` | 409 | This category slug is already in use. | رابط التصنيف مستخدم بالفعل. |
| `duplicate_value` | 409 | This value already exists for the attribute. | هذه القيمة موجودة بالفعل داخل الاختيار. |
| `duplicate_variant` | 409 | SKU, barcode, or this combination of options is already in use. | رمز النسخة أو الباركود أو تركيبة الاختيارات مستخدمة بالفعل. |
| `invalid_brand` | 400 | Choose an existing, non-deleted brand. | اختر علامة تجارية موجودة وغير محذوفة. |
| `invalid_brand_name` | 400 | Enter the brand name. | أدخل اسم العلامة التجارية. |
| `invalid_category` | 400 | Choose an existing, non-deleted category. | اختر تصنيفًا موجودًا وغير محذوف. |
| `invalid_company` | 400 | Choose an existing, non-deleted company. | اختر شركة موجودة وغير محذوفة. |
| `invalid_company_variant` | 400 | Choose a variant whose brand is linked to this company. | اختر نسخة منتج علامتها التجارية مرتبطة بهذه الشركة. |
| `invalid_discount_period` | 400 | The discount end date must be after its start date. | تاريخ نهاية الخصم يجب أن يكون بعد تاريخ بدايته. |
| `invalid_discount_price` | 400 | The discounted price must be greater than zero, lower than the price, and have at most 2 decimal places. | السعر بعد الخصم يجب أن يكون أكبر من صفر وأقل من السعر، وبحد أقصى رقمين عشريين. |
| `invalid_filter` | 400 | Filter IDs must be greater than zero. | أرقام الفلاتر لازم تكون أكبر من صفر. |
| `invalid_options` | 400 | Choose valid values from distinct active attributes, without duplicates. | اختر قيمًا صحيحة من اختيارات نشطة ومختلفة دون تكرار. |
| `invalid_parent` | 400 | The parent category does not exist or has been deleted. | التصنيف الأب غير موجود أو محذوف. |
| `product_in_use` | 409 | Remove related variants and images first, or deactivate the product. | احذف متغيرات المنتج والصور المرتبطة أولًا أو عطّل المنتج. |
| `product_not_found` | 404 | Product not found. | المنتج غير موجود. |
| `role_not_found` | 404 | Role not found. | الدور غير موجود. |
| `value_in_use` | 409 | This value is used by a product variant. | هذه القيمة مستخدمة في نسخة منتج. |
| `value_not_found` | 404 | Attribute value not found. | قيمة الاختيار غير موجودة. |
| `variant_in_use` | 409 | This variant is used by a cart, order, or image. | نسخة المنتج مرتبطة بسلة أو طلب أو صورة. |
| `variant_not_found` | 404 | Product variant not found. | نسخة المنتج غير موجودة. |

### Addresses

| code | HTTP | message (en) | الرسالة (ar) |
| --- | --- | --- | --- |
| `address_not_found` | 404 | Address not found. | العنوان غير موجود. |
| `invalid_address` | 400 | Enter full name, phone, country, city and street. | أدخل الاسم الكامل ورقم الهاتف والدولة والمدينة والشارع. |
| `invalid_delivery_zone` | 400 | Choose an available governorate. | اختار محافظة متاحة. |

### Cart

| code | HTTP | message (en) | الرسالة (ar) |
| --- | --- | --- | --- |
| `cart_conflict` | 409 | The cart was changed at the same time. Try again. | تم تعديل السلة في نفس الوقت. حاول مرة أخرى. |
| `cart_item_not_found` | 404 | Cart item not found. | عنصر السلة غير موجود. |
| `insufficient_stock` | 409 | The requested quantity is more than the available stock. | الكمية المطلوبة أكبر من المخزون المتاح. |
| `invalid_quantity` | 400 | Quantity must be greater than zero. | يجب أن تكون الكمية أكبر من صفر. |
| `offer_unavailable` | 400 | This company offer is not available for purchase. | عرض الشركة هذا غير متاح للشراء. |

### Delivery

| code | HTTP | message (en) | الرسالة (ar) |
| --- | --- | --- | --- |
| `delivery_zone_not_found` | 404 | Governorate not found. | المحافظة غير موجودة. |
| `duplicate_delivery_zone` | 409 | A governorate with this name already exists. | فيه محافظة بنفس الاسم بالفعل. |
| `invalid_delivery_settings` | 400 | The free-delivery threshold must be greater than zero with at most 2 decimals, or empty to switch it off. | الحد الأدنى للتوصيل المجاني لازم يكون أكبر من صفر وبحد أقصى رقمين عشريين، أو فاضي لإيقافه. |

### Orders

| code | HTTP | message (en) | الرسالة (ar) |
| --- | --- | --- | --- |
| `address_zone_required` | 400 | This address needs an available governorate before checkout. Edit the address and choose one. | العنوان ده محتاج محافظة متاحة قبل إتمام الطلب. عدّل العنوان واختار المحافظة. |
| `cart_empty` | 409 | Your cart is empty. | السلة فاضية. |
| `invalid_decision` | 400 | Choose Wait or Remove. | اختر Wait أو Remove. |
| `invalid_delay` | 400 | Choose a delay reason; Other needs a note. | اختر سبب التأخير؛ واختيار Other محتاج ملاحظة. |
| `invalid_item_problem` | 400 | Choose a problem type; Other needs a note. | اختر نوع المشكلة؛ واختيار Other محتاج ملاحظة. |
| `invalid_order_status` | 409 | This action is not allowed in the order's current status. | هذا الإجراء غير مسموح في حالة الطلب الحالية. |
| `invalid_part_status` | 400 | Choose Preparing or SentToWarehouse. | اختر Preparing أو SentToWarehouse. |
| `notification_not_found` | 404 | Notification not found. | الإشعار غير موجود. |
| `order_item_not_found` | 404 | Order item not found. | المنتج غير موجود في الطلب. |
| `order_part_not_found` | 404 | Order part not found. | جزء الطلب غير موجود. |
| `part_has_open_problems` | 409 | An item in this part has an unresolved problem. | فيه منتج في الجزء ده عليه مشكلة لسه ما اتحلتش. |
| `parts_not_received` | 409 | All Company parts must be received at the warehouse before shipping. | لازم كل أجزاء الشركات توصل المخزن قبل الشحن. |

### Chat

| code | HTTP | message (en) | الرسالة (ar) |
| --- | --- | --- | --- |
| `chat_conflict` | 409 | The message was not sent. Please try again. | الرسالة ما اتبعتتش. حاول تاني. |
| `conversation_closed` | 409 | This conversation is closed. | المحادثة دي مقفولة. |
| `conversation_not_found` | 404 | Conversation not found. | المحادثة غير موجودة. |
| `invalid_image_url` | 400 | The image link must be a valid https link. | لينك الصورة لازم يكون لينك https صحيح. |
| `invalid_message` | 400 | Write a message (up to 2000 characters) or add an image link. | اكتب رسالة (حتى 2000 حرف) أو ضيف لينك صورة. |
| `invalid_pagination` | 400 | page must be 1 or more and pageSize (or take) between 1 and 100. | page لازم تكون 1 أو أكتر، وpageSize (أو take) من 1 لـ 100. |
| `order_not_found` | 404 | Order not found. | الطلب غير موجود. |
| `shein_request_not_found` | 404 | SHEIN request not found. | طلب SHEIN غير موجود. |

### SHEIN

| code | HTTP | message (en) | الرسالة (ar) |
| --- | --- | --- | --- |
| `batch_already_arrived` | 409 | This batch's arrival was already recorded. | تم تسجيل وصول هذه الدفعة بالفعل. |
| `batch_mixed_countries` | 400 | All requests in a batch must be from the same SHEIN country. | كل الطلبات في الدفعة لازم تكون من نفس دولة SHEIN. |
| `batch_request_not_eligible` | 409 | Every request must be Confirmed, have its deposit paid, and not be in another batch. | كل طلب لازم يكون Confirmed، ومدفوع عربونه، ومش موجود في دفعة تانية. |
| `deposit_is_calculated` | 400 | The deposit is calculated automatically from the configured percentage; do not send an amount. | العربون يُحسب تلقائيًا من النسبة المحددة في الإعدادات؛ لا ترسل قيمة. |
| `deposit_paid` | 409 | A deposit was already recorded for this request, so it cannot be cancelled here. | تم تسجيل عربون لهذا الطلب، فلا يمكن إلغاؤه من هنا. |
| `deposit_required` | 400 | Enter the required deposit amount. | أدخل قيمة العربون المطلوب. |
| `duplicate_shein_country` | 409 | A SHEIN country with this name already exists. | توجد دولة SHEIN بنفس الاسم بالفعل. |
| `invalid_batch` | 400 | Check the batch data: at least one request, dates not in the future, exchange rate greater than zero, costs not negative with at most 2 decimals. | راجع بيانات الدفعة: طلب واحد على الأقل، والتواريخ مش في المستقبل، وسعر الصرف أكبر من صفر، والتكاليف مش سالبة وبحد أقصى رقمين عشريين. |
| `invalid_deposit` | 400 | The deposit must be greater than zero, not above the final price, and have at most 2 decimal places. | يجب أن يكون العربون أكبر من صفر، ولا يتجاوز السعر النهائي، وبحد أقصى رقمين عشريين. |
| `invalid_deposit_payment` | 400 | The paid deposit must be greater than zero, not above the total, with at most 2 decimals, and not dated in the future. | العربون المدفوع لازم يكون أكبر من صفر، ولا يزيد عن الإجمالي، وبحد أقصى رقمين عشريين، وتاريخه مش في المستقبل. |
| `invalid_failure` | 400 | Choose a failure reason: NotArrived, WrongOrDamaged or BatchProblem. | اختر سبب الفشل: NotArrived أو WrongOrDamaged أو BatchProblem. |
| `invalid_images` | 400 | Add 1 to 5 valid https image links. | أضف من 1 إلى 5 لينكات صور صحيحة تبدأ بـ https. |
| `invalid_price` | 400 | The final price must be greater than zero. | يجب أن يكون السعر النهائي أكبر من صفر. |
| `invalid_product_url` | 400 | Enter a valid https product link. | أدخل لينك منتج صحيح يبدأ بـ https. |
| `invalid_quote` | 400 | Prices must be greater than zero with at most 2 decimals, the local shipping fee cannot be negative, and the quote expiry must be in the future. | الأسعار لازم تكون أكبر من صفر وبحد أقصى رقمين عشريين، ومصاريف الشحن المحلي لا تكون سالبة، وتاريخ انتهاء العرض لازم يكون في المستقبل. |
| `invalid_refund` | 400 | The refund date cannot be in the future. | تاريخ رد العربون لا يمكن أن يكون في المستقبل. |
| `invalid_shein_country` | 400 | Enter a country name (up to 100 characters), a 3-letter currency code and an exchange rate greater than zero (up to 6 decimals). | أدخل اسم الدولة (حتى 100 حرف)، وكود عملة من 3 حروف، وسعر صرف أكبر من صفر (حتى 6 أرقام عشرية). |
| `invalid_shein_request` | 400 | Check the request data: quantity 1-1000, contact name and phone are required, size and color up to 50 characters, notes up to 1000. | راجع بيانات الطلب: الكمية من 1 إلى 1000، والاسم ورقم الموبايل إجباريان، والمقاس واللون حتى 50 حرفًا، والملاحظات حتى 1000. |
| `invalid_status` | 409 | This action is not allowed in the request's current status. | هذا الإجراء غير مسموح في حالة الطلب الحالية. |
| `price_below_cost` | 400 | The Customer price must be greater than the SHEIN price converted with the current exchange rate. | سعر العميل لازم يكون أكبر من سعر SHEIN بعد تحويله بسعر العملة الحالي. |
| `quote_expired` | 409 | This quote has expired. Ask for a new quote. | عرض السعر انتهت صلاحيته. اطلب عرض سعر جديد. |
| `refund_not_pending` | 409 | There is no pending deposit refund for this request. | لا يوجد رد عربون معلّق لهذا الطلب. |
| `shein_batch_not_found` | 404 | SHEIN batch not found. | دفعة SHEIN غير موجودة. |
| `shein_country_not_found` | 404 | SHEIN country not found. | دولة SHEIN غير موجودة. |
| `shein_country_unavailable` | 400 | This SHEIN country is not available. | دولة SHEIN هذه غير متاحة. |
