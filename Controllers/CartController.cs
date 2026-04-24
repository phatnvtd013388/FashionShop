using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FashionShop.Models;
using Microsoft.AspNetCore.Http;
using Newtonsoft.Json;

namespace FashionShop.Controllers
{
    public class CartController : Controller
    {
        private readonly FashionShopDbContext _context;
        private const string CART_KEY = "MY_CART";

        public CartController(FashionShopDbContext context)
        {
            _context = context;
        }

        // 1. GIỎ HÀNG
        public IActionResult Index()
        {
            if (HttpContext.Session.GetString("Role") == "Admin")
            {
                TempData["Warning"] = "Quản trị viên không thể sử dụng chức năng mua sắm!";
                return RedirectToAction("Index", "Home");
            }

            var cart = GetCartItems();
            decimal total = cart.Sum(x => x.Quantity * (x.Product?.Price ?? 0));
            decimal shippingFee = 30000;
            decimal discount = 0;

            var voucher = HttpContext.Session.GetString("VoucherCode");
            ViewBag.VoucherCode = voucher;

            if (voucher == "FREESHIP") shippingFee = 0;
            else if (voucher == "CHAO2025")
            {
                discount = total * 0.1m;
                if (discount > 50000) discount = 50000;
            }

            ViewBag.Total = total;
            ViewBag.ShippingFee = shippingFee;
            ViewBag.Discount = discount;
            ViewBag.FinalTotal = total + shippingFee - discount;

            return View(cart);
        }

        // 2. TRANG THANH TOÁN (CHECKOUT)
        public IActionResult Checkout()
        {
            if (HttpContext.Session.GetString("Role") == "Admin")
            {
                TempData["Warning"] = "Quản trị viên không thể sử dụng chức năng thanh toán!";
                return RedirectToAction("Index", "Home");
            }

            if (string.IsNullOrEmpty(HttpContext.Session.GetString("Email")))
            {
                TempData["Warning"] = "Vui lòng đăng nhập hoặc đăng ký để thanh toán!";
                return RedirectToAction("Login", "Account");
            }

            var cart = GetCartItems();
            if (cart.Count == 0) return RedirectToAction("Index");

            // --- 👇 LOGIC KIỂM TRA HỒ SƠ CÁ NHÂN ---
            var email = HttpContext.Session.GetString("Email");
            if (!string.IsNullOrEmpty(email)) // Nếu ĐÃ ĐĂNG NHẬP
            {
                var user = _context.Customers.FirstOrDefault(c => c.Email == email);
                if (user != null)
                {
                    // Kiểm tra xem có thiếu SĐT hoặc Địa chỉ không
                    if (string.IsNullOrEmpty(user.PhoneNumber) || string.IsNullOrEmpty(user.Address))
                    {
                        // Nếu thiếu -> Báo lỗi và Đẩy về trang Profile
                        TempData["Warning"] = "Bạn cần cập nhật Số điện thoại và Địa chỉ trước khi thanh toán!";
                        return RedirectToAction("Profile", "Account");
                    }

                    // Nếu đủ rồi -> Gửi thông tin sang View để tự động điền
                    ViewBag.UserInfo = user;
                }
            }
            // ----------------------------------------------

            decimal total = cart.Sum(x => x.Quantity * (x.Product?.Price ?? 0));
            decimal shippingFee = 30000;
            decimal discount = 0;

            var voucher = HttpContext.Session.GetString("VoucherCode");
            if (voucher == "FREESHIP") shippingFee = 0;
            else if (voucher == "CHAO2025")
            {
                discount = total * 0.1m;
                if (discount > 50000) discount = 50000;
            }

            ViewBag.Total = total;
            ViewBag.ShippingFee = shippingFee;
            ViewBag.Discount = discount;
            ViewBag.FinalTotal = total + shippingFee - discount;

            return View(cart);
        }

        // 3. XỬ LÝ ĐẶT HÀNG
        [HttpPost]
        public async Task<IActionResult> ProcessOrder(string fullName, string phoneNumber, string address, string paymentMethod)
        {
            if (string.IsNullOrEmpty(HttpContext.Session.GetString("Email")))
            {
                TempData["Warning"] = "Vui lòng đăng nhập hoặc đăng ký để thanh toán!";
                return RedirectToAction("Login", "Account");
            }

            var cart = GetCartItems();
            if (cart.Count == 0) return RedirectToAction("Index");

            // --- 👇 CHỐT CHẶN BẢO VỆ (VALIDATION) ---

            // 1. Kiểm tra rỗng
            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(phoneNumber) || string.IsNullOrWhiteSpace(address))
            {
                TempData["Error"] = "Vui lòng điền đầy đủ thông tin!";
                return RedirectToAction("Checkout");
            }

            // 2. Kiểm tra Số điện thoại
            if (phoneNumber.Length < 9 || !phoneNumber.All(char.IsDigit))
            {
                TempData["Error"] = "Số điện thoại không hợp lệ!";
                return RedirectToAction("Checkout");
            }

            // 3. Kiểm tra độ dài (Địa chỉ chỉ cần > 5 ký tự là OK)
            if (fullName.Length < 3 || address.Length < 5)
            {
                TempData["Error"] = "Tên hoặc Địa chỉ quá ngắn. Vui lòng nhập rõ hơn!";
                return RedirectToAction("Checkout");
            }
            // ----------------------------------------

            // 1. TÌM KHÁCH HÀNG
            int? customerId = null;
            var email = HttpContext.Session.GetString("Email");
            if (!string.IsNullOrEmpty(email))
            {
                var customer = await _context.Customers.FirstOrDefaultAsync(c => c.Email == email);
                if (customer != null) customerId = customer.Id;
            }

            // 2. TẠO ĐƠN HÀNG
            var order = new Order
            {
                CustomerName = fullName,
                PhoneNumber = phoneNumber,
                Address = address,
                CustomerId = customerId,
                Status = "Mới đặt",
                TotalAmount = 0,
                OrderDate = DateTime.Now
            };

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            // 3. LƯU CHI TIẾT
            decimal total = 0;
            foreach (var item in cart)
            {
                var detail = new OrderDetail
                {
                    OrderId = order.Id,
                    ProductId = item.Product?.Id ?? 0,
                    Quantity = item.Quantity,
                    Price = item.Product?.Price ?? 0
                };
                _context.OrderDetails.Add(detail);
                total += item.Quantity * (item.Product?.Price ?? 0);
            }

            decimal shippingFee = 30000;
            decimal discount = 0;
            var voucher = HttpContext.Session.GetString("VoucherCode");
            if (voucher == "FREESHIP") shippingFee = 0;
            else if (voucher == "CHAO2025")
            {
                discount = total * 0.1m;
                if (discount > 50000) discount = 50000;
            }

            // 4. CẬP NHẬT TỔNG TIỀN
            order.TotalAmount = total + shippingFee - discount;
            _context.Orders.Update(order);
            await _context.SaveChangesAsync();

            HttpContext.Session.Remove(CART_KEY);
            HttpContext.Session.Remove("VoucherCode");

            if (paymentMethod == "BANK")
            {
                return RedirectToAction("Payment", new { id = order.Id });
            }

            return RedirectToAction("CheckoutSuccess");
        }

        // 4. TRANG THANH TOÁN QR
        public async Task<IActionResult> Payment(int id)
        {
            var order = await _context.Orders.Include(o => o.Customer).FirstOrDefaultAsync(o => o.Id == id);
            if (order == null) return NotFound();

            return View(order);
        }

        // 5. KIỂM TRA TRẠNG THÁI THANH TOÁN (Dùng cho Polling)
        [HttpGet]
        public async Task<IActionResult> CheckPaymentStatus(int id)
        {
            var order = await _context.Orders.FindAsync(id);
            if (order == null) return NotFound();

            // Mô phỏng: Sau khi đơn hàng tạo được 20 giây, coi như đã thanh toán thành công
            // Trong thực tế, đây sẽ là logic kiểm tra webhook từ Ngân hàng/PayOS/SePay
            if (order.OrderDate == null) order.OrderDate = DateTime.Now; // Bảo vệ
            var timePassed = (DateTime.Now - order.OrderDate.Value).TotalSeconds;
            if (timePassed > 20 && order.Status == "Mới đặt")
            {
                order.Status = "Thanh toán thành công";
                _context.Orders.Update(order);
                await _context.SaveChangesAsync();
            }

            return Json(new { status = order.Status });
        }

        // 👇 4. TRANG THÔNG BÁO THÀNH CÔNG (Mới thêm để sửa lỗi 404)
        public IActionResult CheckoutSuccess()
        {
            return View();
        }

        [HttpPost]
        public IActionResult ApplyVoucher(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                HttpContext.Session.Remove("VoucherCode");
                return RedirectToAction(nameof(Index));
            }

            code = code.Trim().ToUpper();
            if (code == "FREESHIP" || code == "CHAO2025")
            {
                HttpContext.Session.SetString("VoucherCode", code);
                TempData["Success"] = $"Áp dụng mã {code} thành công!";
            }
            else
            {
                TempData["Error"] = "Mã giảm giá không hợp lệ hoặc đã hết hạn!";
            }
            return RedirectToAction(nameof(Index));
        }

        // --- CÁC HÀM PHỤ ---
        public IActionResult AddToCart(int id, int quantity = 1, string selectedSize = "Freesize")
        {
            if (HttpContext.Session.GetString("Role") == "Admin")
            {
                TempData["Warning"] = "Quản trị viên không thể mua hàng!";
                return RedirectToAction("Index", "Home");
            }

            if (string.IsNullOrEmpty(HttpContext.Session.GetString("Email")))
            {
                TempData["Warning"] = "Vui lòng đăng nhập hoặc đăng ký để mua hàng!";
                return RedirectToAction("Login", "Account");
            }

            var cart = GetCartItems();
            var item = cart.FirstOrDefault(x => x.Product?.Id == id && x.Size == selectedSize);
            if (item == null)
            {
                var p = _context.Products.Find(id);
                if (p != null) cart.Add(new CartItem { Product = p, Quantity = quantity, Size = selectedSize });
            }
            else item.Quantity += quantity;
            SaveCartSession(cart);
            return RedirectToAction(nameof(Index));
        }

        public IActionResult UpdateCart(int id, string size, int quantity)
        {
            var cart = GetCartItems();
            var item = cart.FirstOrDefault(x => x.Product?.Id == id && x.Size == size);
            if (item != null)
            {
                if (quantity > 0) item.Quantity = quantity;
                else cart.Remove(item);
                SaveCartSession(cart);
            }
            return RedirectToAction(nameof(Index));
        }

        public IActionResult Remove(int id, string size)
        {
            var cart = GetCartItems();
            var item = cart.FirstOrDefault(x => x.Product?.Id == id && x.Size == size);
            if (item != null) { cart.Remove(item); SaveCartSession(cart); }
            return RedirectToAction(nameof(Index));
        }

        private List<CartItem> GetCartItems()
        {
            var s = HttpContext.Session.GetString(CART_KEY);
            return s != null ? JsonConvert.DeserializeObject<List<CartItem>>(s) : new List<CartItem>();
        }
        private void SaveCartSession(List<CartItem> cart) => HttpContext.Session.SetString(CART_KEY, JsonConvert.SerializeObject(cart));
    }
}