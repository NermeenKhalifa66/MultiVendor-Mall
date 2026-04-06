namespace E_Commerece_Mall.Services.Email
{
    public interface IEmailService
    {
        Task<bool> SendPasswordResetEmailAsync(string email, string resetLink, string userName);
        Task<bool> SendEmailAsync(string to, string subject, string body);
    }
}
