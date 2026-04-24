using System.ComponentModel.DataAnnotations;

namespace FashionShop.Models
{
    public class CartItem
    {
        // Thay vì lưu rời rạc, ta lưu nguyên object Product để lấy được Ảnh, Tên, Giá, Danh mục...
        public Product? Product { get; set; }
        public int Quantity { get; set; }

        public string? Size { get; set; }

        // Tính tổng tiền tạm tính cho dòng này
        public decimal Total => (Product?.Price ?? 0) * Quantity;
    }
}