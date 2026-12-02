using System.ComponentModel.DataAnnotations;

namespace EnglishListeningSystem.Models.ViewModel
{
    public class RegisterViewModel
    {
        private string _hoTen = string.Empty;
        private string _email = string.Empty;

        [Required(ErrorMessage = "Enter your full name.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Enter a full name between 2 and 100 characters.")]
        [RegularExpression(QuyTacNhapLieu.MauHoTen, ErrorMessage = "Use only letters and spaces in your full name.")]
        public string HoTen
        {
            get { return _hoTen; }
            set { _hoTen = value?.Trim() ?? string.Empty; }
        }

        [Required(ErrorMessage = "Enter your username.")]
        [StringLength(50, MinimumLength = 4, ErrorMessage = "Enter a username between 4 and 50 characters.")]
        [RegularExpression(QuyTacNhapLieu.MauTenDangNhap, ErrorMessage = "Use only letters A–Z, digits, underscores, and periods in your username.")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter your email address.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [StringLength(150, ErrorMessage = "Enter an email address of up to 150 characters.")]
        [RegularExpression(QuyTacNhapLieu.MauEmail, ErrorMessage = "Enter a valid email address.")]
        public string Email
        {
            get { return _email; }
            set { _email = value?.Trim() ?? string.Empty; }
        }

        [Required(ErrorMessage = "Enter your password.")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Enter a password between 6 and 100 characters.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Confirm your password.")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Enter a password confirmation between 6 and 100 characters.")]
        [Compare(nameof(Password), ErrorMessage = "Your passwords don't match.")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Select a role.")]
        [RegularExpression(QuyTacNhapLieu.MauVaiTroDangKy, ErrorMessage = "Select Student or Instructor.")]
        public string VaiTro { get; set; } = string.Empty;
    }
}
