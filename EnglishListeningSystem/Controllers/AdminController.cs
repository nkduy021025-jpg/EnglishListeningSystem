using EnglishListeningSystem.Models;
using EnglishListeningSystem.Models.ViewModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System.Data;
using System.Data.Common;
using System.Security.Claims;

namespace EnglishListeningSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly LuuTruYeuCauGiangVien _luuTruYeuCau;

        public AdminController(ApplicationDbContext context, LuuTruYeuCauGiangVien luuTruYeuCau)
        {
            _context = context;
            _luuTruYeuCau = luuTruYeuCau;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string roleFilter = "All", string searchTerm = "")
        {
            roleFilter = roleFilter?.Trim() ?? "All";
            searchTerm = searchTerm?.Trim() ?? string.Empty;
            if (roleFilter.Length > 0 && !string.Equals(roleFilter, "All", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(roleFilter, "Student", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(roleFilter, "Instructor", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest("Select All, Student, or Instructor.");
            }
            if (searchTerm.Length > QuyTacNhapLieu.GioiHanTimKiem || !QuyTacNhapLieu.LaVanBanHopLe(searchTerm))
            {
                return BadRequest("Enter a valid search term of up to 150 characters.");
            }

            List<YeuCauGiangVien> dsChoDuyet = new List<YeuCauGiangVien>();
            try
            {
                dsChoDuyet = _luuTruYeuCau.LayDanhSach()
                    .OrderByDescending(yeuCau => yeuCau.NgayGui)
                    .ToList();
            }
            catch (IOException)
            {
                TempData["ErrorMessage"] = "We couldn't load the instructor requests. Please try again.";
            }

            ViewBag.DsChoDuyet = dsChoDuyet;
            ViewBag.SoLuongChoDuyet = dsChoDuyet.Count;

            // Thống kê toàn bộ tài khoản trước khi lọc danh sách hiển thị.
            IQueryable<TaiKhoan> dsTaiKhoan = _context.TaiKhoans.AsNoTracking()
                .Where(t => t.VaiTro.ToLower() != "admin");
            List<ThongKeNhomTaiKhoan> thongKeTaiKhoan = await dsTaiKhoan
                .GroupBy(t => new { VaiTro = t.VaiTro.ToLower(), t.TrangThaiTK })
                .Select(nhom => new ThongKeNhomTaiKhoan(nhom.Key.VaiTro, nhom.Key.TrangThaiTK, nhom.Count()))
                .ToListAsync();

            int tongTaiKhoan = 0;
            int tongHocVien = 0;
            int tongGiangVien = 0;
            int dangHoatDong = 0;

            foreach (ThongKeNhomTaiKhoan nhom in thongKeTaiKhoan)
            {
                tongTaiKhoan += nhom.SoLuong;
                if (nhom.VaiTro == "student")
                {
                    tongHocVien += nhom.SoLuong;
                }
                else if (nhom.VaiTro == "instructor")
                {
                    tongGiangVien += nhom.SoLuong;
                }

                if (nhom.TrangThaiTK)
                {
                    dangHoatDong += nhom.SoLuong;
                }
            }

            ViewBag.TongTaiKhoan = tongTaiKhoan;
            ViewBag.TongHocVien = tongHocVien;
            ViewBag.TongGiangVien = tongGiangVien;
            ViewBag.DangHoatDong = dangHoatDong;
            ViewBag.DangBiKhoa = tongTaiKhoan - dangHoatDong;

            if (string.Equals(roleFilter, "Student", StringComparison.OrdinalIgnoreCase))
            {
                roleFilter = "Student";
                dsTaiKhoan = dsTaiKhoan.Where(t => t.VaiTro.ToLower() == "student");
            }
            else if (string.Equals(roleFilter, "Instructor", StringComparison.OrdinalIgnoreCase))
            {
                roleFilter = "Instructor";
                dsTaiKhoan = dsTaiKhoan.Where(t => t.VaiTro.ToLower() == "instructor");
            }
            else
            {
                roleFilter = "All";
            }

            if (searchTerm.Length > 0)
            {
                string tuKhoa = searchTerm.ToLowerInvariant();
                dsTaiKhoan = dsTaiKhoan.Where(t => t.TenDangNhap.ToLower().Contains(tuKhoa)
                    || t.HoTen.ToLower().Contains(tuKhoa)
                    || (t.Email != null && t.Email.ToLower().Contains(tuKhoa)));
            }

            List<TaiKhoan> ketQuaTaiKhoan = await dsTaiKhoan.OrderBy(t => t.MaTK).ToListAsync();
            ViewBag.CurrentRole = roleFilter;
            ViewBag.SearchTerm = searchTerm;

            List<BaiHoc> dsBaiHoc = await _context.BaiHocs.AsNoTracking()
                .Include(b => b.MaDMNavigation)
                .Include(b => b.TienDoBaiHocs)
                .Include(b => b.CauCheps)
                    .ThenInclude(c => c.LamBais)
                .AsSplitQuery()
                .ToListAsync();

            List<ThongKeBaiHoc> dsThongKe = new List<ThongKeBaiHoc>();
            foreach (BaiHoc bh in dsBaiHoc)
            {
                // Mỗi bản ghi tiến độ là một học viên tham gia bài.
                int soHocVien = bh.TienDoBaiHocs.Count;
                long tongLuotLam = 0;
                foreach (CauChep cau in bh.CauCheps)
                {
                    tongLuotLam += cau.LamBais.Count;
                }

                ThongKeBaiHoc thongKe = new ThongKeBaiHoc(
                    bh.TenBH, bh.MaDMNavigation.TenDM, bh.CapDo, soHocVien, tongLuotLam);
                dsThongKe.Add(thongKe);
            }

            List<ThongKeBaiHoc> thongKeBaiHoc = dsThongKe
                .OrderByDescending(b => b.SoHocVien)
                .ThenByDescending(b => b.TongLuotLuyenNghe)
                .ThenBy(b => b.TenBaiHoc)
                .ToList();

            ViewBag.ThongKeBaiHoc = thongKeBaiHoc;
            ViewBag.TongBaiHoc = thongKeBaiHoc.Count;
            ViewBag.TongLuotThamGia = thongKeBaiHoc.Sum(b => (long)b.SoHocVien);

            return View(ketQuaTaiKhoan);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DuyetGiangVien(string id)
        {
            if (!ModelState.IsValid || !Guid.TryParseExact(id, "D", out Guid maYeuCau) || maYeuCau == Guid.Empty)
            {
                TempData["ErrorMessage"] = "Choose a valid instructor request.";
                return RedirectToAction(nameof(Index));
            }

            bool taiKhoanDaLuu = false;
            try
            {
                using FileStream khoa = await _luuTruYeuCau.KhoaGhiAsync();
                List<YeuCauGiangVien> dsYeuCau = _luuTruYeuCau.LayDanhSach();
                YeuCauGiangVien? yeuCau = dsYeuCau.Find(item => item.Id == id);
                if (yeuCau == null)
                {
                    TempData["ErrorMessage"] = "This pending instructor request could not be found.";
                    return RedirectToAction(nameof(Index));
                }

                if (!QuyTacNhapLieu.NgayGhiNhanHopLe(yeuCau.NgayGui, DateTime.Now)
                    || !QuyTacNhapLieu.DoDaiHopLe(yeuCau.HoTen, 2, 100)
                    || !QuyTacNhapLieu.KhopDinhDang(yeuCau.HoTen, QuyTacNhapLieu.MauHoTen)
                    || !QuyTacNhapLieu.DoDaiHopLe(yeuCau.TenDangNhap, 4, 50)
                    || !QuyTacNhapLieu.KhopDinhDang(yeuCau.TenDangNhap, QuyTacNhapLieu.MauTenDangNhap)
                    || !QuyTacNhapLieu.DoDaiHopLe(yeuCau.Email, 1, 150)
                    || !QuyTacNhapLieu.KhopDinhDang(yeuCau.Email, QuyTacNhapLieu.MauEmail)
                    || !QuyTacNhapLieu.DoDaiHopLe(yeuCau.MatKhauDaBam, 1, 255))
                {
                    TempData["ErrorMessage"] = "This instructor request contains invalid account details or an invalid submission date.";
                    return RedirectToAction(nameof(Index));
                }

                string tenSoSanh = yeuCau.TenDangNhap.ToLowerInvariant();
                string emailSoSanh = yeuCau.Email.ToLowerInvariant();
                TaiKhoan? tkDaCo = await _context.TaiKhoans.AsNoTracking().FirstOrDefaultAsync(tk =>
                    tk.TenDangNhap.ToLower() == tenSoSanh || (tk.Email != null && tk.Email.ToLower() == emailSoSanh));
                if (tkDaCo == null)
                {
                    TaiKhoan tkMoi = new TaiKhoan();
                    tkMoi.HoTen = yeuCau.HoTen;
                    tkMoi.TenDangNhap = yeuCau.TenDangNhap;
                    tkMoi.Email = yeuCau.Email;
                    tkMoi.MatKhau = yeuCau.MatKhauDaBam;
                    tkMoi.VaiTro = "Instructor";
                    tkMoi.TrangThaiTK = true;
                    tkMoi.DiemTichLuy = 0;
                    _context.TaiKhoans.Add(tkMoi);
                    await _context.SaveChangesAsync();
                }
                else if (tkDaCo.VaiTro != "Instructor" || !tkDaCo.TrangThaiTK
                    || tkDaCo.TenDangNhap != yeuCau.TenDangNhap || tkDaCo.Email != yeuCau.Email
                    || tkDaCo.MatKhau != yeuCau.MatKhauDaBam)
                {
                    TempData["ErrorMessage"] = "Another account already uses this username or email address.";
                    return RedirectToAction(nameof(Index));
                }

                // Nếu lần duyệt trước đã lưu tài khoản, chỉ cần dọn yêu cầu còn sót.
                taiKhoanDaLuu = true;
                _luuTruYeuCau.XoaYeuCau(id);
                TempData["SuccessMessage"] = "The instructor account has been approved and saved.";
            }
            catch (DbUpdateException)
            {
                TempData["ErrorMessage"] = "We couldn't save the instructor account. The request is still pending approval.";
            }
            catch (IOException)
            {
                if (taiKhoanDaLuu)
                {
                    TempData["ErrorMessage"] = "The account was saved, but the request is still pending. Please try approving it again.";
                }
                else
                {
                    TempData["ErrorMessage"] = "We couldn't load this instructor request. Please try again.";
                }
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HuyYeuCauGiangVien(string id)
        {
            if (!ModelState.IsValid || !Guid.TryParseExact(id, "D", out Guid maYeuCau) || maYeuCau == Guid.Empty)
            {
                TempData["ErrorMessage"] = "Choose a valid instructor request.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                using FileStream khoa = await _luuTruYeuCau.KhoaGhiAsync();
                bool daXoa = _luuTruYeuCau.XoaYeuCau(id);
                if (daXoa)
                {
                    TempData["SuccessMessage"] = "The instructor registration request has been rejected.";
                }
                else
                {
                    TempData["ErrorMessage"] = "This pending instructor request could not be found.";
                }
            }
            catch (IOException)
            {
                TempData["ErrorMessage"] = "We couldn't reject this instructor request. Please try again.";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> KhoaTaiKhoan(int id)
        {
            return CapNhatTrangThai(id, false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> MoKhoaTaiKhoan(int id)
        {
            return CapNhatTrangThai(id, true);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAccount(int maTK)
        {
            if (!ModelState.IsValid || maTK < 1)
            {
                TempData["ErrorMessage"] = "Choose a valid account.";
                return QuayLaiDanhSachTaiKhoan();
            }

            try
            {
                await using IDbContextTransaction giaoDich = await _context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);

                // Giữ khóa trên tài khoản để trạng thái không đổi trong lúc xóa.
                List<TaiKhoan> dsTaiKhoan = await _context.TaiKhoans.FromSql(
                    $"SELECT * FROM `TaiKhoan` WHERE `MaTK` = {maTK} FOR UPDATE").ToListAsync();
                TaiKhoan? tk = dsTaiKhoan.SingleOrDefault();
                if (tk == null)
                {
                    TempData["ErrorMessage"] = "Account not found!";
                    return QuayLaiDanhSachTaiKhoan();
                }

                string? maTaiKhoanHienTai = User.FindFirstValue(ClaimTypes.NameIdentifier);
                bool laTaiKhoanDangNhap = int.TryParse(maTaiKhoanHienTai, out int maAdmin) && tk.MaTK == maAdmin;
                if (string.Equals(tk.VaiTro, "Admin", StringComparison.OrdinalIgnoreCase) || laTaiKhoanDangNhap)
                {
                    TempData["ErrorMessage"] = "Cannot delete an Admin account!";
                    return QuayLaiDanhSachTaiKhoan();
                }
                else if (!LaVaiTroDuocQuanLy(tk.VaiTro))
                {
                    TempData["ErrorMessage"] = "Only Student and Instructor accounts can be deleted.";
                    return QuayLaiDanhSachTaiKhoan();
                }
                else if (tk.TrangThaiTK)
                {
                    TempData["ErrorMessage"] = "Only locked accounts can be deleted. Please lock this account first!";
                    return QuayLaiDanhSachTaiKhoan();
                }

                // Xóa dữ liệu học tập theo MaTK trước khi xóa tài khoản.
                List<LamBai> dsLuotLam = await _context.LamBais.Where(lan => lan.MaTK == maTK).ToListAsync();
                _context.LamBais.RemoveRange(dsLuotLam);

                List<TienDoBaiHoc> dsTienDo = await _context.TienDoBaiHocs.Where(tienDo => tienDo.MaTK == maTK).ToListAsync();
                _context.TienDoBaiHocs.RemoveRange(dsTienDo);

                List<DanhGia> dsDanhGia = await _context.DanhGias.Where(danhGia => danhGia.MaTK == maTK).ToListAsync();
                _context.DanhGias.RemoveRange(dsDanhGia);

                List<GhiChu> dsGhiChu = await _context.GhiChus.Where(ghiChu => ghiChu.MaTK == maTK).ToListAsync();
                _context.GhiChus.RemoveRange(dsGhiChu);

                List<LoTrinh> dsLoTrinh = await _context.LoTrinhs.Where(loTrinh => loTrinh.MaTK == maTK).ToListAsync();
                _context.LoTrinhs.RemoveRange(dsLoTrinh);

                List<TuVung> dsTuVung = await _context.TuVungs.Where(tuVung => tuVung.MaTK == maTK).ToListAsync();
                _context.TuVungs.RemoveRange(dsTuVung);

                // Bài học dùng chung được giữ lại theo quy tắc SET NULL của khóa ngoại.
                List<BaiHoc> dsBaiHoc = await _context.BaiHocs.Where(baiHoc => baiHoc.MaTK == maTK).ToListAsync();
                foreach (BaiHoc baiHoc in dsBaiHoc)
                {
                    baiHoc.MaTK = null;
                }

                _context.TaiKhoans.Remove(tk);
                await _context.SaveChangesAsync();
                await giaoDich.CommitAsync();

                if (string.Equals(tk.VaiTro, "Instructor", StringComparison.OrdinalIgnoreCase))
                {
                    TempData["SuccessMessage"] = "Instructor account has been permanently deleted!";
                }
                else
                {
                    TempData["SuccessMessage"] = "Student account has been permanently deleted!";
                }
            }
            catch (Exception loi) when (loi is DbUpdateException || loi is DbException)
            {
                TempData["ErrorMessage"] = "The account could not be deleted. Please try again.";
            }

            return QuayLaiDanhSachTaiKhoan();
        }

        private async Task<IActionResult> CapNhatTrangThai(int id, bool hoatDong)
        {
            if (!ModelState.IsValid || id < 1)
            {
                TempData["ErrorMessage"] = "Choose a valid account.";
                return QuayLaiDanhSachTaiKhoan();
            }

            // Chỉ cho phép khóa hoặc mở khóa học viên và giảng viên.
            TaiKhoan? taiKhoan = await _context.TaiKhoans.FindAsync(id);
            if (taiKhoan == null || !LaVaiTroDuocQuanLy(taiKhoan.VaiTro))
            {
                return NotFound();
            }

            taiKhoan.TrangThaiTK = hoatDong;
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return NotFound();
            }

            if (hoatDong)
            {
                TempData["SuccessMessage"] = "The account has been unlocked.";
            }
            else
            {
                TempData["SuccessMessage"] = "The account has been locked.";
            }

            return QuayLaiDanhSachTaiKhoan();
        }

        private static bool LaVaiTroDuocQuanLy(string vaiTro)
        {
            return string.Equals(vaiTro, "Student", StringComparison.OrdinalIgnoreCase)
                || string.Equals(vaiTro, "Instructor", StringComparison.OrdinalIgnoreCase);
        }

        private RedirectToActionResult QuayLaiDanhSachTaiKhoan()
        {
            return RedirectToAction(nameof(Index), new
            {
                roleFilter = Request.Query["roleFilter"].ToString(),
                searchTerm = Request.Query["searchTerm"].ToString()
            });
        }

        private sealed class ThongKeNhomTaiKhoan
        {
            public ThongKeNhomTaiKhoan(string vaiTro, bool trangThaiTK, int soLuong)
            {
                VaiTro = vaiTro;
                TrangThaiTK = trangThaiTK;
                SoLuong = soLuong;
            }

            public string VaiTro { get; }
            public bool TrangThaiTK { get; }
            public int SoLuong { get; }
        }
    }
}
