using Microsoft.AspNetCore.Identity.UI.Services;

namespace Ecomm_proj2.Utility
{
    public class EmailSender : IEmailSender
    {
        public Task SendEmailAsync(
            string email,
            string subject,
            string htmlMessage)
        {
            return Task.CompletedTask;
        }
    }
}