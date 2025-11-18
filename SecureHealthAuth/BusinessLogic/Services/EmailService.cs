using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using MimeKit;
using System.Net.Mail;

namespace SecureHealthAuth.BusinessLogic.Services
{
    public class EmailService
    {
        private readonly IConfiguration _configuration;

        public EmailService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task<bool> SendOtpEmailAsync(string toEmail, string toName, string otpCode)
        {
            try
            {
                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(
                    _configuration["EmailSettings:SenderName"],
                    _configuration["EmailSettings:SenderEmail"]
                ));
                message.To.Add(new MailboxAddress(toName, toEmail));
                message.Subject = "Email Verification - OTP Code";

                var bodyBuilder = new BodyBuilder
                {
                    HtmlBody = $@"
                            <html>
                            <body style='font-family: Arial, sans-serif; text-align: center; padding: 40px;'>
                                <h2 style='color: #333;'>Email Verification</h2>

                                <p style='font-size: 15px; color: #555;'>
                                    Hello {toName}, please use the OTP below to verify your account.
                                </p>

                                <div style='font-size: 36px; font-weight: bold; margin: 25px 0; color: #2c3e50;'>
                                    {otpCode}
                                </div>

                                <p style='font-size: 13px; color: #888;'>
                                    This OTP is valid for 10 minutes.
                                </p>

                                <p style='font-size: 13px; color: #888; margin-top: 30px;'>
                                    – SecureHealthAuth Team
                                </p>
                            </body>
                            </html>"
                };


                message.Body = bodyBuilder.ToMessageBody();

                using (var client = new MailKit.Net.Smtp.SmtpClient())
                {
                    await client.ConnectAsync(
                        _configuration["EmailSettings:SmtpServer"],
                        int.Parse(_configuration["EmailSettings:SmtpPort"]),
                        SecureSocketOptions.StartTls
                    );

                    await client.AuthenticateAsync(
                        _configuration["EmailSettings:SmtpUsername"],
                        _configuration["EmailSettings:SmtpPassword"]
                    );

                    await client.SendAsync(message);
                    await client.DisconnectAsync(true);
                }

                return true;
            }
            catch (Exception ex)
            {
                // Log exception
                Console.WriteLine($"Error sending email: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> SendTemporaryLinkEmailAsync(string toEmail, string toName, string loginLink)
        {
            try
            {
                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(
                    _configuration["EmailSettings:SenderName"],
                    _configuration["EmailSettings:SenderEmail"]
                ));
                message.To.Add(new MailboxAddress(toName, toEmail));
                message.Subject = "Your Account Access Link";

                var bodyBuilder = new BodyBuilder
                {
                    HtmlBody = $@"
                        <html>
                        <body style='font-family: Arial, sans-serif; text-align: center; padding: 40px;'>

                            <h2 style='color: #333;'>Set Up Your Account</h2>

                            <p style='font-size: 15px; color: #555;'>
                                Hello {toName}, click the button below to set your password and activate your account.
                            </p>

                            <a href='{loginLink}' 
                               style='display: inline-block; margin: 25px 0; padding: 12px 25px; 
                                      background-color: #28a745; color: white; text-decoration: none; 
                                      border-radius: 5px; font-size: 16px;'>
                                Set Password
                            </a>

                            <p style='font-size: 14px; color: #666; margin-top: 20px;'>
                                Or copy and paste this link in your browser:
                            </p>

                            <p style='font-size: 14px; color: #0066cc; word-break: break-all;'>
                                {loginLink}
                            </p>

                            <p style='font-size: 13px; color: #888; margin-top: 30px;'>
                                Link valid for 24 hours.
                            </p>

                            <p style='font-size: 13px; color: #888;'>
                                – SecureHealthAuth Team
                            </p>

                        </body>
                        </html>"
                };


                message.Body = bodyBuilder.ToMessageBody();

                using (var client = new MailKit.Net.Smtp.SmtpClient())
                {
                    await client.ConnectAsync(
                        _configuration["EmailSettings:SmtpServer"],
                        int.Parse(_configuration["EmailSettings:SmtpPort"]),
                        SecureSocketOptions.StartTls
                    );

                    await client.AuthenticateAsync(
                        _configuration["EmailSettings:SmtpUsername"],
                        _configuration["EmailSettings:SmtpPassword"]
                    );

                    await client.SendAsync(message);
                    await client.DisconnectAsync(true);
                }

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error sending email: {ex.Message}");
                return false;
            }
        }
    }
}
