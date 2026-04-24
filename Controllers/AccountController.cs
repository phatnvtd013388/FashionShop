using Microsoft.AspNetCore.Mvc;
using FashionShop.Models;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using System.Net.Mail;
using System.Net;

namespace FashionShop.Controllers
{
    public class AccountController : Controller
    {
        private readonly FashionShopDbContext _context;
        private readonly IConfiguration _configuration;

        public AccountController(FashionShopDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        // --- 1. ĐĂNG KÝ (Register) ---
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Register(Customer customer)
        {
            if (ModelState.IsValid)
            {
                var check = _context.Customers.FirstOrDefault(s => s.Email == customer.Email);
                if (check == null)
                {
                    customer.Role = "Customer"; // Mặc định là khách hàng
                    _context.Customers.Add(customer);
                    _context.SaveChanges();
                    return RedirectToAction("Login");
                }
                else
                {
                    ViewBag.Error = "Email này đã tồn tại!";
                    return View();
                }
            }
            return View();
        }

        // --- 2. ĐĂNG NHẬP (Login - Có Ghi nhớ) ---
        [HttpGet]
        public IActionResult Login()
        {
            // TỰ ĐỘNG ĐĂNG NHẬP NẾU CÓ COOKIE
            if (Request.Cookies.ContainsKey("UserEmail"))
            {
                var savedEmail = Request.Cookies["UserEmail"];
                var user = _context.Customers.FirstOrDefault(u => u.Email == savedEmail);

                if (user != null)
                {
                    // Khôi phục Session
                    HttpContext.Session.SetString("Email", user.Email ?? "");
                    HttpContext.Session.SetString("Role", user.Role ?? "Customer");

                    // Điều hướng
                    if (user.Role == "Admin") return RedirectToAction("Index", "Products");
                    return RedirectToAction("Index", "Home");
                }
            }
            return View();
        }

        [HttpPost]
        public IActionResult Login(string email, string password, bool keepLoggedIn)
        {
            // Tìm tài khoản
            var user = _context.Customers.FirstOrDefault(s => s.Email == email && s.Password == password);

            if (user != null)
            {
                // 1. Lưu vào Session
                HttpContext.Session.SetString("Email", user.Email ?? "");
                HttpContext.Session.SetString("Role", user.Role ?? "Customer");

                // 2. Lưu Cookie nếu chọn Ghi nhớ
                if (keepLoggedIn)
                {
                    CookieOptions options = new CookieOptions();
                    options.Expires = DateTime.Now.AddDays(30);
                    Response.Cookies.Append("UserEmail", user.Email ?? "", options);
                }

                // 3. Điều hướng
                if (user.Role == "Admin")
                {
                    return RedirectToAction("Index", "Products");
                }
                return RedirectToAction("Index", "Home");
            }
            else
            {
                ViewBag.Error = "Sai tài khoản hoặc mật khẩu!";
                return View();
            }
        }

        // --- 3. ĐĂNG XUẤT (Logout) ---
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            Response.Cookies.Delete("UserEmail");
            return RedirectToAction("Login");
        }

        // --- 4. HỒ SƠ (Profile) ---
        public IActionResult Profile()
        {
            var email = HttpContext.Session.GetString("Email");
            if (email == null) return RedirectToAction("Login");
            var user = _context.Customers.FirstOrDefault(u => u.Email == email);
            return View(user);
        }

        // --- 5. QUÊN MẬT KHẨU ---
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        public IActionResult ForgotPassword(string email)
        {
            var user = _context.Customers.FirstOrDefault(c => c.Email == email);
            if (user == null)
            {
                ViewBag.Error = "Email không tồn tại trong hệ thống!";
                return View();
            }

            // 1. Tạo mã OTP ngẫu nhiên 6 số
            Random rnd = new Random();
            string otp = rnd.Next(100000, 999999).ToString();

            // 2. Lưu vào Session để kiểm tra sau này
            HttpContext.Session.SetString("ResetOTP", otp);
            HttpContext.Session.SetString("ResetEmail", email);

            // 3. GỬI MAIL THẬT QUA GMAIL
            try
            {
                var emailSettings = _configuration.GetSection("EmailSettings");
                string senderEmail = emailSettings["Email"];
                string senderPassword = emailSettings["Password"];

                var smtpClient = new SmtpClient("smtp.gmail.com")
                {
                    Port = 587,
                    Credentials = new NetworkCredential(senderEmail, senderPassword),
                    EnableSsl = true,
                };

                var mailMessage = new MailMessage
                {
                    From = new MailAddress(senderEmail, "Fashion Shop Support"),
                    Subject = "Ma OTP khoi phuc mat khau",
                    Body = $"Chào bạn,\n\nMã OTP của bạn là: {otp}\n\nVui lòng không chia sẻ mã này với bất kỳ ai.\n\nTrân trọng,\nFashion Shop Team",
                    IsBodyHtml = false,
                };
                mailMessage.To.Add(email);

                smtpClient.Send(mailMessage);
                TempData["Success"] = "Mã OTP đã được gửi đến Gmail của bạn thành công!";
            }
            catch (Exception ex)
            {
                // Nếu lỗi gửi mail (do chưa cấu hình đúng Pass App), vẫn hiện OTP để demo
                TempData["Success"] = $"Lỗi gửi mail: {ex.Message}. (Mã OTP của bạn là: {otp})";
            }

            return RedirectToAction("VerifyOTP");
        }

        // --- 5.1 XÁC MINH OTP ---
        public IActionResult VerifyOTP()
        {
            if (string.IsNullOrEmpty(HttpContext.Session.GetString("ResetEmail")))
                return RedirectToAction("ForgotPassword");
            return View();
        }

        [HttpPost]
        public IActionResult VerifyOTP(string otp)
        {
            var sessionOtp = HttpContext.Session.GetString("ResetOTP");
            if (sessionOtp == otp)
            {
                HttpContext.Session.SetString("OTPVerified", "true");
                return RedirectToAction("ResetPassword");
            }

            ViewBag.Error = "Mã OTP không chính xác!";
            return View();
        }

        // --- 5.2 ĐẶT LẠI MẬT KHẨU ---
        public IActionResult ResetPassword()
        {
            if (HttpContext.Session.GetString("OTPVerified") != "true")
            {
                return RedirectToAction("ForgotPassword");
            }
            return View();
        }

        [HttpPost]
        public IActionResult ResetPassword(string newPassword, string confirmPassword)
        {
            if (HttpContext.Session.GetString("OTPVerified") != "true")
                return RedirectToAction("ForgotPassword");

            string email = HttpContext.Session.GetString("ResetEmail");

            if (newPassword != confirmPassword)
            {
                ViewBag.Error = "Mật khẩu xác nhận không khớp!";
                return View();
            }

            var user = _context.Customers.FirstOrDefault(c => c.Email == email);
            if (user != null)
            {
                user.Password = newPassword;
                _context.Customers.Update(user);
                _context.SaveChanges();

                // Xóa Session
                HttpContext.Session.Remove("ResetOTP");
                HttpContext.Session.Remove("ResetEmail");
                HttpContext.Session.Remove("OTPVerified");

                TempData["Success"] = "Đổi mật khẩu thành công! Vui lòng đăng nhập lại.";
                return RedirectToAction("Login");
            }

            return RedirectToAction("ForgotPassword");
        }

        // --- 6. ĐƠN HÀNG CỦA TÔI (ĐÃ SỬA: Tìm thêm theo SĐT) ---
        public IActionResult MyOrders()
        {
            // 1. Kiểm tra đăng nhập
            var userEmail = HttpContext.Session.GetString("Email");
            if (string.IsNullOrEmpty(userEmail)) return RedirectToAction("Login");

            var user = _context.Customers.FirstOrDefault(c => c.Email == userEmail);
            if (user == null) return RedirectToAction("Login");

            // 2. Lấy danh sách đơn hàng
            // Logic mới: Lấy đơn của tôi (theo ID) HOẶC đơn có SĐT giống SĐT của tôi
            var orders = _context.Orders
                .Include(o => o.OrderDetails!)
                .ThenInclude(od => od.Product)
                .Where(o => o.CustomerId == user.Id
                            || (o.PhoneNumber == user.PhoneNumber && o.PhoneNumber != null))
                .OrderByDescending(o => o.OrderDate)
                .ToList();

            return View(orders);
        }
        
        [HttpPost]
        public IActionResult UpdateProfile(string fullName, string phoneNumber, string address, string newPassword)
        {
            var userEmail = HttpContext.Session.GetString("Email");
            if (userEmail == null) return RedirectToAction("Login");

            var user = _context.Customers.FirstOrDefault(c => c.Email == userEmail);
            if (user != null)
            {
                user.Fullname = fullName;
                user.PhoneNumber = phoneNumber;
                user.Address = address;

                if (!string.IsNullOrEmpty(newPassword))
                {
                    user.Password = newPassword;
                }

                _context.SaveChanges();
                TempData["Success"] = "Cập nhật hồ sơ thành công!";
            }
            return RedirectToAction("Profile");
        }
    }
}