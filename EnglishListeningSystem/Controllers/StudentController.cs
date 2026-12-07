using EnglishListeningSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System.Data;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace EnglishListeningSystem.Controllers
{
    [Authorize(Roles = "Student")]
    public class StudentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly KhoAmThanhBaiHoc _khoAmThanh;

        public StudentController(ApplicationDbContext context, KhoAmThanhBaiHoc khoAmThanh)
        {
            _context = context;
            _khoAmThanh = khoAmThanh;
        }

        public async Task<IActionResult> Index()
        {
            List<DanhMuc> dsDanhMuc = await _context.DanhMucs
                .Include(dm => dm.BaiHocs)
                .Where(dm => dm.TrangThaiHienThi == true)
                .ToListAsync();

            return View(dsDanhMuc);
        }

        [Authorize(Roles = "Student")]
        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> History()
        {
            if (!ThuLayMaTaiKhoan(out int maTK))
            {
                return Forbid();
            }

            // Đọc điểm, lượt làm và danh sách bài trong cùng một ảnh chụp dữ liệu.
            await using IDbContextTransaction giaoDich =
                await _context.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead);

            int? tongDiemTichLuy = await _context.TaiKhoans.AsNoTracking()
                .Where(tk => tk.MaTK == maTK && tk.TrangThaiTK)
                .Select(tk => (int?)tk.DiemTichLuy)
                .SingleOrDefaultAsync();
            if (!tongDiemTichLuy.HasValue)
            {
                return Forbid();
            }

            Dictionary<int, DateTime> ngayLamGanNhat = await _context.TienDoBaiHocs.AsNoTracking()
                .Where(tienDo => tienDo.MaTK == maTK)
                .Select(tienDo => new { tienDo.MaBH, tienDo.NgayCapNhat })
                .ToDictionaryAsync(tienDo => tienDo.MaBH, tienDo => tienDo.NgayCapNhat);

            IQueryable<LamBai> dsLanLam = _context.LamBais.AsNoTracking().Where(lan => lan.MaTK == maTK);
            List<KetQuaLichSuTheoCau> dsKetQuaTheoCau = await dsLanLam
                .GroupBy(lan => new { lan.MaCau, lan.MaCauNavigation.MaBH })
                .Select(nhom => new KetQuaLichSuTheoCau(nhom.Key.MaCau, nhom.Key.MaBH,
                    nhom.Max(lan => lan.NgayLam), nhom.Count(lan => lan.SoLanSai == 0)))
                .ToListAsync();

            HashSet<int> dsMaCauDung = new HashSet<int>();
            foreach (KetQuaLichSuTheoCau ketQua in dsKetQuaTheoCau)
            {
                if (ketQua.SoLanDung > 0)
                {
                    dsMaCauDung.Add(ketQua.MaCau);
                }

                if (!ngayLamGanNhat.TryGetValue(ketQua.MaBH, out DateTime ngayDaLuu) || ketQua.NgayLam > ngayDaLuu)
                {
                    ngayLamGanNhat[ketQua.MaBH] = ketQua.NgayLam;
                }
            }

            List<BaiHoc> dsBaiHoc = new List<BaiHoc>();
            if (ngayLamGanNhat.Count > 0)
            {
                int[] dsMaBaiDaLam = ngayLamGanNhat.Keys.ToArray();
                dsBaiHoc = await _context.BaiHocs.AsNoTracking()
                    .Where(bh => dsMaBaiDaLam.Contains(bh.MaBH))
                    .Include(bh => bh.MaDMNavigation)
                    .Include(bh => bh.CauCheps)
                    .AsSplitQuery()
                    .ToListAsync();
            }

            int tongSoBaiHeThong = await _context.BaiHocs.CountAsync();
            await giaoDich.CommitAsync();

            Dictionary<int, int> tongSoCauTheoBai = new Dictionary<int, int>();
            Dictionary<int, int> soCauHoanThanhTheoBai = new Dictionary<int, int>();
            Dictionary<int, decimal> tyLeTheoBai = new Dictionary<int, decimal>();
            Dictionary<int, string> trangThaiTheoBai = new Dictionary<int, string>();
            int soBaiDaHoanThanh = 0;

            foreach (BaiHoc baiHoc in dsBaiHoc)
            {
                int tongSoCau = baiHoc.CauCheps.Count;
                int soCauHoanThanh = 0;
                foreach (CauChep cau in baiHoc.CauCheps)
                {
                    if (dsMaCauDung.Contains(cau.MaCau))
                    {
                        soCauHoanThanh++;
                    }
                }

                tongSoCauTheoBai[baiHoc.MaBH] = tongSoCau;
                soCauHoanThanhTheoBai[baiHoc.MaBH] = soCauHoanThanh;
                tyLeTheoBai[baiHoc.MaBH] = TinhTyLeLichSu(soCauHoanThanh, tongSoCau);
                if (tongSoCau > 0 && soCauHoanThanh >= tongSoCau)
                {
                    trangThaiTheoBai[baiHoc.MaBH] = "Completed";
                    soBaiDaHoanThanh++;
                }
                else
                {
                    trangThaiTheoBai[baiHoc.MaBH] = "In Progress";
                }
            }

            ViewBag.TongSoCau = tongSoCauTheoBai;
            ViewBag.SoCauHoanThanh = soCauHoanThanhTheoBai;
            ViewBag.TyLeHoanThanh = tyLeTheoBai;
            // Mỗi câu đúng lần đầu đóng góp một điểm cho bài học.
            ViewBag.DiemBaiHoc = soCauHoanThanhTheoBai;
            ViewBag.TrangThai = trangThaiTheoBai;
            ViewBag.NgayLamGanNhat = ngayLamGanNhat;
            ViewBag.TongDiemTichLuy = tongDiemTichLuy.Value;
            ViewBag.SoBaiDaHoanThanh = soBaiDaHoanThanh;
            ViewBag.TongSoBaiHeThong = tongSoBaiHeThong;
            ViewBag.TyLeHoanThanhChung = TinhTyLeLichSu(soBaiDaHoanThanh, tongSoBaiHeThong);

            return View(dsBaiHoc.OrderByDescending(bh => ngayLamGanNhat[bh.MaBH]).ThenBy(bh => bh.MaBH).ToList());
        }

        public Task<IActionResult> Baihoc(int id, string? search, string? level)
        {
            return DanhSachBaiHoc(id, search, level);
        }

        public async Task<IActionResult> DanhSachBaiHoc(int id, string? search, string? level)
        {
            if (!ModelState.IsValid || id < 1)
            {
                return BadRequest("Choose a valid topic.");
            }

            search = search?.Trim() ?? string.Empty;
            level = level?.Trim() ?? string.Empty;
            if (search.Length > QuyTacNhapLieu.GioiHanTimKiem || !QuyTacNhapLieu.LaVanBanHopLe(search))
            {
                return BadRequest("Enter a valid search term of up to 150 characters.");
            }
            if (level.Length > 0 && !QuyTacNhapLieu.LaCapDo(level))
            {
                return BadRequest("Select Beginner, Intermediate, or Advanced.");
            }

            DanhMuc? danhMuc = await _context.DanhMucs
                .AsNoTracking()
                .Include(item => item.BaiHocs)
                    .ThenInclude(lesson => lesson.DanhGias)
                .SingleOrDefaultAsync(item => item.MaDM == id && item.TrangThaiHienThi);

            if (danhMuc == null)
            {
                return NotFound();
            }

            IEnumerable<string> capDoCuaCacBai = danhMuc.BaiHocs.Select(bh => bh.CapDo);
            string[] dsCapDo = capDoCuaCacBai
                .Where(QuyTacNhapLieu.LaCapDo)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(capDo => capDo, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            IQueryable<CauChep> dsCauDaDuyet = _context.CauCheps
                .Where(cau => cau.TrangThaiDuyet && cau.MaBHNavigation.MaDM == id);
            IQueryable<IGrouping<int, CauChep>> nhomCauTheoBai = dsCauDaDuyet.GroupBy(cau => cau.MaBH);
            Dictionary<int, int> soCauTheoBai = await nhomCauTheoBai
                .Select(nhom => new { MaBH = nhom.Key, SoCau = nhom.Count() })
                .ToDictionaryAsync(item => item.MaBH, item => item.SoCau);

            // Lọc theo tên bài và cấp độ trước khi hiện danh sách.
            IEnumerable<BaiHoc> dsBaiPhuHop = danhMuc.BaiHocs
                .Where(bh => bh.TenBH.Contains(search, StringComparison.CurrentCultureIgnoreCase)
                    && (level.Length == 0 || string.Equals(bh.CapDo, level, StringComparison.OrdinalIgnoreCase)))
                .OrderBy(bh => bh.MaBH);

            List<StudentLesson> dsBaiHoc = new List<StudentLesson>();
            foreach (BaiHoc bh in dsBaiPhuHop)
            {
                int soCau = soCauTheoBai.GetValueOrDefault(bh.MaBH);
                double diemTrungBinh = TinhDiemTrungBinh(bh.DanhGias);
                StudentLesson baiHoc = new StudentLesson(
                    bh.MaBH, bh.TenBH, bh.CapDo, soCau, diemTrungBinh, bh.DanhGias.Count);
                dsBaiHoc.Add(baiHoc);
            }

            StudentLessonsViewModel model = new StudentLessonsViewModel(
                id, danhMuc.TenDM, search, level, dsCapDo, dsBaiHoc);
            return View(nameof(DanhSachBaiHoc), model);
        }

        [HttpGet]
        public Task<IActionResult> LuyenNghe(int id, int thuTu = 1)
        {
            return Lesson(id, thuTu);
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Lesson(int id, int thuTu = 1)
        {
            if (!ModelState.IsValid || id < 1 || thuTu < 1)
            {
                return BadRequest("Choose a valid lesson and sentence position.");
            }

            IQueryable<BaiHoc> baiHocHienThi = _context.BaiHocs.AsNoTracking()
                .Where(bh => bh.MaBH == id && bh.MaDMNavigation.TrangThaiHienThi)
                .Include(bh => bh.MaDMNavigation)
                .Include(bh => bh.CauCheps);
            BaiHoc? baiHoc = await baiHocHienThi.SingleOrDefaultAsync();
            if (baiHoc == null)
            {
                return NotFound();
            }

            if (baiHoc.CauCheps.Count == 0)
            {
                string? duongDanSrt = _khoAmThanh.TimFileSrt(baiHoc.AudioUrl);
                if (duongDanSrt != null)
                {
                    try
                    {
                        List<CauChep> cacCau = KhoAmThanhBaiHoc.DocFileSrt(duongDanSrt);
                        await NhapPhuDeNeuTrong(id, baiHoc.AudioUrl, cacCau);
                    }
                    catch (InvalidDataException loi)
                    {
                        ViewBag.LoiPhuDe = loi.Message;
                    }
                    catch (Exception loi) when (loi is IOException || loi is UnauthorizedAccessException)
                    {
                        ViewBag.LoiPhuDe = "The subtitles could not be read. Please try again later.";
                    }

                    baiHoc = await baiHocHienThi.SingleOrDefaultAsync();
                    if (baiHoc == null)
                    {
                        return NotFound();
                    }
                }
            }

            List<CauChep> dsCau = baiHoc.CauCheps.Where(cau => cau.TrangThaiDuyet)
                .OrderBy(cau => cau.ThuTuCau).ThenBy(cau => cau.MaCau).ToList();
            List<DanhGia> dsDanhGia = await _context.DanhGias.AsNoTracking()
                .Where(item => item.MaBH == id)
                .Include(item => item.MaTKNavigation)
                .OrderByDescending(item => item.NgayDanhGia)
                .ThenByDescending(item => item.MaDG)
                .ToListAsync();

            DanhGia? danhGiaHienTai = null;
            List<int> dsCauDaHoanThanh = new List<int>();
            if (ThuLayMaTaiKhoan(out int maTK))
            {
                danhGiaHienTai = dsDanhGia.Find(item => item.MaTK == maTK);
                List<int> dsMaCauDaXong = await TruyVanCauDaXong(maTK, id).ToListAsync();
                HashSet<int> maCauDaXong = new HashSet<int>(dsMaCauDaXong);
                foreach (CauChep cau in dsCau)
                {
                    if (maCauDaXong.Contains(cau.MaCau))
                    {
                        dsCauDaHoanThanh.Add(cau.MaCau);
                    }
                }
            }

            // Vị trí trong URL chỉ được mở đến câu chưa hoàn thành đầu tiên.
            int viTriCauDaMo = 1;
            for (int i = 0; i < dsCauDaHoanThanh.Count && i < dsCau.Count - 1; i++)
            {
                if (dsCau[i].MaCau != dsCauDaHoanThanh[i]) 
                {
                    break;
                }
                viTriCauDaMo++;
            }

            ViewBag.DiemDanhGiaTrungBinh = TinhDiemTrungBinh(dsDanhGia);
            ViewBag.TongLuotDanhGia = dsDanhGia.Count;
            ViewBag.DanhGiaHienTai = danhGiaHienTai;
            ViewBag.DanhGiaMoiNhat = dsDanhGia.Take(10).ToList();

            ViewBag.DanhSachCau = dsCau;
            ViewBag.DsCauDaHoanThanh = dsCauDaHoanThanh;
            ViewBag.ViTriCau = Math.Clamp(thuTu, 1, viTriCauDaMo);
            ViewBag.DiemTienDo = TinhTienDo(dsCauDaHoanThanh.Count, dsCau.Count);
            ViewBag.CoAudio = _khoAmThanh.TimFileMp3(baiHoc.AudioUrl) != null;
            return View(nameof(Lesson), baiHoc);
        }

        [Authorize]
        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> PhatAudio(int maBH)
        {
            if (!ModelState.IsValid || maBH < 1)
            {
                return BadRequest("Choose a valid lesson.");
            }

            string? tenFile = await _context.BaiHocs.AsNoTracking()
                .Where(bh => bh.MaBH == maBH && bh.MaDMNavigation.TrangThaiHienThi)
                .Select(bh => bh.AudioUrl)
                .SingleOrDefaultAsync();
            string? duongDan = _khoAmThanh.TimFileMp3(tenFile);
            if (duongDan == null)
            {
                return NotFound();
            }

            return PhysicalFile(duongDan, "audio/mpeg", enableRangeProcessing: true);
        }

        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> LayTranscriptCau(int maCau)
        {
            if (!ModelState.IsValid || maCau < 1)
            {
                return BadRequest(new { message = "Choose a valid sentence." });
            }

            if (!ThuLayMaTaiKhoan(out int maTK))
            {
                return Forbid();
            }

            string? noiDung = await TruyVanCauDaMo(maTK)
                .Where(cau => cau.MaCau == maCau)
                .Select(cau => cau.NoiDungChuan)
                .SingleOrDefaultAsync();
            if (noiDung == null)
            {
                return NotFound(new { message = "This sentence is unavailable. Reload the lesson and try again." });
            }

            return Json(new { text = noiDung });
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(32 * 1024)]
        public async Task<IActionResult> KiemTraTranscript(int maCau, 
            [Required(ErrorMessage = "Enter a transcript.")]
            [StringLength(KhoAmThanhBaiHoc.GioiHanTranscript, ErrorMessage = "Enter a transcript of up to 1,000 characters.")]
            string? noiDungNhap)
        {
            if (!ThuLayMaTaiKhoan(out int maTK))
            {
                return Forbid();
            }
            if (maCau < 1)
            {
                return BadRequest(new { message = "Choose a valid sentence." });
            }
            if (!ModelState.IsValid || !QuyTacNhapLieu.DoDaiHopLe(noiDungNhap, 1, KhoAmThanhBaiHoc.GioiHanTranscript)
                || !QuyTacNhapLieu.LaVanBanHopLe(noiDungNhap!))
            {
                return BadRequest(new { message = "Enter a valid transcript of up to 1,000 characters." });
            }

            int? maBH = await _context.CauCheps.AsNoTracking()
                .Where(cau => cau.MaCau == maCau && cau.TrangThaiDuyet && cau.MaBHNavigation.MaDMNavigation.TrangThaiHienThi)
                .Select(cau => (int?)cau.MaBH).SingleOrDefaultAsync();
            if (maBH == null)
            {
                return NotFound(new { message = "This sentence is no longer available. Reload the lesson." });
            }

            await using IDbContextTransaction giaoDich = await _context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
            // Khóa dòng tài khoản để hai lượt nộp không ghi trùng lần làm hoặc cộng điểm hai lần.
            List<TaiKhoan> dsTaiKhoan = await _context.TaiKhoans.FromSql(
                $@"SELECT * FROM `TaiKhoan` WHERE `MaTK` = {maTK} AND `TrangThaiTK` = TRUE
                    AND `VaiTro` = 'Student' FOR UPDATE").ToListAsync();
            TaiKhoan? taiKhoan = dsTaiKhoan.SingleOrDefault();
            if (taiKhoan == null)
            {
                return Forbid();
            }

            // Giữ câu hỏi ổn định trong lúc giảng viên có thể thay cả bộ phụ đề.
            await _context.Database.SqlQuery<int>(
                $"SELECT `MaBH` AS `Value` FROM `BaiHoc` WHERE `MaBH` = {maBH.Value} LOCK IN SHARE MODE").ToListAsync();
            CauChep? cau = await _context.CauCheps.AsNoTracking()
                .SingleOrDefaultAsync(item => item.MaCau == maCau && item.MaBH == maBH.Value
                    && item.TrangThaiDuyet && item.MaBHNavigation.MaDMNavigation.TrangThaiHienThi);
            if (cau == null)
            {
                return NotFound(new { message = "This sentence is no longer available. Reload the lesson." });
            }
            bool cauDaMo = await TruyVanCauDaMo(maTK).AnyAsync(item => item.MaCau == maCau);
            if (!cauDaMo)
            {
                return BadRequest(new { message = "Complete the previous sentences to unlock this one." });
            }
            if (cau.NoiDungChuan.Length > KhoAmThanhBaiHoc.GioiHanTranscript)
            {
                return UnprocessableEntity(new { message = "This transcript is too long to check." });
            }

            List<KetQuaTu> cacTu = ChamTranscript.SoSanh(cau.NoiDungChuan, noiDungNhap!);
            int soTuSai = cacTu.Count(tu => tu.Status != "correct");
            bool chinhXac = cacTu.Count > 0 && soTuSai == 0;
            IQueryable<LamBai> dsLanLam = _context.LamBais.Where(item => item.MaTK == maTK && item.MaCau == maCau);
            int? lanTruoc = await dsLanLam.MaxAsync(item => (int?)item.Lan);
            if (lanTruoc == int.MaxValue || lanTruoc < 1)
            {
                return Conflict(new { message = "This attempt could not be recorded because the attempt count is out of range." });
            }
            int lanLam = 1;
            if (lanTruoc.HasValue)
            {
                lanLam = lanTruoc.Value + 1;
            }
            bool daDung = await dsLanLam.AnyAsync(item => item.SoLanSai == 0);

            LamBai lanNay = new LamBai();
            lanNay.MaTK = maTK;
            lanNay.MaCau = maCau;
            lanNay.Lan = lanLam;
            lanNay.SoLanSai = soTuSai;
            if (!chinhXac && soTuSai == 0)
            {
                lanNay.SoLanSai = 1;
            }
            lanNay.TuVietSai = string.Join(" ", cacTu.Where(tu => tu.Status != "correct" && tu.Actual.Length > 0)
                .Select(tu => tu.Actual));
            lanNay.TuDung = cau.NoiDungChuan;
            lanNay.NgayLam = DateTime.Now;
            _context.LamBais.Add(lanNay);

            int soCauDaXong = await TruyVanCauDaXong(maTK, maBH.Value).CountAsync();
            IQueryable<CauChep> dsCauDaDuyet = _context.CauCheps.AsNoTracking()
                .Where(item => item.MaBH == maBH.Value && item.TrangThaiDuyet);
            int soCau = await dsCauDaDuyet.CountAsync();
            int diemCong = 0;
            if (chinhXac && !daDung)
            {
                if (taiKhoan.DiemTichLuy < 0 || taiKhoan.DiemTichLuy == int.MaxValue)
                {
                    return Conflict(new { message = "This attempt could not be recorded because the points total is out of range." });
                }

                soCauDaXong++;
                diemCong = 1;
                taiKhoan.DiemTichLuy += diemCong;
            }

            TienDoBaiHoc? tienDo = await _context.TienDoBaiHocs.FindAsync(maTK, maBH.Value);
            if (tienDo == null)
            {
                tienDo = new TienDoBaiHoc();
                tienDo.MaTK = maTK;
                tienDo.MaBH = maBH.Value;
                _context.TienDoBaiHocs.Add(tienDo);
            }
            tienDo.MucDoHoanThanh = TinhTienDo(soCauDaXong, soCau);
            tienDo.NgayCapNhat = lanNay.NgayLam;

            // Chỉ gửi toàn văn khi tất cả câu đã được trả lời đúng.
            Dictionary<int, string>? toanVan = null;
            if (soCau > 0 && soCauDaXong == soCau)
            {
                toanVan = await dsCauDaDuyet.ToDictionaryAsync(item => item.MaCau, item => item.NoiDungChuan);
            }

            await _context.SaveChangesAsync();
            await giaoDich.CommitAsync();

            return Json(new
            {
                correct = chinhXac,
                isCorrect = chinhXac,
                sentenceCompleted = daDung || chinhXac,
                completedCount = soCauDaXong,
                progress = tienDo.MucDoHoanThanh,
                pointsAwarded = diemCong,
                words = cacTu,
                fullTranscript = toanVan
            });
        }

        private async Task NhapPhuDeNeuTrong(int id, string tenFile, List<CauChep> cacCau)
        {
            await using IDbContextTransaction giaoDich = await _context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
            // Kiểm tra lại sau khi lấy khóa, tránh nhập trùng khi mở bài cùng lúc.
            await _context.Database.SqlQuery<int>(
                $"SELECT `MaBH` AS `Value` FROM `BaiHoc` WHERE `MaBH` = {id} FOR UPDATE").ToListAsync();
            string? tenFileHienTai = await _context.BaiHocs
                .Where(bh => bh.MaBH == id && bh.MaDMNavigation.TrangThaiHienThi && !bh.CauCheps.Any())
                .Select(bh => bh.AudioUrl).SingleOrDefaultAsync();
            if (string.Equals(tenFileHienTai, tenFile, StringComparison.Ordinal))
            {
                foreach (CauChep cau in cacCau)
                {
                    cau.MaBH = id;
                }
                _context.CauCheps.AddRange(cacCau);
                await _context.SaveChangesAsync();
            }
            await giaoDich.CommitAsync();
        }

        private bool ThuLayMaTaiKhoan(out int maTK)
        {
            // Cookie cũ lưu MaTK trong NameIdentifier.
            string? maTaiKhoan = User.FindFirstValue("MaTK");
            if (maTaiKhoan == null)
            {
                maTaiKhoan = User.FindFirstValue(ClaimTypes.NameIdentifier);
            }
            return QuyTacNhapLieu.ThuDocSoNguyenDuong(maTaiKhoan, out maTK);
        }

        private IQueryable<CauChep> TruyVanCauDaMo(int maTK)
        {
            IQueryable<CauChep> dsCauDaDuyet = _context.CauCheps.AsNoTracking().Where(cau => cau.TrangThaiDuyet);

            // Câu được mở khi mọi câu đứng trước đã có lượt làm đúng.
            return dsCauDaDuyet.Where(cau => cau.MaBHNavigation.MaDMNavigation.TrangThaiHienThi)
                .Where(cau => !dsCauDaDuyet.Any(cauTruoc => cauTruoc.MaBH == cau.MaBH
                    && (cauTruoc.ThuTuCau < cau.ThuTuCau
                        || (cauTruoc.ThuTuCau == cau.ThuTuCau && cauTruoc.MaCau < cau.MaCau))
                    && !cauTruoc.LamBais.Any(lan => lan.MaTK == maTK && lan.SoLanSai == 0)));
        }

        private IQueryable<int> TruyVanCauDaXong(int maTK, int maBH)
        {
            return _context.LamBais.Where(lan => lan.MaTK == maTK && lan.SoLanSai == 0
                && lan.MaCauNavigation.MaBH == maBH && lan.MaCauNavigation.TrangThaiDuyet)
                .Select(lan => lan.MaCau).Distinct();
        }

        private static decimal TinhTienDo(int soCauDaXong, int soCau)
        {
            if (soCau == 0)
            {
                return 0m;
            }
            return Math.Round(100m * soCauDaXong / soCau, 2, MidpointRounding.AwayFromZero);
        }

        private static decimal TinhTyLeLichSu(int soDaHoanThanh, int tongSo)
        {
            if (tongSo == 0)
            {
                return 0m;
            }
            else if (soDaHoanThanh >= tongSo)
            {
                return 100m;
            }

            // Giữ mốc 100% cho bài hoặc khóa học thực sự đã hoàn thành.
            decimal tyLe = Math.Round(100m * soDaHoanThanh / tongSo, 1, MidpointRounding.AwayFromZero);
            return Math.Min(tyLe, 99.9m);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DanhGiaBaiHoc(int maBH, int thuTu,
            [Range(1, 5, ErrorMessage = "Choose a rating from 1 to 5 stars.")] int soSao,
            [StringLength(500, ErrorMessage = "Comments can be up to 500 characters.")] string? nhanXet)
        {
            if (!ThuLayMaTaiKhoan(out int maTK))
            {
                return Forbid();
            }

            if (maBH < 1 || thuTu < 1)
            {
                return BadRequest("Choose a valid lesson and sentence position.");
            }

            bool nhanXetKhongHopLe = nhanXet != null && (nhanXet.Length > 500 || !QuyTacNhapLieu.LaVanBanHopLe(nhanXet));
            if (!ModelState.IsValid || soSao < 1 || soSao > 5 || nhanXetKhongHopLe)
            {
                TempData["DanhGiaError"] = "Choose a rating from 1 to 5 stars and enter a valid comment of up to 500 characters.";
                return RedirectToAction(nameof(Lesson), new { id = maBH, thuTu });
            }

            bool baiHocHienThi = await _context.BaiHocs
                .AnyAsync(bh => bh.MaBH == maBH && bh.MaDMNavigation.TrangThaiHienThi);
            if (baiHocHienThi == false)
            {
                return NotFound();
            }

            if (string.IsNullOrWhiteSpace(nhanXet))
            {
                nhanXet = null;
            }
            else
            {
                nhanXet = nhanXet.Trim();
            }

            DateTime ngayDanhGia = DateTime.Now;

            // Nếu đã đánh giá bài này, MySQL cập nhật đánh giá cũ.
            FormattableString lenhSql = $@"INSERT INTO `DanhGia` (`MaTK`, `MaBH`, `SoSao`, `NhanXet`, `NgayDanhGia`)
                VALUES ({maTK}, {maBH}, {soSao}, {nhanXet}, {ngayDanhGia})
                ON DUPLICATE KEY UPDATE `SoSao` = {soSao}, `NhanXet` = {nhanXet}, `NgayDanhGia` = {ngayDanhGia}";
            await _context.Database.ExecuteSqlInterpolatedAsync(lenhSql);

            TempData["DanhGiaSuccess"] = "Your review has been saved.";
            return RedirectToAction(nameof(Lesson), new { id = maBH, thuTu });
        }

        private static double TinhDiemTrungBinh(ICollection<DanhGia> danhGias)
        {
            if (danhGias.Count == 0)
            {
                return 0;
            }

            double diemTrungBinh = danhGias.Average(dg => dg.SoSao);
            // Làm tròn điểm để hiển thị một chữ số thập phân.
            return Math.Round(diemTrungBinh, 1, MidpointRounding.AwayFromZero);
        }

        private sealed class KetQuaLichSuTheoCau
        {
            public KetQuaLichSuTheoCau(int maCau, int maBH, DateTime ngayLam, int soLanDung)
            {
                MaCau = maCau;
                MaBH = maBH;
                NgayLam = ngayLam;
                SoLanDung = soLanDung;
            }

            public int MaCau { get; }
            public int MaBH { get; }
            public DateTime NgayLam { get; }
            public int SoLanDung { get; }
        }
    }
}
