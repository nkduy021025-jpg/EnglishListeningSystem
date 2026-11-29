namespace EnglishListeningSystem.Models
{
    public class InstructorTopicSummary
    {
        public int MaDM { get; set; }
        public string TenDM { get; set; } = string.Empty;
        public int SoBaiHoc { get; set; }
    }

    public class InstructorTopicViewModel
    {
        public InstructorTopicViewModel(int maDM, string tenDM, IReadOnlyList<InstructorLessonSummary> baiHocs)
        {
            MaDM = maDM;
            TenDM = tenDM;
            BaiHocs = baiHocs;
        }

        public int MaDM { get; }
        public string TenDM { get; }
        public IReadOnlyList<InstructorLessonSummary> BaiHocs { get; }
    }

    public class InstructorLessonSummary
    {
        public int MaBH { get; set; }
        public string TenBH { get; set; } = string.Empty;
        public string CapDo { get; set; } = string.Empty;
        public int SoCauHoi { get; set; }
    }

    public class InstructorLessonDraft
    {
        public InstructorLessonDraft(int maTK, int maDM, string tenBH, string capDo)
        {
            MaTK = maTK;
            MaDM = maDM;
            TenBH = tenBH;
            CapDo = capDo;
        }

        public int MaTK { get; }
        public int MaDM { get; }
        public string TenBH { get; }
        public string CapDo { get; }
    }

    public class InstructorLessonReview
    {
        public InstructorLessonReview(InstructorLessonDraft banNhap, string tenDM, string audioUrl,
            IReadOnlyList<CauChep> cauCheps)
        {
            BanNhap = banNhap;
            TenDM = tenDM;
            AudioUrl = audioUrl;
            CauCheps = cauCheps;
        }

        public InstructorLessonDraft BanNhap { get; }
        public string TenDM { get; }
        public string AudioUrl { get; }
        public IReadOnlyList<CauChep> CauCheps { get; }
    }
}
