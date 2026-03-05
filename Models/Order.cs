using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OnlineFoodDeliveryApp.Models
{
    public class Order
    {
        [Key]
        public int OrderId { get; set; }

        public int UserId { get; set; }
        public int RestaurantId { get; set; }

        public int AddressId { get; set; }   // ⭐ FK
        public string DeliveryAddress { get; set; }

        public decimal TotalAmount { get; set; }
        public string Status { get; set; }
        public DateTime OrderDate { get; set; }

        [ForeignKey("UserId")]
        public virtual User User { get; set; }

        [ForeignKey("RestaurantId")]
        public virtual Restaurant Restaurant { get; set; }

        [ForeignKey("AddressId")]
        public virtual UserAddress UserAddress { get; set; }
        // 🔥🔥 ADD THIS (IMPORTANT)
        public virtual ICollection<OrderItem> OrderItems { get; set; }

    }
}
