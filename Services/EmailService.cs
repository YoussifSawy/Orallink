using System.Net;
using System.Net.Mail;

namespace Oralink.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _config;

        public EmailService(IConfiguration config)
        {
            _config = config;
        }

        public async Task SendOtpEmailAsync(string toEmail, string otp)
        {
            var smtpHost = _config["EmailSettings:SmtpHost"];
            var smtpPort = int.Parse(_config["EmailSettings:SmtpPort"]!);
            var senderEmail = _config["EmailSettings:SenderEmail"];
            var senderPassword = _config["EmailSettings:SenderPassword"];
            var senderName = _config["EmailSettings:SenderName"];



            using var client = new SmtpClient("smtp.gmail.com", 587)
            {
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(senderEmail, senderPassword),
                EnableSsl = true
            };

            var mail = new MailMessage
            {
                From = new MailAddress(senderEmail!, senderName),
                Subject = "ORALiNK - Password Reset OTP",
                Body = $@"
                    <h2>Password Reset Request</h2>
                    <p>Your OTP code is:</p>
                    <h1 style='color: #2563eb; letter-spacing: 8px;'>{otp}</h1>
                    <p>This code expires in <strong>5 minutes</strong>.</p>
                    <p>If you did not request this, ignore this email.</p>
                ",
                IsBodyHtml = true
            };

            mail.To.Add(toEmail);
            await client.SendMailAsync(mail);
        }
    }
}