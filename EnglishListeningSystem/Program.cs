using EnglishListeningSystem.Models;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<ApplicationDbContext>();
builder.Services.AddSingleton<LuuTruYeuCauGiangVien>();
builder.Services.AddSingleton<KhoAmThanhBaiHoc>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.LoginPath = "/Home/Index";
    options.AccessDeniedPath = "/Home/AccessDenied";
    options.Events.OnValidatePrincipal = async context =>
    {
        var principal = context.Principal;
        if (principal == null)
        {
            return;
        }

        string vaiTro = (principal.FindFirstValue(ClaimTypes.Role) ?? string.Empty).ToLowerInvariant();
        if (vaiTro != "student" && vaiTro != "instructor")
        {
            return;
        }

        // Kiểm tra trạng thái tài khoản cho cả phiên học viên và giảng viên đang đăng nhập.
        var db = context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
        var dangHoatDong = int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var maTK)
            && await db.TaiKhoans.AnyAsync(t => t.MaTK == maTK && t.TrangThaiTK
                && t.VaiTro.ToLower() == vaiTro, context.HttpContext.RequestAborted);

        if (!dangHoatDong)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(context.Scheme.Name);
        }
    };
});
var app = builder.Build();
app.Services.GetRequiredService<KhoAmThanhBaiHoc>();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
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
