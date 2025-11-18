using System.ComponentModel.DataAnnotations;

namespace SecureHealthAuth.Models.ViewModels
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Email or Mobile number is required")]
        [Display(Name = "Email or Mobile Number")]
        public string EmailOrMobile { get; set; }

        [Required(ErrorMessage = "Password is required")]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; }

        [Display(Name = "Remember Me")]
        public bool RememberMe { get; set; }
    }
}
