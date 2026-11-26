using System.ComponentModel.DataAnnotations;

namespace DemoMVC.Models
{
    public class Demo
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Họ tên không được để trống")]
        [StringLength(50, ErrorMessage = "Họ tên tối đa 50 ký tự")]
        public string HoTen { get; set; } = string.Empty;

        [Required(ErrorMessage = "Địa chỉ không được để trống")]
        public string Address { get; set; } = string.Empty;

        [Required(ErrorMessage = "Trường đại học không được để trống")]
        public string University { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email không được để trống")]

        [EmailAddress(ErrorMessage = "Email không đúng định dạng")]
        public string Email { get; set; } = string.Empty;
    }
}
