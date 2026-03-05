using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OnlineFoodDeliveryApp.Models
{
    public class Restaurant
    {
        [Key]
        public int RestaurantId { get; set; }

        [Required]
        [StringLength(100)]
        public string RestaurantName { get; set; }

        [Required]
        public string Location { get; set; }

        public string ImageUrl { get; set; }

        [Required]
        public string CuisineType { get; set; }

        public bool IsActive { get; set; }

        [ForeignKey("Owner")]
        public int OwnerId { get; set; }
        public User Owner { get; set; }
    }
}
