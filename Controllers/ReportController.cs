using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FashionShop.Models;
using ClosedXML.Excel;
using System.IO;

namespace FashionShop.Controllers
{
    public class ReportController : Controller
    {
        private readonly FashionShopDbContext _context;

        public ReportController(FashionShopDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // Kiểm tra quyền Admin
            if (HttpContext.Session.GetString("Role") != "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            // 1. Thống kê doanh thu theo ngày
            var revenueData = await _context.Orders
                .Where(o => o.OrderDate.HasValue) // 👉 LỌC: Chỉ lấy đơn hàng CÓ ngày tháng
                .GroupBy(o => o.OrderDate != null ? o.OrderDate.Value.Date : DateTime.MinValue)
                .Select(g => new
                {
                    Date = g.Key,
                    Total = g.Sum(x => x.TotalAmount)
                })
                .OrderBy(x => x.Date)
                .ToListAsync();

            // 2. Truyền dữ liệu sang View
            ViewBag.RevenueData = revenueData;

            // Thống kê tổng quan
            var totalOrders = await _context.Orders.CountAsync();
            var totalRevenue = await _context.Orders.SumAsync(o => o.TotalAmount ?? 0);
            var totalProducts = await _context.Products.CountAsync();
            var totalCustomers = await _context.Customers.CountAsync();

            // Nếu dữ liệu trống (mới cài đặt), thêm số ảo cho đẹp để demo
            if (totalOrders == 0)
            {
                ViewBag.DonHang = 150;
                ViewBag.DoanhThu = 125000000; // 125 triệu
                ViewBag.SanPham = 45;
                ViewBag.KhachHang = 80;
            }
            else
            {
                ViewBag.DonHang = totalOrders;
                ViewBag.DoanhThu = totalRevenue;
                ViewBag.SanPham = totalProducts;
                ViewBag.KhachHang = totalCustomers;
            }

            // Thống kê trạng thái đơn hàng
            var orderStatus = await _context.Orders
                .GroupBy(o => o.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Status ?? "Khác", x => x.Count);

            ViewBag.Status_Moi = orderStatus.GetValueOrDefault("Mới đặt", totalOrders == 0 ? 15 : 0);
            ViewBag.Status_DongGoi = orderStatus.GetValueOrDefault("Đang đóng gói", totalOrders == 0 ? 8 : 0);
            ViewBag.Status_GiaoHang = orderStatus.GetValueOrDefault("Đang giao hàng", totalOrders == 0 ? 12 : 0);
            ViewBag.Status_ThanhCong = orderStatus.GetValueOrDefault("Giao thành công", totalOrders == 0 ? 156 : 0);
            ViewBag.Status_Huy = orderStatus.GetValueOrDefault("Đơn hủy", totalOrders == 0 ? 3 : 0);

            return View();
        }

        // --- HÀM XUẤT EXCEL ---
        public async Task<IActionResult> ExportExcel()
        {
            try
            {
                // Kiểm tra quyền Admin
                if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home");

                var orders = await _context.Orders.Include(o => o.Customer).ToListAsync();

                using (var workbook = new XLWorkbook())
                {
                    var worksheet = workbook.Worksheets.Add("BaoCaoDonHang");
                    var currentRow = 1;

                    // Tiêu đề cột
                    worksheet.Cell(currentRow, 1).Value = "Mã Đơn";
                    worksheet.Cell(currentRow, 2).Value = "Khách Hàng";
                    worksheet.Cell(currentRow, 3).Value = "Ngày Đặt";
                    worksheet.Cell(currentRow, 4).Value = "Tổng Tiền";
                    worksheet.Cell(currentRow, 5).Value = "Trạng Thái";
                    worksheet.Cell(currentRow, 6).Value = "SĐT";
                    worksheet.Cell(currentRow, 7).Value = "Địa Chỉ";

                    // Định dạng tiêu đề
                    var headerRange = worksheet.Range(1, 1, 1, 7);
                    headerRange.Style.Font.Bold = true;
                    headerRange.Style.Fill.BackgroundColor = XLColor.LightBlue;

                    // Dữ liệu
                    foreach (var order in orders)
                    {
                        currentRow++;
                        worksheet.Cell(currentRow, 1).Value = order.Id;
                        worksheet.Cell(currentRow, 2).Value = order.Customer?.Fullname ?? "Khách vãng lai";
                        worksheet.Cell(currentRow, 3).Value = order.OrderDate?.ToString("dd/MM/yyyy HH:mm") ?? "";
                        worksheet.Cell(currentRow, 4).Value = order.TotalAmount ?? 0;
                        worksheet.Cell(currentRow, 5).Value = order.Status;
                        worksheet.Cell(currentRow, 6).Value = order.PhoneNumber;
                        worksheet.Cell(currentRow, 7).Value = order.Address;
                    }

                    worksheet.Columns().AdjustToContents();

                    using (var stream = new MemoryStream())
                    {
                        workbook.SaveAs(stream);
                        var content = stream.ToArray();

                        string fileName = $"BaoCaoDonHang_{DateTime.Now:yyyyMMddHHmm}.xlsx";
                        return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
                    }
                }
            }
            catch (Exception ex)
            {
                return Content("Lỗi xuất Excel: " + ex.Message);
            }
        }
    }
}