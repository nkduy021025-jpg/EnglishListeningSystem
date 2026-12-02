using System.Security.Claims;
using EnglishListeningSystem.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

namespace EnglishListeningSystem
{
    internal static class Program
    {
        public static void Main(string[] args)
        {
            WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
            builder.Services.AddControllersWithViews();
            builder.Services.AddDbContext<ApplicationDbContext>();
            builder.Services.AddSingleton<LuuTruYeuCauGiangVien>();
            builder.Services.AddSingleton<KhoAmThanhBaiHoc>();
            builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
                .AddCookie(CauHinhCookie);

            WebApplication app = builder.Build();
            app.Services.GetRequiredService<KhoAmThanhBaiHoc>();

            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseRouting();
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapStaticAssets();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            app.Run();
        }

        private static void CauHinhCookie(CookieAuthenticationOptions options)
        {
            options.LoginPath = "/Home/Index";
            options.AccessDeniedPath = "/Home/AccessDenied";
            options.Events.OnValidatePrincipal = KiemTraTrangThaiTaiKhoan;
        }

        // Kiểm tra cả phiên học viên hoặc giảng viên đã đăng nhập khi tài khoản bị khóa.
        private static async Task KiemTraTrangThaiTaiKhoan(CookieValidatePrincipalContext context)
        {
            ClaimsPrincipal? principal = context.Principal;
            if (principal == null)
            {
                return;
            }

            string? vaiTro = principal.FindFirstValue(ClaimTypes.Role);
            if (vaiTro == null)
            {
                return;
            }

            vaiTro = vaiTro.ToLowerInvariant();
            if (vaiTro != "student" && vaiTro != "instructor")
            {
                return;
            }

            ApplicationDbContext db = context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
            bool dangHoatDong = false;
            if (QuyTacNhapLieu.ThuDocSoNguyenDuong(principal.FindFirstValue(ClaimTypes.NameIdentifier), out int maTK))
            {
                dangHoatDong = await db.TaiKhoans.AnyAsync(t => t.MaTK == maTK && t.TrangThaiTK
                    && t.VaiTro.ToLower() == vaiTro, context.HttpContext.RequestAborted);
            }

            if (!dangHoatDong)
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(context.Scheme.Name);
            }
        }
    }
}
