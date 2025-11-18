using System.Text;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using SecureHealthAuth.DataAccess;
using SecureHealthAuth.DataAccess.Repositories;
using SecureHealthAuth.Models.Entities;
using SecureHealthAuth.Models.ViewModels;

namespace SecureHealthAuth.BusinessLogic.Services
{
    public class AuthService
    {
        private readonly AppDbContext _context;
        private readonly UserRepository _userRepository;
        private readonly EmailService _emailService;

        public AuthService(AppDbContext appDbContext, UserRepository userRepository, EmailService emailService)
        {
            _context = appDbContext;
            _userRepository = userRepository;
            _emailService = emailService;
        }

        public async Task<User> RegisterAdminAsync(AdminRegistrationViewModel model)
        {
            if (await _userRepository.IsEmailExistsAsync(model.Email))
                throw new Exception("Email already exists");
            if (await _userRepository.IsMobileExistsAsync(model.MobileNumber))
                throw new Exception("Mobile number already exists");

            var user = new User
            {
                Name = model.Name,
                Email = model.Email,
                MobileNumber = model.MobileNumber,
                Address = model.Address,
                Role = UserRole.Admin,
                IsVerified = false,
                IsActive = true,
                CreatedAt = DateTime.Now
            };
            return await _userRepository.CreateAsync(user);
        }

        public async Task<User> AddUserByAdminAsync(AddUserViewModel model, string baseUrl)
        {
            if (await _userRepository.IsEmailExistsAsync(model.Email))
                throw new Exception("Email already exists");
            if (await _userRepository.IsMobileExistsAsync(model.MobileNumber))
                throw new Exception("Mobile number already exists");

            var temporaryToken = Guid.NewGuid().ToString();
            var user = new User
            {
                Name = model.Name,
                Email = model.Email,
                MobileNumber = model.MobileNumber,
                Address = model.Address,
                Role = model.Role,
                IsVerified = false,
                IsActive = true,
                CreatedAt = DateTime.Now,
                TemporaryToken = temporaryToken,
                TokenExpiry = DateTime.Now.AddHours(24)
            };
            var createdUser = await _userRepository.CreateAsync(user);
            var loginLink = $"{baseUrl}/Account/SetPasswordFromLink?token={temporaryToken}";
            await _emailService.SendTemporaryLinkEmailAsync(user.Email, user.Name, loginLink);
            return createdUser;
        }

        public async Task<bool> SetPasswordAsync(int userId, string password)
        {
            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null) return false;
            user.PasswordHash = HashPassword(password);
            user.IsVerified = true;
            user.TemporaryToken = null;
            user.TokenExpiry = null;
            await _userRepository.UpdateAsync(user);
            return true;
        }

        public static string HashPassword(string password)
        {
            using (var sha256 = SHA256.Create())
            {
                var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                return Convert.ToBase64String(hashedBytes);
            }
        }

        public static bool VerifyPassword(string password, string passwordHash)
        {
            var hashOfInput = HashPassword(password);
            return hashOfInput.Equals(passwordHash);
        }

        public async Task<User> AuthenticateAsync(string emailOrMobile, string password)
        {
            var user = await _userRepository.GetByEmailOrMobileAsync(emailOrMobile);
            if (user == null || !user.IsVerified || !user.IsActive) return null;
            if (!VerifyPassword(password, user.PasswordHash)) return null;
            return user;
        }

        public async Task<User> GetUserByTokenAsync(string token)
        {
            var users = await _userRepository.GetUsersByRoleAsync(UserRole.Doctor);
            users.AddRange(await _userRepository.GetUsersByRoleAsync(UserRole.Receptionist));
            users.AddRange(await _userRepository.GetUsersByRoleAsync(UserRole.Orthopedics));
            var user = users.FirstOrDefault(u =>
                u.TemporaryToken == token &&
                u.TokenExpiry.HasValue && u.TokenExpiry.Value > DateTime.Now);
            return user;
        }

        public async Task<string> GenerateOtpAsync(int userId)
        {
            var random = new Random();
            var otpCode = random.Next(100000, 999999).ToString();
            var otp = new OtpVerification
            {
                UserId = userId,
                OtpCode = otpCode,
                CreatedAt = DateTime.Now,
                ExpiryTime = DateTime.Now.AddMinutes(10),
                IsUsed = false
            };
            await _context.OtpVerifications.AddAsync(otp);
            await _context.SaveChangesAsync();
            return otpCode;
        }

        public async Task<bool> ValidateOtpAsync(int userId, string otpCode)
        {
            var otp = await _context.OtpVerifications
                .Where(o => o.UserId == userId && o.OtpCode == otpCode && !o.IsUsed)
                .OrderByDescending(o => o.CreatedAt)
                .FirstOrDefaultAsync();
            if (otp == null) return false;
            if (otp.ExpiryTime < DateTime.Now) return false;
            otp.IsUsed = true;
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
