using System.ComponentModel.DataAnnotations;

namespace OnlineFoodDeliveryApp.Models
{
    public class User
    {
        [Key]
        public int UserId { get; set; }

        [Required(ErrorMessage = "Name required")]
        [StringLength(50)]
        public string Name { get; set; }

        [Required(ErrorMessage = "Email required")]
        [EmailAddress(ErrorMessage = "Invalid email")]
        public string Email { get; set; }

        [Required]
        [DataType(DataType.Password)]
        [RegularExpression(
         @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&]).{8,}$",
         ErrorMessage = "Password must be 8+ chars, include uppercase, lowercase, number & special char")]
        public string Password { get; set; }

        [Required]
        [RegularExpression(@"^[0-9]{10}$",
            ErrorMessage = "Enter valid 10 digit phone")]
        public string Phone { get; set; }

        [StringLength(200)]
        public string Address { get; set; }

        public string ImagePath { get; set; }

        public int RoleId { get; set; }
        public bool IsActive { get; set; }
    }
}
