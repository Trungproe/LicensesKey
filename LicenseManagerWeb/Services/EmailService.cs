using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;

namespace LicenseManagerWeb.Services
{
    public interface IEmailService
    {
        Task<bool> SendEmailAsync(string toEmail, string subject, string htmlBody);
    }

    public class EmailService : IEmailService
    {
        private readonly IConfiguration _config;

        public EmailService(IConfiguration config)
        {
            _config = config;
        }

        public async Task<bool> SendEmailAsync(string toEmail, string subject, string htmlBody)
        {
            var settings = _config.GetSection("EmailSettings");
            var from = settings["From"];
            var displayName = settings["DisplayName"];
            var host = settings["Host"];
            var port = int.Parse(settings["Port"]);
            var username = settings["Username"];
            var password = settings["Password"];
            var enableSSL = bool.Parse(settings["EnableSSL"]);

            try
            {
                using (var client = new SmtpClient(host, port))
                {
                    client.Credentials = new NetworkCredential(username, password);
                    client.EnableSsl = enableSSL;

                    var mail = new MailMessage
                    {
                        From = new MailAddress(from, displayName),
                        Subject = subject,
                        Body = htmlBody,
                        IsBodyHtml = true
                    };
                    mail.To.Add(toEmail);

                    await client.SendMailAsync(mail);
                }
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Send email error: " + ex.ToString()); // In full stack trace
                return false;
            }
        }
    }
}







