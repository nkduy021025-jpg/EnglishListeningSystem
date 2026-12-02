using System.Data;
using System.Data.Common;
using System.Security.Claims;
using System.Text.Json;
using EnglishListeningSystem.Models;
using EnglishListeningSystem.Models.ViewModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace EnglishListeningSystem.Controllers
{
    [Authorize(Roles = "Instructor,Admin")]
    public class InstructorController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly KhoAmThanhBaiHoc _khoAmThanh;

        public InstructorController(ApplicationDbContext context, KhoAmThanhBaiHoc khoAmThanh)
        {
            _context = context;
            _khoAmThanh = khoAmThanh;
        }

        [Authorize(Roles = "Instructor")]
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            List<InstructorTopicSummary> dsDanhMuc = await _context.DanhMucs.AsNoTracking()
                .OrderBy(dm => dm.MaDM)
                .Select(dm => new InstructorTopicSummary
                {
                    MaDM = dm.MaDM,
                    TenDM = dm.TenDM,
                    SoBaiHoc = dm.BaiHocs.Count
                })
                .ToListAsync();

            return View(dsDanhMuc);
        }

        [Authorize(Roles = "Instructor,Admin")]
        [HttpGet]
        public async Task<IActionResult> ManageTopics()
        {
            List<DanhMuc> dsChuDe = await _context.DanhMucs.AsNoTracking()
                .Include(dm => dm.BaiHocs)
                .OrderBy(dm => dm.MaDM)
                .ToListAsync();

            return View(dsChuDe);
        }

        [Authorize(Roles = "Instructor,Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> AddTopic(string? tenDM, string? moTa)
        {
            return LuuChuDe(null, tenDM, moTa);
        }

        [Authorize(Roles = "Instructor,Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> EditTopic(int maDM, string? tenDM, string? moTa)
        {
            return LuuChuDe(maDM, tenDM, moTa);
        }

        [Authorize(Roles = "Instructor,Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteTopic(int maDM)
        {
            if (!ModelState.IsValid || maDM < 1)
            {
                TempData["ErrorMessage"] = "Choose a valid topic.";
                return RedirectToAction(nameof(ManageTopics));
            }

            try
            {
                await using IDbContextTransaction giaoDich =
                    await _context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);

                // Giữ khóa trên chủ đề để không thể thêm bài học trong lúc kiểm tra và xóa.
                List<DanhMuc> dsChuDe = await _context.DanhMucs.FromSql(
                    $"SELECT * FROM `DanhMuc` WHERE `MaDM` = {maDM} FOR UPDATE").ToListAsync();
                DanhMuc? dm = dsChuDe.SingleOrDefault();
                if (dm == null)
                {
                    TempData["ErrorMessage"] = "Topic not found!";
                    return RedirectToAction(nameof(ManageTopics));
                }

                int soBaiHoc = await _context.BaiHocs.CountAsync(bh => bh.MaDM == maDM);
                if (soBaiHoc > 0)
                {
                    TempData["ErrorMessage"] = "Cannot delete this topic because it still contains lessons. Please delete all lessons in this topic first!";
                    return RedirectToAction(nameof(ManageTopics));
                }

                _context.DanhMucs.Remove(dm);
                await _context.SaveChangesAsync();
                await giaoDich.CommitAsync();
                TempData["SuccessMessage"] = "Topic deleted successfully!";
            }
            catch (Exception loi) when (loi is DbUpdateException || loi is DbException)
            {
                TempData["ErrorMessage"] = "The topic could not be deleted. Please try again.";
            }

            return RedirectToAction(nameof(ManageTopics));
        }

        [HttpGet]
        public async Task<IActionResult> Topic(int maDM, bool tuQuanLy = false)
        {
            if (!ModelState.IsValid || maDM < 1)
            {
                return BadRequest("Choose a valid topic.");
            }

            DanhMuc? danhMuc = await _context.DanhMucs.AsNoTracking()
                .SingleOrDefaultAsync(dm => dm.MaDM == maDM);
            if (danhMuc == null)
            {
                return NotFound();
            }

            List<InstructorLessonSummary> dsBaiHoc = await _context.BaiHocs.AsNoTracking()
                .Where(bh => bh.MaDM == maDM)
                .OrderByDescending(bh => bh.MaBH)
                .Select(bh => new InstructorLessonSummary
                {
                    MaBH = bh.MaBH,
                    TenBH = bh.TenBH,
                    CapDo = bh.CapDo,
                    SoCauHoi = bh.CauCheps.Count
                })
                .ToListAsync();

            ViewData["TuQuanLyChuDe"] = tuQuanLy || !User.IsInRole("Instructor");
            return View(new InstructorTopicViewModel(maDM, danhMuc.TenDM, dsBaiHoc));
        }

        [Authorize(Roles = "Instructor")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(KhoAmThanhBaiHoc.GioiHanYeuCau)]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public Task<IActionResult> ThemBaiHoc(int maDM, string? tenBH, string? capDo,
            IFormFile? audioFile, IFormFile? srtFile)
        {
            return PrepareAddLesson(maDM, tenBH, capDo, audioFile, srtFile);
        }

        [Authorize(Roles = "Instructor")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(KhoAmThanhBaiHoc.GioiHanYeuCau)]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> PrepareAddLesson(int maDM, string? tenBH, string? capDo,
            IFormFile? audioFile, IFormFile? srtFile)
        {
            if (!ModelState.IsValid || maDM < 1)
            {
                return BadRequest("Choose a valid topic.");
            }

            tenBH = tenBH?.Trim();
            string? loiBaiHoc = KiemTraNoiDungBaiHoc(tenBH, capDo);
            if (loiBaiHoc != null)
            {
                TempData["ErrorMessage"] = loiBaiHoc;
                return RedirectToAction(nameof(Topic), new { maDM });
            }

            DanhMuc? danhMuc = await _context.DanhMucs.AsNoTracking()
                .SingleOrDefaultAsync(dm => dm.MaDM == maDM);
            if (danhMuc == null)
            {
                return NotFound();
            }

            if (!QuyTacNhapLieu.ThuDocSoNguyenDuong(User.FindFirstValue(ClaimTypes.NameIdentifier), out int maTK))
            {
                return Forbid();
            }

            if (audioFile == null || srtFile == null)
            {
                TempData["ErrorMessage"] = "Choose both an MP3 audio file and an SRT subtitle file.";
                return RedirectToAction(nameof(Topic), new { maDM });
            }

            InstructorLessonDraft banNhap = new InstructorLessonDraft(maTK, maDM, tenBH!, capDo!);
            try
            {
                (string tenFile, List<CauChep> cacCau) = await _khoAmThanh.LuuBanNhapAsync(
                    banNhap, audioFile, srtFile, HttpContext.RequestAborted);
                return View("AddLesson", new InstructorLessonReview(banNhap, danhMuc.TenDM, tenFile, cacCau));
            }
            catch (InvalidDataException loiTep)
            {
                TempData["ErrorMessage"] = loiTep.Message;
            }
            catch (Exception loiLuu) when (loiLuu is IOException || loiLuu is UnauthorizedAccessException)
            {
                TempData["ErrorMessage"] = "We couldn't save the lesson files. Please try again.";
            }

            return RedirectToAction(nameof(Topic), new { maDM });
        }

        [Authorize(Roles = "Instructor")]
        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> PhatAudioTam(string fileName)
        {
            if (!KhoAmThanhBaiHoc.TenMp3HopLe(fileName))
            {
                return BadRequest("Choose a valid MP3 file.");
            }

            try
            {
                using FileStream? tepBanNhap = _khoAmThanh.MoBanNhap(fileName, chiDoc: true);
                if (await DocBanNhapCuaGiangVien(tepBanNhap) == null)
                {
                    return NotFound();
                }

                string? duongDanFile = _khoAmThanh.TimFileMp3(fileName);
                if (duongDanFile == null)
                {
                    return NotFound();
                }

                return PhysicalFile(duongDanFile, "audio/mpeg", enableRangeProcessing: true);
            }
            catch (Exception loi) when (loi is IOException || loi is UnauthorizedAccessException)
            {
                return StatusCode(StatusCodes.Status409Conflict);
            }
        }

        [Authorize(Roles = "Instructor")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestFormLimits(ValueCountLimit = KhoAmThanhBaiHoc.GioiHanTruongXacNhan)]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> ConfirmAddLesson(int maDM, string tenBH, string capDo, string audioUrl,
            IFormCollection form)
        {
            if (!ModelState.IsValid || maDM < 1 || !KhoAmThanhBaiHoc.TenMp3HopLe(audioUrl))
            {
                return BadRequest("Choose a valid topic and lesson draft.");
            }

            string? loiBaiHoc = KiemTraNoiDungBaiHoc(tenBH, capDo);
            if (loiBaiHoc != null)
            {
                return BadRequest(loiBaiHoc);
            }

            try
            {
                using (FileStream? tepBanNhap = _khoAmThanh.MoBanNhap(audioUrl))
                {
                    if (tepBanNhap == null || tepBanNhap.Length == 0)
                    {
                        bool coMaTaiKhoan = QuyTacNhapLieu.ThuDocSoNguyenDuong(User.FindFirstValue(ClaimTypes.NameIdentifier), out int maTK);
                        if (coMaTaiKhoan && await _context.BaiHocs.AnyAsync(bh =>
                            bh.AudioUrl == audioUrl && bh.MaDM == maDM && bh.MaTK == maTK))
                        {
                            TempData["SuccessMessage"] = "The lesson has been added.";
                            return RedirectToAction(nameof(Topic), new { maDM });
                        }

                        return NotFound();
                    }

                    InstructorLessonDraft? banNhap = await DocBanNhapCuaGiangVien(tepBanNhap);
                    if (banNhap == null)
                    {
                        return NotFound();
                    }

                    if (banNhap.MaDM != maDM || banNhap.TenBH != tenBH || banNhap.CapDo != capDo)
                    {
                        return BadRequest("The topic, title, or level does not match this lesson draft.");
                    }

                    // Nếu yêu cầu trước đã ghi MySQL, không tạo bài học lần nữa.
                    if (!await _context.BaiHocs.AnyAsync(bh => bh.AudioUrl == audioUrl))
                    {
                        DanhMuc? danhMuc = await _context.DanhMucs.AsNoTracking()
                            .SingleOrDefaultAsync(dm => dm.MaDM == maDM);
                        if (danhMuc == null)
                        {
                            return NotFound();
                        }

                        string? duongDanSrt = _khoAmThanh.TimFileSrt(audioUrl);
                        if (duongDanSrt == null)
                        {
                            TempData["ErrorMessage"] = "The uploaded files are missing. Please upload them again.";
                            return RedirectToAction(nameof(Topic), new { maDM });
                        }

                        List<CauChep> cacCau = KhoAmThanhBaiHoc.DocFileSrt(duongDanSrt);
                        InstructorLessonReview model = new InstructorLessonReview(banNhap, danhMuc.TenDM, audioUrl, cacCau);
                        if (!DungMocTranscript(cacCau, form))
                        {
                            ViewData["ReviewError"] = "Each subtitle must keep its original order and time range. The start time must be non-negative and earlier than the end time.";
                            return View("AddLesson", model);
                        }

                        if (!CapNhatTranscript(cacCau, form))
                        {
                            ViewData["ReviewError"] = "Enter a transcript of up to 1,000 characters, including the final period, for every question.";
                            return View("AddLesson", model);
                        }

                        BaiHoc baiHoc = new BaiHoc();
                        baiHoc.MaDM = banNhap.MaDM;
                        baiHoc.MaTK = banNhap.MaTK;
                        baiHoc.TenBH = banNhap.TenBH;
                        baiHoc.CapDo = banNhap.CapDo;
                        baiHoc.AudioUrl = audioUrl;
                        baiHoc.CauCheps = cacCau;

                        // EF lưu bài học và các câu nghe trong cùng một giao dịch.
                        _context.BaiHocs.Add(baiHoc);
                        try
                        {
                            await _context.SaveChangesAsync();
                        }
                        catch (Exception loi) when (loi is DbUpdateException || loi is DbException)
                        {
                            ViewData["ReviewError"] = "We couldn't add the lesson. Please try confirming again.";
                            return View("AddLesson", model);
                        }
                    }

                    tepBanNhap.SetLength(0);
                }

                _khoAmThanh.XoaBanNhap(audioUrl);
                TempData["SuccessMessage"] = "The lesson has been added.";
                return RedirectToAction(nameof(Topic), new { maDM });
            }
            catch (InvalidDataException loi)
            {
                TempData["ErrorMessage"] = loi.Message;
            }
            catch (Exception loi) when (loi is IOException || loi is UnauthorizedAccessException || loi is DbException)
            {
                TempData["ErrorMessage"] = "We couldn't confirm the lesson. Go back to the review and try again.";
            }

            return RedirectToAction(nameof(Topic), new { maDM });
        }

        [Authorize(Roles = "Instructor")]
        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult CancelAddLesson(int maDM, string audioUrl)
        {
            if (!ModelState.IsValid || maDM < 1 || !KhoAmThanhBaiHoc.TenMp3HopLe(audioUrl))
            {
                return BadRequest("Choose a valid topic and lesson draft.");
            }

            ViewData["MaDM"] = maDM;
            return View(model: audioUrl);
        }

        [Authorize(Roles = "Instructor")]
        [HttpPost]
        [ActionName(nameof(CancelAddLesson))]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HuyBanNhap(int maDM, string audioUrl)
        {
            if (!ModelState.IsValid || maDM < 1 || !KhoAmThanhBaiHoc.TenMp3HopLe(audioUrl))
            {
                return BadRequest("Choose a valid topic and lesson draft.");
            }

            try
            {
                using (FileStream? tepBanNhap = _khoAmThanh.MoBanNhap(audioUrl))
                {
                    if (tepBanNhap == null || tepBanNhap.Length == 0)
                    {
                        return RedirectToAction(nameof(Topic), new { maDM });
                    }

                    InstructorLessonDraft? banNhap = await DocBanNhapCuaGiangVien(tepBanNhap);
                    if (banNhap == null || banNhap.MaDM != maDM)
                    {
                        return NotFound();
                    }

                    bool daLuu = await _context.BaiHocs.AnyAsync(bh => bh.AudioUrl == audioUrl);
                    if (!daLuu && !_khoAmThanh.XoaTepDaTaiLen(audioUrl))
                    {
                        TempData["ErrorMessage"] = "We couldn't remove the uploaded files. Please try again.";
                        return RedirectToAction(nameof(CancelAddLesson), new { maDM, audioUrl });
                    }

                    tepBanNhap.SetLength(0);
                }

                _khoAmThanh.XoaBanNhap(audioUrl);
            }
            catch (Exception loi) when (loi is IOException || loi is UnauthorizedAccessException || loi is DbException)
            {
                TempData["ErrorMessage"] = "We couldn't discard the draft. Please try again.";
                return RedirectToAction(nameof(CancelAddLesson), new { maDM, audioUrl });
            }

            return RedirectToAction(nameof(Topic), new { maDM });
        }

        [Authorize(Roles = "Instructor")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(KhoAmThanhBaiHoc.GioiHanYeuCau)]
        public async Task<IActionResult> SuaBaiHoc(InstructorLessonInput model,
            IFormFile? audioFile, IFormFile? srtFile)
        {
            int maBH = model.MaBH;
            if (maBH < 1)
            {
                return BadRequest("Choose a valid lesson.");
            }

            string? tenBH = model.TenBH?.Trim();
            string? loi = KiemTraNoiDungBaiHoc(tenBH, model.CapDo);
            if (loi == null && (!ModelState.IsValid || !await _context.DanhMucs.AnyAsync(dm => dm.MaDM == model.MaDM)))
            {
                loi = "Choose an existing topic and check the lesson details.";
            }
            if (loi != null)
            {
                TempData["ErrorMessage"] = loi;
                return RedirectToAction(nameof(DanhSachCauHoi), new { maBH });
            }

            BaiHoc? baiHocHienTai = await _context.BaiHocs.AsNoTracking()
                .SingleOrDefaultAsync(bh => bh.MaBH == model.MaBH);
            if (baiHocHienTai == null)
            {
                TempData["ErrorMessage"] = "The lesson you tried to edit could not be found.";
                return RedirectToAction(nameof(Index));
            }

            string? fileDaTai = null;
            bool dangCommit = false;
            try
            {
                bool dungAudioHienTai = audioFile == null && srtFile != null;
                List<CauChep> cacCau = new List<CauChep>();
                if (audioFile != null || srtFile != null)
                {
                    (fileDaTai, cacCau) = await _khoAmThanh.LuuTepAsync(audioFile, srtFile,
                        baiHocHienTai.AudioUrl, HttpContext.RequestAborted);
                }

                await using IDbContextTransaction giaoDich =
                    await _context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
                List<BaiHoc> dsBai = await _context.BaiHocs.FromSql(
                    $"SELECT * FROM `BaiHoc` WHERE `MaBH` = {model.MaBH} FOR UPDATE").ToListAsync();
                BaiHoc? baiHoc = dsBai.SingleOrDefault();
                if (baiHoc == null || (dungAudioHienTai && baiHoc.AudioUrl != baiHocHienTai.AudioUrl))
                {
                    TempData["ErrorMessage"] = "The lesson or its audio has changed. Reload the page and try again.";
                    return RedirectToAction(nameof(DanhSachCauHoi), new { maBH });
                }

                if (cacCau.Count > 0)
                {
                    // Không thay phụ đề sau khi học viên đã làm bài.
                    IQueryable<CauChep> cauHoiCu = _context.CauCheps.Where(cau => cau.MaBH == baiHoc.MaBH);
                    bool coLuotLam = await cauHoiCu.AnyAsync(cau => cau.LamBais.Any());
                    bool coTienDo = await _context.TienDoBaiHocs.AnyAsync(tienDo =>
                        tienDo.MaBH == baiHoc.MaBH && tienDo.MucDoHoanThanh > 0);
                    if (coLuotLam || coTienDo)
                    {
                        TempData["ErrorMessage"] = "The subtitles cannot be replaced after students have attempted this lesson.";
                        return RedirectToAction(nameof(DanhSachCauHoi), new { maBH });
                    }

                    await cauHoiCu.ExecuteDeleteAsync();
                    foreach (CauChep cau in cacCau)
                    {
                        cau.MaBH = baiHoc.MaBH;
                    }
                    _context.CauCheps.AddRange(cacCau);
                }

                baiHoc.TenBH = tenBH!;
                baiHoc.MaDM = model.MaDM;
                baiHoc.CapDo = model.CapDo!;
                if (fileDaTai != null)
                {
                    baiHoc.AudioUrl = fileDaTai;
                }
                await _context.SaveChangesAsync();
                dangCommit = true;
                await giaoDich.CommitAsync();
                TempData["SuccessMessage"] = "The lesson has been updated.";
            }
            catch (InvalidDataException loiTep)
            {
                TempData["ErrorMessage"] = loiTep.Message;
            }
            catch (Exception loiLuu) when (loiLuu is IOException || loiLuu is UnauthorizedAccessException)
            {
                TempData["ErrorMessage"] = "We couldn't save the lesson files. Please try again.";
            }
            catch (Exception loiLuu) when (loiLuu is DbUpdateException || loiLuu is DbException)
            {
                TempData["ErrorMessage"] = "We couldn't save the lesson. The lesson or topic may have changed.";
            }
            finally
            {
                if (!dangCommit && fileDaTai != null)
                {
                    _khoAmThanh.XoaTepDaTaiLen(fileDaTai);
                }
            }

            return RedirectToAction(nameof(DanhSachCauHoi), new { maBH });
        }

        [Authorize(Roles = "Instructor")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> XoaBaiHoc(int id, int? maDM)
        {
            if (!ModelState.IsValid || id < 1 || maDM < 1)
            {
                return BadRequest("Choose a valid lesson and topic.");
            }

            IQueryable<BaiHoc> baiHocTheoMa = _context.BaiHocs.Where(bh => bh.MaBH == id);
            if (maDM.HasValue)
            {
                baiHocTheoMa = baiHocTheoMa.Where(bh => bh.MaDM == maDM.Value);
            }

            try
            {
                await using IDbContextTransaction giaoDich =
                    await _context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
                // Khóa bài học như lúc nộp bài để bảo vệ dữ liệu học viên.
                List<BaiHoc> dsBai = await _context.BaiHocs.FromSql(
                    $"SELECT * FROM `BaiHoc` WHERE `MaBH` = {id} FOR UPDATE").AsNoTracking().ToListAsync();
                BaiHoc? baiHoc = dsBai.SingleOrDefault();
                if (baiHoc == null || (maDM.HasValue && baiHoc.MaDM != maDM.Value))
                {
                    TempData["ErrorMessage"] = "The lesson you tried to delete could not be found in this topic.";
                }
                else
                {
                    maDM = baiHoc.MaDM;
                    IQueryable<BaiHoc> baiHocChuaCoDuLieu = baiHocTheoMa.Where(bh =>
                        !bh.CauCheps.Any(cau => cau.LamBais.Any()) && !bh.DanhGias.Any()
                        && !bh.GhiChus.Any() && !bh.TienDoBaiHocs.Any() && !bh.TuVungs.Any());

                    int soBaiDaXoa = await baiHocChuaCoDuLieu.ExecuteDeleteAsync();
                    await giaoDich.CommitAsync();
                    if (soBaiDaXoa > 0)
                    {
                        TempData["SuccessMessage"] = "The lesson has been deleted.";
                    }
                    else
                    {
                        TempData["ErrorMessage"] = "Lessons with student activity cannot be deleted.";
                    }
                }
            }
            catch (DbException)
            {
                TempData["ErrorMessage"] = "We couldn't delete the lesson. Check for related records and try again.";
            }

            if (maDM.HasValue)
            {
                return RedirectToAction(nameof(Topic), new { maDM });
            }

            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Instructor")]
        [HttpGet]
        public async Task<IActionResult> DanhSachCauHoi(int maBH)
        {
            if (!ModelState.IsValid || maBH < 1)
            {
                return BadRequest("Choose a valid lesson.");
            }

            BaiHoc? baiHoc = await _context.BaiHocs.AsNoTracking()
                .FirstOrDefaultAsync(bh => bh.MaBH == maBH);
            if (baiHoc == null)
            {
                return NotFound();
            }

            List<CauChep> dsCauHoi = await _context.CauCheps.AsNoTracking()
                .Where(cau => cau.MaBH == maBH)
                .OrderBy(cau => cau.ThuTuCau)
                .ThenBy(cau => cau.MaCau)
                .ToListAsync();

            ViewBag.DanhSachCauHoi = dsCauHoi;
            ViewBag.DanhMucs = await _context.DanhMucs.AsNoTracking()
                .OrderBy(dm => dm.MaDM)
                .ToListAsync();
            return View(baiHoc);
        }

        [Authorize(Roles = "Instructor")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SuaCauHoi(InstructorQuestionInput model)
        {
            if (model.MaCau < 1 || model.MaBH < 1)
            {
                return BadRequest("Choose a valid question and lesson.");
            }

            bool docDuocBatDau = QuyTacNhapLieu.ThuDocSoGiay(model.ThoiGianBatDau, out double batDau);
            bool docDuocKetThuc = QuyTacNhapLieu.ThuDocSoGiay(model.ThoiGianKetThuc, out double ketThuc);
            if (!docDuocBatDau || !docDuocKetThuc || !QuyTacNhapLieu.KhoangThoiGianHopLe(batDau, ketThuc))
            {
                TempData["ErrorMessage"] = "Enter times in seconds using a decimal point. Start time must be non-negative and earlier than end time.";
                return RedirectToAction(nameof(DanhSachCauHoi), new { maBH = model.MaBH });
            }

            string noiDungChuan = KhoAmThanhBaiHoc.ThemDauChamCuoiCau(model.NoiDungChuan ?? string.Empty);
            if (!ModelState.IsValid || model.ThuTuCau < 1 || !NoiDungCauHopLe(noiDungChuan)
                || (model.GoiY != null && !QuyTacNhapLieu.LaVanBanHopLe(model.GoiY)))
            {
                TempData["ErrorMessage"] = "Enter a positive question order, a transcript of up to 1,000 characters, and an optional hint of up to 255 characters.";
                return RedirectToAction(nameof(DanhSachCauHoi), new { maBH = model.MaBH });
            }

            CauChep? cauHoi = await _context.CauCheps.FindAsync(model.MaCau);
            if (cauHoi == null || cauHoi.MaBH != model.MaBH)
            {
                return NotFound();
            }

            cauHoi.ThuTuCau = model.ThuTuCau;
            cauHoi.NoiDungChuan = noiDungChuan;
            cauHoi.ThoiGianBatDau = batDau;
            cauHoi.ThoiGianKetThuc = ketThuc;
            string? goiY = model.GoiY;
            if (goiY != null)
            {
                goiY = goiY.Trim();
            }
            cauHoi.GoiY = goiY;
            try
            {
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "The question has been updated.";
            }
            catch (DbUpdateException)
            {
                TempData["ErrorMessage"] = "We couldn't save the question. It may have changed.";
            }

            return RedirectToAction(nameof(DanhSachCauHoi), new { maBH = model.MaBH });
        }

        [Authorize(Roles = "Instructor")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> XoaCauHoi(int id, int maBH)
        {
            if (!ModelState.IsValid || id < 1 || maBH < 1)
            {
                return BadRequest("Choose a valid question and lesson.");
            }

            IQueryable<CauChep> cauHoiTheoMa = _context.CauCheps.Where(cau => cau.MaCau == id && cau.MaBH == maBH);
            try
            {
                int soCauDaXoa = await cauHoiTheoMa.Where(cau => !cau.LamBais.Any()).ExecuteDeleteAsync();
                if (soCauDaXoa > 0)
                {
                    TempData["SuccessMessage"] = "The question has been deleted.";
                }
                else if (await cauHoiTheoMa.AnyAsync())
                {
                    TempData["ErrorMessage"] = "You can only delete questions that students haven't attempted.";
                }
                else
                {
                    return NotFound();
                }
            }
            catch (DbException)
            {
                TempData["ErrorMessage"] = "We couldn't delete the question. Check for related records and try again.";
            }

            return RedirectToAction(nameof(DanhSachCauHoi), new { maBH });
        }

        private async Task<IActionResult> LuuChuDe(int? maDM, string? tenDM, string? moTa)
        {
            if (!ModelState.IsValid || maDM < 1)
            {
                TempData["ErrorMessage"] = "Choose a valid topic.";
                return RedirectToAction(nameof(ManageTopics));
            }

            string tenDaChuanHoa = tenDM?.Trim() ?? string.Empty;
            if (!QuyTacNhapLieu.DoDaiHopLe(tenDaChuanHoa, 3, QuyTacNhapLieu.GioiHanTenChuDe)
                || !QuyTacNhapLieu.LaVanBanHopLe(tenDaChuanHoa))
            {
                TempData["ErrorMessage"] = "Enter a valid topic name between 3 and 100 characters.";
                return RedirectToAction(nameof(ManageTopics));
            }

            if (moTa != null && !QuyTacNhapLieu.LaVanBanHopLe(moTa))
            {
                TempData["ErrorMessage"] = "The description contains an invalid character.";
                return RedirectToAction(nameof(ManageTopics));
            }

            try
            {
                // Kiểm tra trùng tên và lưu trong cùng giao dịch để tránh hai lượt ghi trùng.
                await using IDbContextTransaction giaoDich =
                    await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                DanhMuc dm;
                if (maDM.HasValue)
                {
                    DanhMuc? dmHienTai = await _context.DanhMucs.FindAsync(maDM.Value);
                    if (dmHienTai == null)
                    {
                        TempData["ErrorMessage"] = "Topic not found!";
                        return RedirectToAction(nameof(ManageTopics));
                    }

                    dm = dmHienTai;
                }
                else
                {
                    dm = new DanhMuc();
                }

                IQueryable<DanhMuc> dsChuDeKhac = _context.DanhMucs.AsNoTracking();
                if (maDM.HasValue)
                {
                    dsChuDeKhac = dsChuDeKhac.Where(item => item.MaDM != maDM.Value);
                }

                List<string> dsTenChuDe = await dsChuDeKhac.Select(item => item.TenDM).ToListAsync();
                foreach (string tenHienTai in dsTenChuDe)
                {
                    if (string.Equals(tenHienTai.Trim(), tenDaChuanHoa, StringComparison.OrdinalIgnoreCase))
                    {
                        TempData["ErrorMessage"] = "This topic name already exists!";
                        return RedirectToAction(nameof(ManageTopics));
                    }
                }

                dm.TenDM = tenDaChuanHoa;
                dm.MoTa = string.Empty;
                if (moTa != null)
                {
                    dm.MoTa = moTa.Trim();
                }
                if (!maDM.HasValue)
                {
                    dm.TrangThaiHienThi = true;
                    _context.DanhMucs.Add(dm);
                }

                await _context.SaveChangesAsync();
                await giaoDich.CommitAsync();
                if (maDM.HasValue)
                {
                    TempData["SuccessMessage"] = "Topic updated successfully!";
                }
                else
                {
                    TempData["SuccessMessage"] = "New topic added successfully!";
                }
            }
            catch (Exception loi) when (loi is DbUpdateException || loi is DbException)
            {
                TempData["ErrorMessage"] = "The topic could not be saved. Please try again.";
            }

            return RedirectToAction(nameof(ManageTopics));
        }

        private async Task<InstructorLessonDraft?> DocBanNhapCuaGiangVien(FileStream? tepBanNhap)
        {
            if (tepBanNhap == null || tepBanNhap.Length == 0
                || !QuyTacNhapLieu.ThuDocSoNguyenDuong(User.FindFirstValue(ClaimTypes.NameIdentifier), out int maTK))
            {
                return null;
            }

            InstructorLessonDraft? banNhap;
            try
            {
                banNhap = await JsonSerializer.DeserializeAsync<InstructorLessonDraft>(
                    tepBanNhap, cancellationToken: HttpContext.RequestAborted);
            }
            catch (JsonException)
            {
                return null;
            }
            if (banNhap == null || banNhap.MaTK != maTK)
            {
                return null;
            }

            return banNhap;
        }

        private static bool DungMocTranscript(List<CauChep> cacCau, IFormCollection form)
        {
            // Chỉ ghép nội dung đã sửa với đúng đoạn mà giảng viên vừa nghe thử.
            for (int i = 0; i < cacCau.Count; i++)
            {
                CauChep cau = cacCau[i];
                string tenTruong = $"cauNghe[{i}]";
                string thuTu = form[$"{tenTruong}.ThuTuCau"].ToString();
                string batDau = form[$"{tenTruong}.ThoiGianBatDau"].ToString();
                string ketThuc = form[$"{tenTruong}.ThoiGianKetThuc"].ToString();
                if (!QuyTacNhapLieu.ThuDocSoNguyenDuong(thuTu, out int soThuTu)
                    || soThuTu != cau.ThuTuCau
                    || !QuyTacNhapLieu.ThuDocSoGiay(batDau, out double giayBatDau)
                    || giayBatDau != cau.ThoiGianBatDau
                    || !QuyTacNhapLieu.ThuDocSoGiay(ketThuc, out double giayKetThuc)
                    || giayKetThuc != cau.ThoiGianKetThuc
                    || !QuyTacNhapLieu.KhoangThoiGianHopLe(giayBatDau, giayKetThuc))
                {
                    return false;
                }
            }

            return form.Keys.Count(ten => ten.StartsWith("cauNghe[", StringComparison.OrdinalIgnoreCase)) == cacCau.Count * 4;
        }

        private static bool CapNhatTranscript(List<CauChep> cacCau, IFormCollection form)
        {
            bool hopLe = true;
            // Dùng số thứ tự và mốc thời gian gốc từ SRT, chỉ nhận nội dung đã sửa.
            for (int i = 0; i < cacCau.Count; i++)
            {
                string tenTruong = $"cauNghe[{i}].NoiDungChuan";
                string noiDung = form[tenTruong].ToString().Trim();
                string noiDungChuan = KhoAmThanhBaiHoc.ThemDauChamCuoiCau(noiDung);
                if (form[tenTruong].Count != 1 || !NoiDungCauHopLe(noiDungChuan))
                {
                    hopLe = false;
                }
                else
                {
                    noiDung = noiDungChuan;
                }

                cacCau[i].NoiDungChuan = noiDung;
            }

            return hopLe;
        }

        private static bool NoiDungCauHopLe(string noiDung)
        {
            return QuyTacNhapLieu.DoDaiHopLe(noiDung, 1, KhoAmThanhBaiHoc.GioiHanTranscript)
                && QuyTacNhapLieu.LaVanBanHopLe(noiDung);
        }

        private static string? KiemTraNoiDungBaiHoc(string? tenBH, string? capDo)
        {
            if (!QuyTacNhapLieu.DoDaiHopLe(tenBH, 3, QuyTacNhapLieu.GioiHanTenBaiHoc)
                || !QuyTacNhapLieu.LaVanBanHopLe(tenBH!))
            {
                return "Enter a valid lesson title between 3 and 150 characters.";
            }

            if (!QuyTacNhapLieu.LaCapDo(capDo))
            {
                return "Select Beginner, Intermediate, or Advanced.";
            }

            return null;
        }
    }
}
