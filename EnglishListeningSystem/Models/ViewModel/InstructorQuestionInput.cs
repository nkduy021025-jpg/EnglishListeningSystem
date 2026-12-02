using System.ComponentModel.DataAnnotations;

namespace EnglishListeningSystem.Models.ViewModel
{
    public class InstructorQuestionInput
    {
        [Range(1, int.MaxValue, ErrorMessage = "Choose a valid question.")]
        public int MaCau { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Choose a valid lesson.")]
        public int MaBH { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Enter a positive whole number for the question order.")]
        public int ThuTuCau { get; set; }

        [Required(ErrorMessage = "Enter a transcript.")]
        [StringLength(KhoAmThanhBaiHoc.GioiHanTranscript, ErrorMessage = "Enter a transcript of up to 1,000 characters.")]
        public string? NoiDungChuan { get; set; }

        [Required(ErrorMessage = "Enter a start time in seconds.")]
        public string? ThoiGianBatDau { get; set; }

        [Required(ErrorMessage = "Enter an end time in seconds.")]
        public string? ThoiGianKetThuc { get; set; }

        [StringLength(255, ErrorMessage = "Enter a hint of up to 255 characters.")]
        public string? GoiY { get; set; }
    }
}
