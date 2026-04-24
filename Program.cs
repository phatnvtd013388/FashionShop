using FashionShop.Models;
using Microsoft.EntityFrameworkCore;

namespace FashionShop
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddControllersWithViews();

            // --- [QUAN TRỌNG] THÊM DÒNG NÀY ĐỂ SỬA LỖI ---
            builder.Services.AddHttpContextAccessor();
            // ---------------------------------------------

            builder.Services.AddSession(); // Đăng ký Session

            builder.Services.AddDbContext<FashionShopDbContext>(options =>
                options.UseSqlServer(builder.Configuration.GetConnectionString("MyConn")));

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseRouting();

            app.UseSession(); // Kích hoạt Session

            app.UseAuthorization();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            app.Run();
        }
    }
}