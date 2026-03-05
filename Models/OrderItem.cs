using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OnlineFoodDeliveryApp.Models
{
    public class OrderItem
    {
        [Key]
        public int OrderItemId { get; set; }

        [Required]
        public int OrderId { get; set; }
        public Order Order { get; set; }

        [Required]
        public int FoodId { get; set; }
        public Food Food { get; set; }

        [Range(1, 50)]
        public int Quantity { get; set; }

        [Range(1, 10000)]
        public decimal Price { get; set; }
    }
}
