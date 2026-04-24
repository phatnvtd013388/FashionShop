using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FashionShop.Models;
using System.Diagnostics;

namespace FashionShop.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly FashionShopDbContext _context;

        public HomeController(ILogger<HomeController> logger, FashionShopDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        // --- HÀM INDEX (TRANG CHỦ) ĐÃ SỬA LỖI ---
        public IActionResult Index(string sortOrder, string currentFilter, string searchString, int? pageNumber, int? categoryId)
        {
            // 1. Lưu trạng thái sắp xếp để dùng cho các lần chuyển trang sau
            ViewData["CurrentSort"] = sortOrder;
            ViewData["NameSortParm"] = String.IsNullOrEmpty(sortOrder) ? "name_desc" : "";
            ViewData["PriceSortParm"] = sortOrder == "Price" ? "price_desc" : "Price";

            // 2. Lưu lại Category đang chọn
            ViewData["CurrentCategory"] = categoryId;

            // 3. Xử lý tìm kiếm (Reset về trang 1 nếu có tìm kiếm mới)
            if (searchString != null)
            {
                pageNumber = 1;
            }
            else
            {
                searchString = currentFilter;
            }

            ViewData["CurrentFilter"] = searchString;

            // 4. Lấy dữ liệu sản phẩm từ Database
            var products = _context.Products.Include(p => p.Category).AsQueryable();

            // Lọc theo Danh mục (Nếu có chọn)
            if (categoryId.HasValue)
            {
                products = products.Where(p => p.CategoryId == categoryId);
            }

            // Lọc theo Tên (Tìm kiếm)
            if (!String.IsNullOrEmpty(searchString))
            {
                products = products.Where(p => p.Name.Contains(searchString));
            }

            // 5. Sắp xếp dữ liệu
            switch (sortOrder)
            {
                case "name_desc":
                    products = products.OrderByDescending(s => s.Name);
                    break;
                case "Price": // Giá thấp -> cao
                    products = products.OrderBy(s => s.Price);
                    break;
                case "price_desc": // Giá cao -> thấp
                    products = products.OrderByDescending(s => s.Price);
                    break;
                default: // Mặc định: Mới nhất lên đầu
                    products = products.OrderByDescending(s => s.Id);
                    break;
            }

            // 6. Phân trang (8 sản phẩm/trang)
            int pageSize = 8;
            return View(PaginatedList<Product>.Create(products.AsNoTracking(), pageNumber ?? 1, pageSize));
        }

        // Các trang phụ khác (Giữ nguyên)
        public IActionResult Privacy()
        {
            return View();
        }

        public IActionResult Contact()
        {
            return View();
        }

        public IActionResult Promotions()
        {
            // Lấy 4 sản phẩm ngẫu nhiên làm sản phẩm khuyến mãi
            var saleProducts = _context.Products.Include(p => p.Category).OrderBy(x => Guid.NewGuid()).Take(4).ToList();
            return View(saleProducts);
        }

        // Trang chi tiết sản phẩm
        public IActionResult Details(int? id)
        {
            if (id == null) return NotFound();
            var product = _context.Products.Include(p => p.Category).FirstOrDefault(m => m.Id == id);
            if (product == null) return NotFound();

            return View(product);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}