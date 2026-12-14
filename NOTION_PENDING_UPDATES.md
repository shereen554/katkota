# Pending Notion updates

Checked against the live Notion page on 2026-11-22. The filters, out-of-stock visibility, single multi-Company
Order, status history, Company shipments and the SHEIN deposit/cost/Failed rules are now in Notion
(sections 5, 9, 15). Remaining gaps between Notion and the user's decisions / current code:

1. **Shared and optional Brand** (implemented in code): Notion section 5 still says each Brand belongs to one
   Company and each Product has one Brand; sections 3 and 4 still say "Create Brand under Company".
2. **Company prices and stock** (implemented in code): Notion sections 3–5 still put price and stock on the
   Variant. Code uses CompanyVariantOffer as the source of a Company's price and stock.
3. **"Offer" wording conflict** (clarified 2026-11-22: it means a discount): replace the two section 5
   price lines with the "Discount" text in BUSINESS_REVIEW.md's 2026-11-22 update, use "Discount" instead
   of "Offer" to avoid confusion with Company offers, and note in section 11 that a per-Company Variant
   discount is in scope while coupons and advanced promotions stay out.
4. **Company actor**: section 2 lists no Company actor, although Company accounts exist and section 9 now
   gives Companies order and shipment access.
5. **Chat for every order**: the 2026-11-18 decision (every regular and SHEIN order has a Customer–Admin chat)
   is still an open question in Notion 15.8.
6. **Overall Order status with several shipments** (e.g. PartiallyShipped): not decided.
7. **SHEIN shipping and currency** (decided 2026-11-23, see BUSINESS_REVIEW.md). Suggested text for section 15:

   > **Countries and exchange rates:** the Admin manages the SHEIN countries, each with its currency and current
   > exchange rate, and updates the rate whenever it changes.
   > **Request:** each request is for one SHEIN country. With the quote the Admin enters the item price on SHEIN
   > (in that country's currency), the Customer price and the deposit. The quote is rejected unless the Customer
   > price is greater than the SHEIN price x the current exchange rate.
   > **Batch costs:** a batch contains requests from one country. When creating it, the Admin selects the requests
   > ordered now and enters once: the exchange rate used for the whole batch (defaults to the current rate), the
   > total paid to SHEIN and the total international shipping. The system shows the difference between the total
   > paid and the sum of the requests' SHEIN prices. These values are not entered on each request.
   > **Shipping share:** the batch shipping is split equally per item; each request shows its share.
   > **Local shipping:** each request has its own local shipping cost, paid by the Customer and added to the
   > request total.
   > **Profit/loss:** calculated per batch: the Customer item prices of requests that did not fail, minus
   > (SHEIN total + batch shipping) x the batch exchange rate. Local shipping is collected from the Customer and
   > passed to the local carrier, so it is not counted as profit.
8. **SHEIN cancellation after deposit**: not in Notion. Code blocks Customer cancellation once a deposit is
   recorded until the refund rule is decided.
9. **Warehouse consolidation** (decided and implemented 2026-11-23): Notion section 9 still says the carrier collects
   from the Company. Suggested text: "Each Company sends its part of the Order (reference ORD-000123-A on the package)
   to our warehouse with its own carrier and tracking number. The Admin receives every part and ships one package to
   the Customer."
10. **Delays and item problems** (implemented): each Company has its own preparation time; a part past it is late and
   shown to the Admin and the Company; delay reasons from a fixed list; when an item is out of stock or has a problem,
   the Customer is notified (in-app and WhatsApp) and chooses to wait or remove it; without an answer the Order waits.
11. **Delivery fee for regular orders** (decided and implemented 2026-11-23). Suggested text for section 8: "Each
   address has a governorate. The Admin manages the delivery fee of each governorate and can set an order amount from
   which delivery is free (or switch it off). The fee is calculated at checkout and saved with the Order."
12. **Chat details** (implemented 2026-11-24): Notion 9 and 15.5 describe the chat; add that images are links for
   now, the Admin can close and reopen a conversation, and Admin replies notify the Customer in-app only (no WhatsApp).
