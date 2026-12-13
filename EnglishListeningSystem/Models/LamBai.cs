using System.ComponentModel.DataAnnotations;

#nullable disable

namespace EnglishListeningSystem.Models
{
    public partial class LamBai
    {
        public int MaTK { get; set; }
        public int MaCau { get; set; }
        [Range(1, int.MaxValue, ErrorMessage = "The attempt number must be positive.")]
        public int Lan { get; set; }
        public string TuVietSai { get; set; }
        public string TuDung { get; set; }
        [Range(0, int.MaxValue, ErrorMessage = "The mistake count must be non-negative.")]
        public int SoLanSai { get; set; }
        public string GoiYCaiThien { get; set; }
        public DateTime NgayLam { get; set; }

        public virtual CauChep MaCauNavigation { get; set; }
        public virtual TaiKhoan MaTKNavigation { get; set; }
    }
}
