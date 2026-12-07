using E_come.services.IRepository;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace E_come.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PaymentController : ControllerBase
    {
        private readonly IpaymentService paymentService;

        public PaymentController(IpaymentService paymentService)
        {
            this.paymentService = paymentService;
        }

        [HttpPost("create-checkout-session")]
        public async Task<ActionResult<string>> CreateCheckoutSession(string userId)
        {
            var sessionId = await paymentService.CreateCheckoutSession(userId);

            if (sessionId != null)
            {
                // Redirect to Stripe checkout page
                return Ok();
            }
            else
            {
                // Error handling if session creation fails
                return BadRequest("Failed to create checkout session.");
            }
        }

        [HttpGet("success")]
        public IActionResult Success()
        {
            // هنا يمكنك تنفيذ أي شيء بعد نجاح عملية الدفع، مثل تحديث قاعدة البيانات أو عرض رسالة نجاح
            return Ok("Payment successful");
        }

        [HttpGet("cancel")]
        public IActionResult Cancel()
        {
            // هنا يمكنك تنفيذ أي شيء بعد إلغاء عملية الدفع، مثل عرض رسالة إلغاء
            return Ok("Payment canceled");
        }
    }
}

