using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Stripe;
using E_Commerece_Mall.Models;
using E_Commerece_Mall.DTOs;

namespace E_Commerece_Mall.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PaymentController : ControllerBase
    {
        private readonly AppDbContext _context;

        public PaymentController(AppDbContext context)
        {
            _context = context;
        }

        [HttpPost("create-payment-intent")]
        public async Task<IActionResult> CreatePaymentIntent([FromBody] PaymentRequestDto request)
        {
            try
            {
                // التحقق من صحة البيانات
                if (request.Amount <= 0)
                    return BadRequest("المبلغ يجب أن يكون أكبر من صفر");

                // إعداد الدفع للمبلغ الإجمالي (بدون ربط بمنتج واحد)
                var options = new PaymentIntentCreateOptions
                {
                    Amount = (long)(request.Amount * 100), // تحويل إلى قروش
                    Currency = "egp",
                    PaymentMethodTypes = new List<string> { "card" },
                    Metadata = new Dictionary<string, string>
                    {
                        ["order_type"] = "multi_vendor",
                        ["total_amount"] = request.Amount.ToString()
                    }
                };

                var service = new PaymentIntentService();
                var paymentIntent = await service.CreateAsync(options);

                return Ok(new
                {
                    clientSecret = paymentIntent.ClientSecret,
                    paymentIntentId = paymentIntent.Id
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpPost("confirm-payment")]
        public async Task<IActionResult> ConfirmPayment([FromBody] PaymentConfirmationDto confirmation)
        {
            try
            {
                var service = new PaymentIntentService();
                var paymentIntent = await service.GetAsync(confirmation.PaymentIntentId);

                if (paymentIntent.Status == "succeeded")
                {
                    
                    return Ok(new { success = true, status = paymentIntent.Status });
                }

                return BadRequest(new { success = false, status = paymentIntent.Status });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }
    }
}