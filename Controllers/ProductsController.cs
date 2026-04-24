using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using FashionShop.Models;

namespace FashionShop.Controllers
{
    public class ProductsController : Controller
    {
        private readonly FashionShopDbContext _context;
        private readonly IWebHostEnvironment _hostEnvironment; // Hỗ trợ upload file

        public ProductsController(FashionShopDbContext context, IWebHostEnvironment hostEnvironment)
        {
            _context = context;
            _hostEnvironment = hostEnvironment;
        }

        // 1. DANH SÁCH
        public async Task<IActionResult> Index()
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home");
            // Include Category để hiện tên danh mục
            var products = _context.Products.Include(p => p.Category);
            return View(await products.ToListAsync());
        }

        // 2. TẠO MỚI (Giao diện)
        public IActionResult Create()
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home");
            ViewData["CategoryId"] = new SelectList(_context.Categories, "Id", "Name");
            return View();
        }

        // 3. TẠO MỚI (Xử lý - ĐÃ SỬA LỖI "newCategory field is required")
        [HttpPost]
        [ValidateAntiForgeryToken]
        // 👇 Chú ý: Tôi đã thêm dấu ? vào sau string newCategory
        public async Task<IActionResult> Create(Product product, IFormFile? imageFile, string? newCategory, List<string>? sizeList)
        {
            // 1. Xử lý thêm danh mục nhanh
            if (!string.IsNullOrEmpty(newCategory))
            {
                var exist = _context.Categories.FirstOrDefault(c => c.Name == newCategory);
                if (exist != null) product.CategoryId = exist.Id;
                else
                {
                    var cat = new Category { Name = newCategory };
                    _context.Add(cat); await _context.SaveChangesAsync();
                    product.CategoryId = cat.Id;
                }
            }

            // 2. Xử lý upload ảnh
            if (imageFile != null)
            {
                string wwwRootPath = _hostEnvironment.WebRootPath;
                string fileName = Path.GetFileNameWithoutExtension(imageFile.FileName);
                string extension = Path.GetExtension(imageFile.FileName);
                product.Image = fileName + "_" + DateTime.Now.ToString("yymmssfff") + extension;
                string path = Path.Combine(wwwRootPath + "/images/", product.Image);
                using (var fileStream = new FileStream(path, FileMode.Create))
                {
                    await imageFile.CopyToAsync(fileStream);
                }
            }
            else
            {
                product.Image = "no-image.jpg";
            }

            // 3. 👉 BỎ QUA CÁC LỖI VALIDATION GÂY PHIỀN PHỨC
            ModelState.Remove("Image");
            ModelState.Remove("Category");
            ModelState.Remove("newCategory"); // Thêm dòng này để chắc chắn 100%

            if (sizeList != null && sizeList.Any())
            {
                product.Sizes = string.Join(",", sizeList.Where(s => !string.IsNullOrWhiteSpace(s)));
            }
            else
            {
                product.Sizes = null;
            }

            if (ModelState.IsValid)
            {
                _context.Add(product);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            // Nếu vẫn lỗi thì hiển thị lại form
            ViewData["CategoryId"] = new SelectList(_context.Categories, "Id", "Name", product.CategoryId);
            return View(product);
        }

        // 4. CHỈNH SỬA (Giao diện)
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var product = await _context.Products.FindAsync(id);
            if (product == null) return NotFound();
            ViewData["CategoryId"] = new SelectList(_context.Categories, "Id", "Name", product.CategoryId);
            return View(product);
        }

        // 5. CHỈNH SỬA (Xử lý - ĐÃ FIX LỖI VALIDATE)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Product product, IFormFile? imageFile, List<string>? sizeList)
        {
            if (id != product.Id) return NotFound();

            // QUAN TRỌNG: Lấy thông tin cũ từ Database (để giữ lại ảnh cũ nếu không up mới)
            var existingProduct = await _context.Products.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);

            if (imageFile != null)
            {
                // TRƯỜNG HỢP 1: CÓ CHỌN ẢNH MỚI
                string wwwRootPath = _hostEnvironment.WebRootPath;
                string fileName = Path.GetFileNameWithoutExtension(imageFile.FileName);
                string extension = Path.GetExtension(imageFile.FileName);
                product.Image = fileName + "_" + DateTime.Now.ToString("yymmssfff") + extension;

                string path = Path.Combine(wwwRootPath + "/images/", product.Image);
                using (var fileStream = new FileStream(path, FileMode.Create))
                {
                    await imageFile.CopyToAsync(fileStream);
                }
            }
            else
            {
                // TRƯỜNG HỢP 2: KHÔNG CHỌN ẢNH -> Giữ nguyên ảnh cũ
                if (existingProduct != null)
                {
                    product.Image = existingProduct.Image;
                }
            }

            // Xóa lỗi validate
            ModelState.Remove("Image");
            ModelState.Remove("Category"); // QUAN TRỌNG: Fix lỗi load lại trang

            if (sizeList != null && sizeList.Any())
            {
                product.Sizes = string.Join(",", sizeList.Where(s => !string.IsNullOrWhiteSpace(s)));
            }
            else
            {
                product.Sizes = null;
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(product);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ProductExists(product.Id)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }

            ViewData["CategoryId"] = new SelectList(_context.Categories, "Id", "Name", product.CategoryId);
            return View(product);
        }

        // 6. XÓA (Giao diện)
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var product = await _context.Products.Include(p => p.Category).FirstOrDefaultAsync(m => m.Id == id);
            return View(product);
        }

        // 7. XÓA (Xử lý)
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product != null)
            {
                // Xóa các chi tiết đơn hàng liên quan trước để tránh lỗi khóa ngoại
                var details = _context.OrderDetails.Where(d => d.ProductId == id).ToList();
                _context.OrderDetails.RemoveRange(details);

                _context.Products.Remove(product);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        // XEM CHI TIẾT
        public async Task<IActionResult> Details(int? id)
        {
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home");

            if (id == null) return NotFound();

            var product = await _context.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (product == null) return NotFound();

            return View(product);
        }

        private bool ProductExists(int id)
        {
            return _context.Products.Any(e => e.Id == id);
        }
    }
}