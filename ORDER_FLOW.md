# مسیر سفارش و تغییرات دیتابیس

اگر از کد شروع می‌کنی، اول [OrdersController](src/CloudCapacity.OrderManagement.Api/Controllers/OrdersController.cs) رو باز کن. ثبت درخواست از `POST /api/customers/{customerId}/orders` با هدر `Idempotency-Key` شروع می‌شه.

مشاهدهٔ ظرفیت از `GET /api/capacity?region=tehran` شروع می‌شه و ماندهٔ حساب‌های `Available` همان منطقه رو برمی‌گردونه. `region` اجباریه و مقدار خالی یا حذف‌شده `400` می‌گیره. هر آیتم پاسخ فقط `region` و `available` داره. نام منطقهٔ ناشناخته با `200` و `data: []` برمی‌گرده.

## ثبت سفارش

ثبت و تکمیل سفارش زیر قفل SQL Server برای همان مشتری اجرا می‌شن. اگر قفل درگیر باشه، درخواست `500` می‌گیره. ثبت با کلید تکراری سفارش قبلی رو برمی‌گردونه. مشتری می‌تونه با کلیدهای مختلف و در حد ظرفیت و سهمیه چند رزرو فعال داشته باشه. داخل تراکنش فقط حساب‌های Ledger درگیر با `UPDLOCK, ROWLOCK` و به ترتیب ثابت قفل می‌شن.


1. درخواست یک `region` در سطح سفارش و دقیقاً یک شیء `item` برای مشخصات VM داره. Controller با `body.Region` و `body.Item` یک `RegisterOrderCommand` می‌سازه و به MediatR می‌ده. `ValidationBehavior` قبل از Handler ورودی رو با `RegisterOrderCommandValidator` بررسی می‌کنه. ورودی نامعتبر `400` می‌گیره و تاریخچه بدون تغییر می‌مونه.
2. [RegisterOrderCommandHandler](src/CloudCapacity.OrderManagement.Service/CommandHandlers/Orders/RegisterOrderCommandHandler.cs) سفارش قبلی رو با شناسهٔ مشتری و `Idempotency-Key` پیدا می‌کنه. اگر سفارش هست، همان سفارش با وضعیت فعلیش برمی‌گرده، حتی اگر مشخصات VM در درخواست جدید فرق داشته باشه. این مسیر فقط خواندنه.
3. Handler قبل از باز کردن تراکنش، سقف سهمیه رو از کش یا API مستقل Customer Limits می‌گیره و وجود منطقه رو چک می‌کنه. Ruleها داخل تراکنش ظرفیت آزاد همان منطقه و مصرف سراسری مشتری، یعنی مجموع `Reserved + Allocated`، رو بررسی می‌کنن.
4. کمبود ظرفیت یا سهمیه پاسخ `400` با کد `CAPACITY_UNAVAILABLE` یا `CUSTOMER_QUOTA_EXCEEDED` می‌ده. با رد درخواست ثبت، تاریخچهٔ مشتری بدون تغییر می‌مونه و می‌شه با همان کلید دوباره تلاش کرد. اگر همهٔ منابع قابل رزرو باشن، تغییرات جدول زیر یک‌جا commit می‌شن.
5. EF موقع ذخیره، `RowVersion` سفارش، حساب‌های Ledger و IPهای تغییرکرده رو چک می‌کنه. برخورد هم‌زمان موقع ساخت ردیف جدید هم با کلیدهای یکتای دیتابیس مشخص می‌شه. در تعارض، Unit of Work تراکنش رو صریحاً rollback می‌کنه و API با `500` و `INTERNAL_ERROR` جواب می‌ده. اگر در retry با همان کلید، سفارش ثبت شده باشه، همان سفارش برمی‌گرده.

| جدول | تغییر در رزرو موفق |
|---|---|
| `Orders` | یک سفارش `Reserved` با شناسهٔ مشتری، منطقه، کلید و زمان انقضا. پیش‌فرض مهلت ۱۰ دقیقه است. |
| `OrderItem` | یک ردیف برای VM سفارش به همراه مقادیر درخواستی و آدرس‌های IP رزروشده. آرایهٔ `items` در پاسخ سفارش جدید یک عضو داره. منطقه در سطح سفارش قرار می‌گیره و `items[0].region` مقدار `null` داره. |
| `LedgerAccounts` | ماندهٔ حساب آزاد همان منطقه کم و ماندهٔ حساب رزرو سراسری مشتری زیاد می‌شه. حساب مشتری به‌ازای نوع منبع و وضعیت ساخته می‌شه و ستون منطقه‌اش خالیه. |
| `LedgerEntries` و `LedgerLine` | یک سند `Reserve` برای سفارش و دو خط برای هر انتقال. فقط خط حساب موجودی شرکت منطقه داره. |
| `IpAddresses` | روی هر IP رزروشده، `OrderId` همان سفارش ثبت می‌شه. |

مثلاً برای رزرو ۱۰۲۴ MiB RAM در تهران، سند یک خط `-1024` روی حساب آزاد تهران و یک خط `+1024` روی حساب رزرو مشتری داره. جمع دو خط صفره و ماندهٔ هر حساب بعد از انتقال هم روی خطش ثبت می‌شه.

## نهایی‌سازی، لغو و انقضا

[CompleteOrderCommandHandler](src/CloudCapacity.OrderManagement.Service/CommandHandlers/Orders/CompleteOrderCommandHandler.cs) هم درخواست‌های `finalize` و `cancel` رو پردازش می‌کنه و هم فرمان انقضای [Worker](src/CloudCapacity.OrderManagement.Service/HostedService/Orders/ExpireReservationsWorker.cs) رو. اعتبار رزرو با ساعت UTC سیستم بررسی می‌شه. برای برگشت ظرفیت از `Order.Region` استفاده می‌کنیم. سفارش‌های چندمنطقه‌ای قدیمی هنوز منطقهٔ هر آیتم رو دارن و از همان داده برای برگشت ظرفیت استفاده می‌کنن.

| عملیات | `Orders` | Ledger | `IpAddresses` |
|---|---|---|---|
| نهایی‌سازی قبل از مهلت | `Finalized` | سند `Finalize`، انتقال از `Reserved` به `Allocated` | IPها روی همان سفارش می‌مونن. |
| لغو قبل از مهلت | `Cancelled` | سند `Release`، برگشت از `Reserved` به `Available` | `OrderId` خالی می‌شه. |
| گذشتن مهلت | `Expired` | سند `Release`، برگشت از `Reserved` به `Available` | `OrderId` خالی می‌شه. |

آدرس‌های قبلی در `OrderItem.PublicIps` برای تاریخچه باقی می‌مونن. وضعیت آزاد یا درگیر بودن خود آدرس از `IpAddresses.OrderId` مشخص می‌شه. تکرار موفق همان عملیات سند دوم نمی‌سازه. اگر مشتری بعد از مهلت نهایی‌سازی کنه، سیستم انقضا و آزادسازی رو commit می‌کنه و به درخواست نهایی‌سازی `400` با `ORDER_STATE_CONFLICT` می‌ده.

اگر ذخیرهٔ لغو با تغییر هم‌زمان تعارض داشته باشه، همهٔ تغییرات تراکنش rollback می‌شن و API با `500` و `INTERNAL_ERROR` پاسخ می‌ده. برای retry، همان مسیر لغو با همان شناسهٔ سفارش رو صدا بزن.

## هنگام ریویو

- [ApplicationDbContext](src/CloudCapacity.OrderManagement.DAL.EF/Context/ApplicationDbContext.cs) مرز تراکنش رو مشخص می‌کنه. Repositoryها با همان DbContext کار می‌کنن و Unit of Work عملیات سفارش، `SaveChanges` و `Commit` رو در یک تراکنش اجرا می‌کنه.
- [PostReservationLedgerCommandHandler](src/CloudCapacity.OrderManagement.Service/CommandHandlers/Ledger/PostReservationLedgerCommandHandler.cs) تعیین می‌کنه هر عملیات ظرفیت رو بین کدوم حساب‌ها جابه‌جا کنه.
- [DemoInventory](src/CloudCapacity.OrderManagement.DAL.EF/Data/DemoInventory.cs) دادهٔ اولیهٔ منطقه‌ها، IPها، حساب‌ها و سندهای `Opening` رو مشخص می‌کنه. ثبت سفارش از ظرفیت اولیهٔ همین حساب‌ها استفاده می‌کنه.
- جزئیات از [GetOrderQueryHandler](src/CloudCapacity.OrderManagement.Service/CommandHandlers/Orders/GetOrderQueryHandler.cs) و تاریخچه از [ListOrdersQueryHandler](src/CloudCapacity.OrderManagement.Service/CommandHandlers/Orders/ListOrdersQueryHandler.cs) خوانده می‌شن و تغییری در دیتابیس نمی‌دن.
