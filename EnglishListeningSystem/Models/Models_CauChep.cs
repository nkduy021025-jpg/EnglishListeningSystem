using System.ComponentModel.DataAnnotations;

#nullable disable

namespace EnglishListeningSystem.Models
{
    public partial class CauChep
    {
        public CauChep()
        {
            LamBais = new HashSet<LamBai>();
        }

        public int MaCau { get; set; }
        public int MaBH { get; set; }
        [Range(1, int.MaxValue, ErrorMessage = "Enter a positive whole number for the question order.")]
        public int ThuTuCau { get; set; }
        public string NoiDungChuan { get; set; }
        [Range(0d, double.MaxValue, ErrorMessage = "Start time must be a non-negative number.")]
        public double ThoiGianBatDau { get; set; }

        [Range(0d, double.MaxValue, ErrorMessage = "End time must be a non-negative number.")]
        public double ThoiGianKetThuc { get; set; }
        public string GoiY { get; set; }
        public bool TrangThaiDuyet { get; set; }

        public virtual BaiHoc MaBHNavigation { get; set; }
        public virtual ICollection<LamBai> LamBais { get; set; }
    }
}
