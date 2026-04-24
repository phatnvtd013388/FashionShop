using Microsoft.AspNetCore.Mvc;
using FashionShop.Models;
using Microsoft.EntityFrameworkCore;

namespace FashionShop.Controllers
{
    public class OrdersController : Controller
    {
        private readonly FashionShopDbContext _context;

        public OrdersController(FashionShopDbContext context)
        {
            _context = context;
        }

        // 1. DANH SÁCH ĐƠN HÀNG
        public IActionResult Index()
        {
            // Kiểm tra phải là Admin mới được xem
            if (HttpContext.Session.GetString("Role") != "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            // Lấy danh sách đơn hàng giảm dần theo ngày (Mới nhất lên đầu)
            var orders = _context.Orders.Include(o => o.Customer).OrderByDescending(o => o.OrderDate).ToList();
            return View(orders);
        }

        // 2. XEM CHI TIẾT ĐƠN HÀNG (Mua món gì)
        public IActionResult Details(int id)
        {
            if (HttpContext.Session.GetString("Role") != "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            var order = _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.OrderDetails!)
                .ThenInclude(od => od.Product) // Kèm theo thông tin sản phẩm
                .FirstOrDefault(m => m.Id == id);

            if (order == null) return NotFound();

            return View(order);
        }
        // CẬP NHẬT TRẠNG THÁI ĐƠN HÀNG
        [HttpPost]
        public IActionResult UpdateStatus(int id, string status)
        {
            var order = _context.Orders.FirstOrDefault(o => o.Id == id);
            if (order != null)
            {
                order.Status = status;
                _context.SaveChanges();
            }
            return RedirectToAction("Index");
        }
    }
}