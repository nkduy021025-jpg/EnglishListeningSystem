using System.ComponentModel.DataAnnotations;

namespace EnglishListeningSystem.Models.ViewModel
{
    public class InstructorLessonInput
    {
        [Range(1, int.MaxValue, ErrorMessage = "Choose a valid lesson.")]
        public int MaBH { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Choose a valid topic.")]
        public int MaDM { get; set; }

        [Required(ErrorMessage = "Enter a lesson title.")]
        [StringLength(QuyTacNhapLieu.GioiHanTenBaiHoc, MinimumLength = 3, ErrorMessage = "Enter a lesson title between 3 and 150 characters.")]
        public string? TenBH { get; set; }

        [Required(ErrorMessage = "Select a level.")]
        [RegularExpression(QuyTacNhapLieu.MauCapDo, ErrorMessage = "Select Beginner, Intermediate, or Advanced.")]
        public string? CapDo { get; set; }
    }
}
