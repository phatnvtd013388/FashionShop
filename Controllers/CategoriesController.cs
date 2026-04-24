using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FashionShop.Models;

namespace FashionShop.Controllers
{
    public class CategoriesController : Controller
    {
        private readonly FashionShopDbContext _context;

        public CategoriesController(FashionShopDbContext context)
        {
            _context = context;
        }

        // 1. DANH SÁCH DANH MỤC
        public async Task<IActionResult> Index()
        {
            // Chỉ Admin mới được vào
            if (HttpContext.Session.GetString("Role") != "Admin") return RedirectToAction("Index", "Home");

            var categories = await _context.Categories.ToListAsync();
            return View(categories);
        }

        // 2. GIAO DIỆN TẠO MỚI (Thêm vào cho đủ bộ)
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Category category)
        {
            if (ModelState.IsValid)
            {
                _context.Add(category);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(category);
        }

        // 3. GIAO DIỆN EDIT (Thêm vào cho đủ bộ)
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var category = await _context.Categories.FindAsync(id);
            if (category == null) return NotFound();
            return View(category);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Category category)
        {
            if (id != category.Id) return NotFound();

            if (ModelState.IsValid)
            {
                _context.Update(category);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(category);
        }

        // 4. XÓA DANH MỤC (Giao diện xác nhận)
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var category = await _context.Categories.FindAsync(id);
            if (category == null) return NotFound();

            return View(category);
        }

        // 5. XỬ LÝ XÓA (Logic ĐÃ SỬA: Xóa luôn sản phẩm con)
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category == null) return RedirectToAction(nameof(Index));

            // 👇 ĐOẠN CODE MỚI: TÌM VÀ XÓA SẢN PHẨM CON TRƯỚC
            var products = _context.Products.Where(p => p.CategoryId == id).ToList();
            if (products.Any())
            {
                // Lệnh này xóa sạch các sản phẩm thuộc danh mục này
                _context.Products.RemoveRange(products);
            }

            // Sau khi dọn dẹp sản phẩm con thì xóa danh mục
            _context.Categories.Remove(category);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}