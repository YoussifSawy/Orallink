using System.Net;
using System.Net.Mail;
using System.Text;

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

            using var client = new SmtpClient(smtpHost, smtpPort)
            {
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(senderEmail, senderPassword),

                EnableSsl = true,
                DeliveryMethod = SmtpDeliveryMethod.Network,

                Timeout = 30000
            };

            using var mail = new MailMessage
            {
                From = new MailAddress(senderEmail!, senderName),

                Subject = "ORALiNK - Password Reset OTP",

                SubjectEncoding = Encoding.UTF8,
                BodyEncoding = Encoding.UTF8,

                IsBodyHtml = true,

                Body = $@"
                <div style='
                    font-family: Arial, sans-serif;
                    padding: 20px;
                    background-color: #f9fafb;
                    color: #111827;
                '>

                    <div style='
                        max-width: 500px;
                        margin: auto;
                        background: white;
                        padding: 30px;
                        border-radius: 12px;
                        border: 1px solid #e5e7eb;
                    '>

                        <h2 style='color:#2563eb; margin-bottom:20px;'>
                            ORALiNK Verification
                        </h2>

                        <p>Hello,</p>

                        <p>
                            We received a request to reset your password.
                        </p>

                        <p>Your OTP code is:</p>

                        <div style='
                            font-size: 34px;
                            font-weight: bold;
                            letter-spacing: 8px;
                            color: #2563eb;
                            text-align: center;
                            margin: 30px 0;
                        '>
                            {otp}
                        </div>

                        <p>
                            This code expires in 
                            <strong>5 minutes</strong>.
                        </p>

                        <p>
                            If you did not request this code,
                            please ignore this email.
                        </p>

                        <hr style='margin:30px 0' />

                        <small style='color:gray'>
                            ORALiNK Team <br/>
                            Automated Email Service
                        </small>

                    </div>
                </div>"
            };

            mail.To.Add(toEmail);

            try
            {
                await client.SendMailAsync(mail);
            }
            catch (SmtpException ex)
            {
                throw new Exception(
                    $"SMTP Error: {ex.Message} | Status: {ex.StatusCode}"
                );
            }
            catch (Exception ex)
            {
                throw new Exception(
                    $"General Email Error: {ex.Message}"
                );
            }
        }
    }
}