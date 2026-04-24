using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FashionShop.Models
{
    public class Order
    {
        [Key]
        public int Id { get; set; }

        public DateTime? OrderDate { get; set; }

        public decimal? TotalAmount { get; set; }

        public string? Status { get; set; } = "Pending";

        // Thông tin khách hàng (Cho phép null để không bị lỗi validate)
        public string? CustomerName { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Address { get; set; }

        public int? CustomerId { get; set; }
        [ForeignKey("CustomerId")]
        public virtual Customer? Customer { get; set; }

        // Giữ dòng này để không bị lỗi ở các file khác
        public virtual ICollection<OrderDetail>? OrderDetails { get; set; }
    }
}