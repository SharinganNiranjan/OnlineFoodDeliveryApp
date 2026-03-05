using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OnlineFoodDeliveryApp.Models
{
    public class Food
    {
        [Key]
        public int FoodId { get; set; }

        [Required]
        [StringLength(100)]
        public string FoodName { get; set; }

        [Required]
        [StringLength(300)]
        public string Description { get; set; }

        [Required]
        [Range(1, 10000, ErrorMessage = "Price must be >0")]
        public decimal Price { get; set; }

        public bool IsVeg { get; set; }

        public string ImageUrl { get; set; }

        public bool IsAvailable { get; set; }

        [Required]
        public int CategoryId { get; set; }
        public FoodCategory Category { get; set; }

        [Required]
        public int RestaurantId { get; set; }
        public virtual Restaurant Restaurant { get; set; }
    }
}
