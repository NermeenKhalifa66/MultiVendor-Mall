using E_Commerece_Mall.Services.Email;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace E_Commerece_Mall.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TestController : ControllerBase
    {
        private readonly IEmailService _emailService;
        private readonly ILogger<TestController> _logger;

        public TestController(IEmailService emailService, ILogger<TestController> logger)
        {
            _emailService = emailService;
            _logger = logger;
        }

        [HttpPost("test-email")]
        public async Task<IActionResult> TestEmail([FromBody] TestEmailRequest request)
        {
            try
            {
                _logger.LogInformation($"Testing email send to: {request.Email}");

                var subject = "Test Email from Mall Online";
                var body = @"
                    <h1>Test Email</h1>
                    <p>This is a test email to verify that your email service is working correctly.</p>
                    <p>If you received this email, your configuration is correct!</p>
                    <p>Timestamp: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + @"</p>";

                var result = await _emailService.SendEmailAsync(request.Email, subject, body);

                if (result)
                {
                    _logger.LogInformation("Test email sent successfully");
                    return Ok(new { success = true, message = "Email sent successfully!" });
                }
                else
                {
                    _logger.LogError("Failed to send test email");
                    return BadRequest(new { success = false, message = "Failed to send email. Check logs for details." });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Exception in test email: {ex.Message}");
                return StatusCode(500, new { success = false, message = "Internal server error", error = ex.Message });
            }
        }

        [HttpPost("test-password-reset")]
        public async Task<IActionResult> TestPasswordResetEmail([FromBody] TestPasswordResetRequest request)
        {
            try
            {
                _logger.LogInformation($"Testing password reset email to: {request.Email}");

                var resetLink = "https://localhost:4200/reset-password?token=test-token-123";
                var result = await _emailService.SendPasswordResetEmailAsync(request.Email, resetLink, request.UserName);

                if (result)
                {
                    _logger.LogInformation("Password reset email sent successfully");
                    return Ok(new { success = true, message = "Password reset email sent successfully!" });
                }
                else
                {
                    _logger.LogError("Failed to send password reset email");
                    return BadRequest(new { success = false, message = "Failed to send password reset email. Check logs for details." });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Exception in password reset email: {ex.Message}");
                return StatusCode(500, new { success = false, message = "Internal server error", error = ex.Message });
            }
        }
    }

    public class TestEmailRequest
    {
        public string Email { get; set; } = string.Empty;
    }

    public class TestPasswordResetRequest
    {
        public string Email { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
    }
}
