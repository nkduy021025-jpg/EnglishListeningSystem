using System.ComponentModel.DataAnnotations;

#nullable disable

namespace EnglishListeningSystem.Models
{
    public partial class TienDoBaiHoc
    {
        public int MaTK { get; set; }
        public int MaBH { get; set; }
        [Range(typeof(decimal), "0", "100", ErrorMessage = "Completion must be between 0 and 100 percent.")]
        public decimal MucDoHoanThanh { get; set; }
        public DateTime NgayCapNhat { get; set; }

        public virtual BaiHoc MaBHNavigation { get; set; }
        public virtual TaiKhoan MaTKNavigation { get; set; }
    }
}
