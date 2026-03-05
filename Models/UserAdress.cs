using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OnlineFoodDeliveryApp.Models
{
    public class UserAddress
    {
        [Key]
        public int AddressId { get; set; }

        public int UserId { get; set; }

        [Required]
        [StringLength(200)]
        public string FullAddress { get; set; }

        [Required]
        public string City { get; set; }

        [Required]
        [RegularExpression(@"^[0-9]{6}$",
            ErrorMessage = "Enter valid pincode")]
        public string Pincode { get; set; }

        public string Landmark { get; set; }

        [Required]
        public string AddressType { get; set; }

        [ForeignKey("UserId")]
        public virtual User User { get; set; }
    }
}
