using System.ComponentModel.DataAnnotations;

namespace SecureHealthAuth.Models.ViewModels
{
    public class VerifyOtpViewModel
    {
        [Required]
        public int UserId { get; set; }

        [Required(ErrorMessage = "OTP is required")]
        [StringLength(6, MinimumLength = 6, ErrorMessage = "OTP must be 6 digits")]
        [Display(Name = "Enter OTP")]
        public string OtpCode { get; set; }
    }
}
