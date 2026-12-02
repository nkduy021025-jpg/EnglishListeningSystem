using System.Globalization;
using System.Text.RegularExpressions;

namespace EnglishListeningSystem.Models
{
    public static class QuyTacNhapLieu
    {
        public const string MauTenDangNhap = @"[a-zA-Z0-9._]+";
        public const string MauHoTen = @"(?:\p{L}\p{M}*| )+";
        public const string MauEmail = @"(?=[^@]{1,64}@)[A-Za-z0-9!#$%&'*+/=?^_`{|}~\-]+(?:\.[A-Za-z0-9!#$%&'*+/=?^_`{|}~\-]+)*@[A-Za-z0-9](?:[A-Za-z0-9\-]{0,61}[A-Za-z0-9])?(?:\.[A-Za-z0-9](?:[A-Za-z0-9\-]{0,61}[A-Za-z0-9])?)+";
        public const string MauCapDo = "Beginner|Intermediate|Advanced";
        public const string MauVaiTro = "Student|Instructor|Admin";
        public const string MauVaiTroDangKy = "Student|Instructor";

        public const int GioiHanTenChuDe = 100; // Cột TenDM trong MySQL là varchar(100).
        public const int GioiHanTenBaiHoc = 150;
        public const int GioiHanTimKiem = 150;

        public static bool DoDaiHopLe(string? giaTri, int toiThieu, int toiDa)
        {
            return !string.IsNullOrWhiteSpace(giaTri) && giaTri.Length >= toiThieu && giaTri.Length <= toiDa;
        }

        public static bool KhopDinhDang(string giaTri, string mau)
        {
            return Regex.IsMatch(giaTri, $@"\A(?:{mau})\z", RegexOptions.CultureInvariant);
        }

        public static bool LaVanBanHopLe(string giaTri)
        {
            return !giaTri.Contains('\0') && !giaTri.Contains('\uFFFD');
        }

        public static bool LaCapDo(string? giaTri)
        {
            return giaTri == "Beginner" || giaTri == "Intermediate" || giaTri == "Advanced";
        }

        public static bool ThuDocSoNguyenDuong(string? giaTri, out int so)
        {
            so = 0;
            return giaTri != null && giaTri.All(char.IsAsciiDigit)
                && int.TryParse(giaTri, NumberStyles.None, CultureInfo.InvariantCulture, out so) && so > 0;
        }

        public static bool ThuDocSoGiay(string? giaTri, out double so)
        {
            so = 0;
            return giaTri != null && !giaTri.Contains('\0')
                && double.TryParse(giaTri, NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent,
                CultureInfo.InvariantCulture, out so) && double.IsFinite(so) && so >= 0;
        }

        public static bool KhoangThoiGianHopLe(double batDau, double ketThuc)
        {
            return double.IsFinite(batDau) && double.IsFinite(ketThuc) && batDau >= 0 && ketThuc > batDau;
        }

        public static bool NgayGhiNhanHopLe(DateTime ngay, DateTime hienTai)
        {
            return ngay.Year >= 1000 && ngay <= hienTai;
        }
    }
}
