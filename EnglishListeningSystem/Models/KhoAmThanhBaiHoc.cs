using System.Globalization;
using System.Text;
using System.Text.Json;

namespace EnglishListeningSystem.Models
{
    public class KhoAmThanhBaiHoc
    {
        public const long GioiHanMp3 = 50 * 1024 * 1024;
        public const long GioiHanSrt = 1024 * 1024;
        public const long GioiHanYeuCau = GioiHanMp3 + GioiHanSrt + 64 * 1024;
        public const int GioiHanTranscript = 1000;
        private const int GioiHanSoCau = 32_768;
        // Trang xác nhận gửi bốn trường cho mỗi câu đã tách.
        public const int GioiHanTruongXacNhan = GioiHanSoCau * 4 + 8;

        private readonly string _thuMucAudio;
        private readonly string _thuMucAudioCu;
        private readonly ILogger<KhoAmThanhBaiHoc> _logger;

        public KhoAmThanhBaiHoc(IWebHostEnvironment moiTruong, ILogger<KhoAmThanhBaiHoc> logger)
        {
            _thuMucAudio = Path.GetFullPath(Path.Combine(moiTruong.ContentRootPath, "AudioFiles"));
            _thuMucAudioCu = Path.GetFullPath(Path.Combine(moiTruong.ContentRootPath, "Audio"));
            _logger = logger;
            Directory.CreateDirectory(_thuMucAudio);
        }

        public string? TimFileMp3(string? tenFile)
        {
            if (!TenMp3HopLe(tenFile))
            {
                return null;
            }

            string duongDanAudioMoi = Path.Combine(_thuMucAudio, tenFile!);
            if (LaFileThuong(duongDanAudioMoi))
            {
                return duongDanAudioMoi;
            }

            string duongDan = Path.Combine(_thuMucAudioCu, tenFile!);
            if (LaFileThuong(duongDan))
            {
                return duongDan;
            }
            return null;
        }

        public string? TimFileSrt(string? tenFileMp3)
        {
            string? duongDanMp3 = TimFileMp3(tenFileMp3);
            if (duongDanMp3 == null)
            {
                return null;
            }

            string duongDan = Path.ChangeExtension(duongDanMp3, ".srt");
            if (LaFileThuong(duongDan))
            {
                return duongDan;
            }
            return null;
        }

        public async Task<(string TenFile, List<CauChep> CacCau)> LuuBanNhapAsync(
            InstructorLessonDraft banNhap, IFormFile audioFile, IFormFile srtFile, CancellationToken huy)
        {
            (string tenFile, List<CauChep> cacCau) = await LuuTepAsync(audioFile, srtFile, null, huy);
            string duongDanBanNhap = TaoDuongDanBanNhap(tenFile);
            try
            {
                using FileStream tepBanNhap = new FileStream(duongDanBanNhap, FileMode.CreateNew);
                await JsonSerializer.SerializeAsync(tepBanNhap, banNhap, cancellationToken: huy);
                return (tenFile, cacCau);
            }
            catch
            {
                XoaTepDaTaiLen(tenFile);
                XoaBanNhap(tenFile);
                throw;
            }
        }

        public FileStream? MoBanNhap(string? tenFile, bool chiDoc = false)
        {
            if (!TenMp3HopLe(tenFile))
            {
                return null;
            }

            string duongDan = TaoDuongDanBanNhap(tenFile!);
            if (!LaFileThuong(duongDan))
            {
                return null;
            }

            try
            {
                if (chiDoc)
                {
                    return new FileStream(duongDan, FileMode.Open, FileAccess.Read, FileShare.Read);
                }

                // Giữ khóa đến khi hoàn tất xác nhận hoặc hủy bản nháp.
                return new FileStream(duongDan, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            }
            catch (FileNotFoundException)
            {
                return null;
            }
        }

        public void XoaBanNhap(string tenFile)
        {
            if (TenMp3HopLe(tenFile))
            {
                XoaTep(TaoDuongDanBanNhap(tenFile));
            }
        }

        private string TaoDuongDanBanNhap(string tenFile)
        {
            string tenBanNhap = Path.ChangeExtension(tenFile, ".draft");
            return Path.Combine(_thuMucAudio, tenBanNhap);
        }

        public async Task<(string TenFile, List<CauChep> CacCau)> LuuTepAsync(
            IFormFile? audioFile, IFormFile? srtFile, string? tenAudioHienTai, CancellationToken huy)
        {
            KiemTraTep(audioFile, ".mp3", GioiHanMp3, "Choose an MP3 file up to 50 MB.");
            KiemTraTep(srtFile, ".srt", GioiHanSrt, "Choose an SRT file up to 1 MB.");

            string? audioHienTai = null;
            if (audioFile == null)
            {
                audioHienTai = TimFileMp3(tenAudioHienTai);
                if (audioHienTai == null)
                {
                    throw new InvalidDataException("Choose an MP3 file to pair with the subtitles.");
                }
                if (new FileInfo(audioHienTai).Length > GioiHanMp3)
                {
                    throw new InvalidDataException("Choose an MP3 file up to 50 MB.");
                }
            }

            if (LaLienKet(_thuMucAudio))
            {
                throw new IOException("The audio directory must be a regular directory.");
            }

            // Dùng thời điểm tải lên và mã riêng để tránh trùng tên.
            string mocThoiGian = DateTime.UtcNow.ToString("yyyyMMddHHmmssfff", CultureInfo.InvariantCulture);
            string tenFile = $"{mocThoiGian}-{Guid.NewGuid():N}.mp3";
            string duongDanAudio = Path.Combine(_thuMucAudio, tenFile);
            // Lưu phụ đề cùng tên gốc với MP3 để trang Student tìm được theo cặp.
            string duongDanSrt = Path.ChangeExtension(duongDanAudio, ".srt");
            try
            {
                List<CauChep> cacCau;
                if (srtFile != null)
                {
                    using (FileStream file = new FileStream(duongDanSrt, FileMode.CreateNew))
                    {
                        await srtFile.CopyToAsync(file, huy);
                    }
                    cacCau = DocFileSrt(duongDanSrt);
                }
                else
                {
                    cacCau = new List<CauChep>();
                }

                Stream tepNguon;
                if (audioFile == null)
                {
                    tepNguon = File.OpenRead(audioHienTai!);
                }
                else
                {
                    tepNguon = audioFile.OpenReadStream();
                }
                using Stream nguonAudio = tepNguon;
                byte[] dauFile = new byte[4];
                int soByte = await nguonAudio.ReadAtLeastAsync(dauFile, dauFile.Length, false, huy);
                bool coTheId3 = dauFile[0] == 'I' && dauFile[1] == 'D' && dauFile[2] == '3'
                    && dauFile[3] >= 2 && dauFile[3] <= 4;
                bool coKhungMp3 = dauFile[0] == 0xff && (dauFile[1] & 0xe6) == 0xe2
                    && (dauFile[1] & 0x18) != 0x08 && (dauFile[2] & 0xf0) != 0xf0 && (dauFile[2] & 0x0c) != 0x0c;
                if (soByte != dauFile.Length || (!coTheId3 && !coKhungMp3))
                {
                    throw new InvalidDataException("The selected audio file is not a recognized MP3.");
                }

                using FileStream dich = new FileStream(duongDanAudio, FileMode.CreateNew);
                await dich.WriteAsync(dauFile.AsMemory(0, soByte), huy);
                await nguonAudio.CopyToAsync(dich, huy);
                return (tenFile, cacCau);
            }
            catch
            {
                XoaTepDaTaiLen(tenFile);
                throw;
            }
        }

        public bool XoaTepDaTaiLen(string tenFile)
        {
            if (!TenMp3HopLe(tenFile))
            {
                return false;
            }

            string duongDan = Path.Combine(_thuMucAudio, tenFile);
            bool daXoaMp3 = XoaTep(duongDan);
            bool daXoaSrt = XoaTep(Path.ChangeExtension(duongDan, ".srt"));
            return daXoaMp3 && daXoaSrt;
        }

        private bool XoaTep(string duongDan)
        {
            try
            {
                if (LaLienKet(_thuMucAudio))
                {
                    return false;
                }

                File.Delete(duongDan);
                return true;
            }
            catch (Exception loi) when (loi is IOException || loi is UnauthorizedAccessException)
            {
                _logger.LogWarning(loi, "Could not clean up the uploaded file {FileName}.", Path.GetFileName(duongDan));
                return false;
            }
        }

        public static List<CauChep> DocFileSrt(string duongDanFileSrt)
        {
            if (new FileInfo(duongDanFileSrt).Length > GioiHanSrt)
            {
                throw new InvalidDataException("Choose an SRT file up to 1 MB.");
            }

            string[] cacDong = File.ReadAllLines(duongDanFileSrt);
            List<(double BatDau, double KetThuc, string NoiDung)> cacKhoi = DocCacKhoiSrt(cacDong);
            return TachCauSrt(cacKhoi);
        }

        private static List<(double BatDau, double KetThuc, string NoiDung)> DocCacKhoiSrt(string[] cacDong)
        {
            List<(double BatDau, double KetThuc, string NoiDung)> cacKhoi =
                new List<(double BatDau, double KetThuc, string NoiDung)>();
            HashSet<int> cacSoThuTu = new HashSet<int>();
            int viTri = 0;
            // Mỗi khối gồm số thứ tự, mốc thời gian và các dòng nội dung.
            while (viTri < cacDong.Length)
            {
                if (string.IsNullOrWhiteSpace(cacDong[viTri]))
                {
                    viTri++;
                    continue;
                }

                int dongDau = viTri + 1;
                if (!QuyTacNhapLieu.ThuDocSoNguyenDuong(cacDong[viTri].Trim(), out int thuTu)
                    || !cacSoThuTu.Add(thuTu) || viTri + 1 >= cacDong.Length)
                {
                    throw new InvalidDataException($"Invalid or duplicate subtitle number at line {dongDau}.");
                }

                viTri++;
                string[] mocThoiGian = cacDong[viTri].Split("-->", StringSplitOptions.TrimEntries);
                viTri++;
                if (mocThoiGian.Length != 2 || !DocMocThoiGian(mocThoiGian[0], out double batDau)
                    || !DocMocThoiGian(mocThoiGian[1], out double ketThuc)
                    || !QuyTacNhapLieu.KhoangThoiGianHopLe(batDau, ketThuc))
                {
                    throw new InvalidDataException($"Invalid subtitle time range at line {dongDau + 1}. Use HH:mm:ss,fff and enter an end time after the start.");
                }

                List<string> noiDung = new List<string>();
                while (viTri < cacDong.Length && !string.IsNullOrWhiteSpace(cacDong[viTri]))
                {
                    noiDung.Add(cacDong[viTri].Trim());
                    viTri++;
                }

                string noiDungChuan = string.Join(" ", noiDung);
                if (string.IsNullOrWhiteSpace(noiDungChuan) || !QuyTacNhapLieu.LaVanBanHopLe(noiDungChuan))
                {
                    throw new InvalidDataException($"Invalid subtitle text in entry {thuTu}.");
                }

                cacKhoi.Add((batDau, ketThuc, noiDungChuan));
            }

            return cacKhoi;
        }

        private static List<CauChep> TachCauSrt(List<(double BatDau, double KetThuc, string NoiDung)> cacKhoi)
        {
            List<CauChep> cacCau = new List<CauChep>();
            StringBuilder noiDungGop = new StringBuilder();
            double batDauCau = 0;
            double ketThucCau = 0;

            foreach ((double batDauKhoi, double ketThucKhoi, string noiDungKhoi) in cacKhoi)
            {
                List<string> cacDoan = TachDoanTheoDauCham(noiDungKhoi);
                int tongKyTu = 0;
                foreach (string doan in cacDoan)
                {
                    tongKyTu += doan.Length;
                }

                // Chia thời gian của khối theo độ dài các đoạn, kể cả đoạn chưa hết câu.
                double doDaiKhoi = ketThucKhoi - batDauKhoi;
                double ketThucDoanTruoc = batDauKhoi;
                int soKyTuDaDoc = 0;
                foreach (string doan in cacDoan)
                {
                    double batDauDoan = ketThucDoanTruoc;
                    soKyTuDaDoc += doan.Length;
                    double ketThucDoan = ketThucKhoi;
                    if (soKyTuDaDoc < tongKyTu)
                    {
                        ketThucDoan = batDauKhoi + doDaiKhoi * soKyTuDaDoc / tongKyTu;
                    }
                    ketThucDoanTruoc = ketThucDoan;

                    bool chiCoDauCham = doan.AsSpan().Trim('.').IsEmpty;
                    if (noiDungGop.Length == 0)
                    {
                        if (chiCoDauCham)
                        {
                            continue;
                        }

                        batDauCau = batDauDoan;
                        ketThucCau = ketThucDoan;
                    }
                    else
                    {
                        if (!chiCoDauCham)
                        {
                            noiDungGop.Append(' ');
                        }

                        // Mốc cuối phải bao trọn câu nếu hai khối chồng thời gian.
                        ketThucCau = Math.Max(ketThucCau, ketThucDoan);
                    }

                    noiDungGop.Append(doan);
                    if (doan.EndsWith('.'))
                    {
                        ThemCauSrt(cacCau, noiDungGop.ToString(), batDauCau, ketThucCau);
                        noiDungGop.Clear();
                    }
                }
            }

            // Giữ phần còn lại và mốc cuối nếu SRT kết thúc thiếu dấu chấm.
            if (noiDungGop.Length > 0)
            {
                ThemCauSrt(cacCau, noiDungGop.ToString(), batDauCau, ketThucCau);
            }

            if (cacCau.Count == 0)
            {
                throw new InvalidDataException("The SRT file does not contain any subtitle sentences.");
            }

            return cacCau;
        }

        private static List<string> TachDoanTheoDauCham(string noiDung)
        {
            List<string> cacDoan = new List<string>();
            int dauDoan = 0;
            for (int i = 0; i < noiDung.Length; i++)
            {
                if (noiDung[i] != '.')
                {
                    continue;
                }

                // Giữ dấu chấm liền nhau với đoạn trước để tránh tạo câu trống.
                while (i + 1 < noiDung.Length && noiDung[i + 1] == '.')
                {
                    i++;
                }

                string doan = noiDung.Substring(dauDoan, i + 1 - dauDoan).Trim();
                cacDoan.Add(doan);
                dauDoan = i + 1;
            }

            if (dauDoan < noiDung.Length)
            {
                cacDoan.Add(noiDung.Substring(dauDoan).Trim());
            }

            return cacDoan;
        }

        private static void ThemCauSrt(List<CauChep> cacCau, string noiDung, double batDau, double ketThuc)
        {
            string noiDungChuan = ThemDauChamCuoiCau(noiDung);
            if (noiDungChuan.Length > GioiHanTranscript)
            {
                throw new InvalidDataException($"Subtitle sentence {cacCau.Count + 1} exceeds the 1,000 character limit, including the final period.");
            }

            if (!QuyTacNhapLieu.KhoangThoiGianHopLe(batDau, ketThuc))
            {
                throw new InvalidDataException($"Subtitle sentence {cacCau.Count + 1} must start at or after zero and end after it starts.");
            }

            if (cacCau.Count >= GioiHanSoCau)
            {
                throw new InvalidDataException($"The SRT file contains more than {GioiHanSoCau:N0} sentences.");
            }

            CauChep cau = new CauChep();
            cau.ThuTuCau = cacCau.Count + 1;
            cau.ThoiGianBatDau = batDau;
            cau.ThoiGianKetThuc = ketThuc;
            cau.NoiDungChuan = noiDungChuan;
            cau.TrangThaiDuyet = true;
            cacCau.Add(cau);
        }

        public static string ThemDauChamCuoiCau(string noiDung)
        {
            string noiDungCau = noiDung.Trim();
            if (noiDungCau.Length > 0 && !noiDungCau.EndsWith('.'))
            {
                noiDungCau += ".";
            }

            return noiDungCau;
        }

        private static bool DocMocThoiGian(string moc, out double soGiay)
        {
            soGiay = 0;
            if (moc.Length != 12 || moc[2] != ':' || moc[5] != ':' || moc[8] != ',' || moc.Contains('\0')
                || !int.TryParse(moc.AsSpan(0, 2), NumberStyles.None, CultureInfo.InvariantCulture, out int gio)
                || !int.TryParse(moc.AsSpan(3, 2), NumberStyles.None, CultureInfo.InvariantCulture, out int phut)
                || !int.TryParse(moc.AsSpan(6, 2), NumberStyles.None, CultureInfo.InvariantCulture, out int giay)
                || !int.TryParse(moc.AsSpan(9, 3), NumberStyles.None, CultureInfo.InvariantCulture, out int miliGiay)
                || phut > 59 || giay > 59)
            {
                return false;
            }

            soGiay = gio * 3600 + phut * 60 + giay + miliGiay / 1000d;
            return true;
        }

        private bool LaFileThuong(string duongDan)
        {
            return File.Exists(duongDan) && !LaLienKet(Path.GetDirectoryName(duongDan)!) && !LaLienKet(duongDan);
        }

        public static bool TenMp3HopLe(string? tenFile)
        {
            return !string.IsNullOrWhiteSpace(tenFile) && tenFile.Length <= 255
                && tenFile.IndexOfAny(Path.GetInvalidFileNameChars()) < 0
                && !tenFile.Contains('/') && !tenFile.Contains('\\') && !tenFile.Contains(':')
                && tenFile == Path.GetFileName(tenFile)
                && string.Equals(Path.GetExtension(tenFile), ".mp3", StringComparison.OrdinalIgnoreCase);
        }

        private static bool LaLienKet(string duongDan)
        {
            return (File.GetAttributes(duongDan) & FileAttributes.ReparsePoint) != 0;
        }

        private static void KiemTraTep(IFormFile? file, string duoiFile, long gioiHan, string thongBao)
        {
            if (file != null && (file.Length <= 0 || file.Length > gioiHan
                || !string.Equals(Path.GetExtension(file.FileName), duoiFile, StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidDataException(thongBao);
            }
        }
    }
}
