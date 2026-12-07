using E_come.DTO.OrderDTO;
using E_come.Model;
using E_come.services.IRepository;
using E_come.StripeModel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Stripe;
using Stripe.Checkout;
using Stripe.Climate;

namespace E_come.services
{
    public class PaymentServices : IpaymentService
    {
        private readonly ICartReposatory _cartReposatory;
        private readonly DBContext context;
        private readonly IOptions<StripeSettings> _stripeSettings;
        private readonly IHttpContextAccessor httpContextAccessor;

        public PaymentServices(ICartReposatory cartRepository,DBContext context
            , IOptions<StripeSettings> stripeSettings ,IHttpContextAccessor httpContextAccessor)
        {
            _cartReposatory = cartRepository;
            this.context = context;
            _stripeSettings = stripeSettings;
            this.httpContextAccessor = httpContextAccessor;
            StripeConfiguration.ApiKey = stripeSettings.Value.SecretKey;
           
        }

        public async Task<string> CreateCheckoutSession(string userId)

        {
            var productsInCart =await _cartReposatory.ViewCard(userId);
            var itemCount = productsInCart.Count();
            var httpContext = httpContextAccessor.HttpContext;

            var successUrl = $"{httpContext.Request.Scheme}://{httpContext.Request.Host}/api/payments/success";
            var cancelUrl = $"{httpContext.Request.Scheme}://{httpContext.Request.Host}/api/payments/cancel";

            var options = new SessionCreateOptions
            {
                LineItems = productsInCart.Select(product => new SessionLineItemOptions
                {
                    PriceData = new SessionLineItemPriceDataOptions
                    {
                        UnitAmount = (long)product.ProductPrice * 100, // تحويل سعر المنتج إلى سنتس (cents)
                        Currency = "usd",
                        ProductData = new SessionLineItemPriceDataProductDataOptions
                        {
                            Name = product.ProductName,
                        },
                    },
                    Quantity = product.Quantity,
                }).ToList(), 
           
                Mode = "payment",
                SuccessUrl = successUrl,
                CancelUrl = cancelUrl,
            };

            var service = new SessionService();
           var session = service.Create(options);
            // إذا نجحت العملية، قم بمعالجة تأكيد الطلب
            if (session != null && session.PaymentStatus == "paid")
            {
                //await _orderConfirmationService.ProcessOrderConfirmation(session.Id);
            }

            // إعادة توجيه المستخدم إلى صفحة Checkout
            return session.Id;

        }
       /* public async Task<UserCart> ProcessOrderConfirmation(string sessionId, string userId)
        {
            try
            {
                // استرداد منتجات الطلب للمستخدم الحالي من قاعدة البيانات
               var productsInCart =await _cartReposatory.ViewCard(userId);

                // حساب إجمالي المبلغ للطلب
                decimal totalAmount = productsInCart.Sum(od => od.ProductPrice * od.Quantity);

                // في هذا المثال، سنقوم بإنشاء نموذج بسيط لتمثيل تأكيد الطلب
                var orderConfirmation = new OrderDTO
                {
                    OrderNumber = GenerateOrderId(), // استبداله بمنطق حقيقي لإنشاء رقم الطلب
                    UserId = userId,
                    SessionId = sessionId,
                    TotalAmount = totalAmount,
                    // يمكنك إضافة المزيد من الحقول حسب احتياجاتك
                };

                _logger.LogInformation($"Processing order confirmation for session ID: {sessionId}");

                // حذف عناصر السلة بعد تأكيد الطلب
                await _cartRepository.ClearCart(userId);

                // يمكنك هنا إجراء أي عمليات إضافية كتحديث قاعدة البيانات أو إرسال إشعارات

                return orderConfirmation;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error processing order confirmation: {ex.Message}");
                throw; // يمكنك التعامل مع الخطأ بشكل مناسب هنا
            }
        }*/

        private string GenerateOrderId()
        {
            // يمكنك تنفيذ منطق حقيقي لإنشاء رقم الطلب
            return Guid.NewGuid().ToString();
        }
    }

}

