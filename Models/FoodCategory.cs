using System.ComponentModel.DataAnnotations;

namespace OnlineFoodDeliveryApp.Models
{
    public class FoodCategory
    {
        [Key]
        public int CategoryId { get; set; }

        [Required]
        [StringLength(50)]
        public string CategoryName { get; set; }
    }
}
