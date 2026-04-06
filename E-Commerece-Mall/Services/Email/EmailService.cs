using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace E_Commerece_Mall.Services.Email
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;
        private readonly int[] _fallbackPorts = { 2525, 587, 25, 465 };

        public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<bool> SendPasswordResetEmailAsync(string email, string resetLink, string userName)
        {
            var subject = "Password Reset Request - Mall Online";
            var body = GeneratePasswordResetEmailBody(userName, resetLink);

            return await SendEmailAsync(email, subject, body);
        }

        public async Task<bool> SendEmailAsync(string to, string subject, string body)
        {
            // Get email configuration
            var smtpServer = _configuration["Email:SmtpServer"];
            var primaryPort = int.Parse(_configuration["Email:Port"] ?? "2525");
            var username = _configuration["Email:Username"];
            var password = _configuration["Email:Password"];
            var fromEmail = _configuration["Email:From"];
            var fromName = _configuration["Email:FromName"] ?? "Mall Online";

            // Validate configuration
            if (string.IsNullOrEmpty(smtpServer) || string.IsNullOrEmpty(username) ||
                string.IsNullOrEmpty(password) || string.IsNullOrEmpty(fromEmail))
            {
                _logger.LogError("Email configuration is incomplete. Please check appsettings.json");
                return false;
            }

            // Try primary port first, then fallback ports
            var portsToTry = new[] { primaryPort }.Concat(_fallbackPorts.Where(p => p != primaryPort)).ToArray();

            foreach (var port in portsToTry)
            {
                _logger.LogInformation($"Attempting to send email using port {port}...");

                if (await TrySendEmailAsync(to, subject, body, smtpServer, port, username, password, fromEmail, fromName))
                {
                    _logger.LogInformation($"Email sent successfully using port {port}!");
                    return true;
                }
            }

            _logger.LogError("Failed to send email using all available ports");
            return false;
        }

        private async Task<bool> TrySendEmailAsync(string to, string subject, string body,
            string smtpServer, int port, string username, string password,
            string fromEmail, string fromName)
        {
            try
            {
                var email = new MimeMessage();
                email.From.Add(new MailboxAddress(fromName, fromEmail));
                email.To.Add(MailboxAddress.Parse(to));
                email.Subject = subject;

                email.Body = new TextPart(MimeKit.Text.TextFormat.Html)
                {
                    Text = body
                };

                using var smtp = new SmtpClient();

                // Shorter timeout for faster fallback
                smtp.Timeout = 15000; // 15 seconds

                _logger.LogInformation($"Connecting to {smtpServer}:{port} with username: {username}");

                // Determine security options based on port
                SecureSocketOptions securityOptions = port switch
                {
                    25 => SecureSocketOptions.StartTlsWhenAvailable,
                    587 => SecureSocketOptions.StartTls,
                    2525 => SecureSocketOptions.StartTls,
                    465 => SecureSocketOptions.SslOnConnect,
                    _ => SecureSocketOptions.StartTlsWhenAvailable
                };

                await smtp.ConnectAsync(smtpServer, port, securityOptions);
                _logger.LogInformation($"Connected successfully to {smtpServer}:{port}");

                await smtp.AuthenticateAsync(username, password);
                _logger.LogInformation("Authentication successful");

                await smtp.SendAsync(email);
                await smtp.DisconnectAsync(true);

                return true;
            }
            catch (System.TimeoutException ex)
            {
                _logger.LogWarning($"Timeout connecting to {smtpServer}:{port} - {ex.Message}");
                return false;
            }
            catch (MailKit.Security.AuthenticationException ex)
            {
                _logger.LogError($"Authentication failed for {smtpServer}:{port} - {ex.Message}");
                return false; // Don't try other ports for auth errors
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Failed to send email via {smtpServer}:{port} - {ex.Message}");
                return false;
            }
        }

        private string GeneratePasswordResetEmailBody(string userName, string resetLink)
        {
            return $@"
                <!DOCTYPE html>
                <html>
                <head>
                    <meta charset='utf-8'>
                    <title>Password Reset</title>
                    <style>
                        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                        .header {{ background: linear-gradient(135deg, #667eea 0%, #764ba2 100%); color: white; padding: 30px; text-align: center; border-radius: 10px 10px 0 0; }}
                        .content {{ background: #f9f9f9; padding: 30px; border-radius: 0 0 10px 10px; }}
                        .button {{ display: inline-block; background: #667eea; color: white; padding: 15px 30px; text-decoration: none; border-radius: 5px; margin: 20px 0; }}
                        .footer {{ text-align: center; margin-top: 30px; color: #666; font-size: 14px; }}
                    </style>
                </head>
                <body>
                    <div class='container'>
                        <div class='header'>
                            <h1>🔐 Password Reset Request</h1>
                            <p>Mall Online</p>
                        </div>
                        <div class='content'>
                            <h2>Hello {userName}!</h2>
                            <p>We received a request to reset your password for your Mall Online account.</p>
                            <p>Click the button below to reset your password:</p>
                            <a href='{resetLink}' class='button'>Reset My Password</a>
                            <p><strong>This link will expire in 1 hour for security reasons.</strong></p>
                            <p>If you didn't request this password reset, please ignore this email. Your password will remain unchanged.</p>
                            <p>If you have any questions, please contact our support team.</p>
                        </div>
                        <div class='footer'>
                            <p>This is an automated message, please do not reply to this email.</p>
                            <p>&copy; 2025 Mall Online. All rights reserved.</p>
                        </div>
                    </div>
                </body>
                </html>";
        }
    }
}