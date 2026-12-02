using System.ComponentModel.DataAnnotations;

namespace EnglishListeningSystem.Models.ViewModel
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Enter your username or email.")]
        [StringLength(150, MinimumLength = 4, ErrorMessage = "Enter a username or email between 4 and 150 characters.")]
        public string EmailOrUsername { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter your password.")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Enter a password between 6 and 100 characters.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        public bool RememberMe { get; set; }
    }
}
