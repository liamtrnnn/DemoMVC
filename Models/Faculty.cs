using System.ComponentModel.DataAnnotations;

namespace DemoMVC.Models
{
    public class Faculty
    {
        [Key]
        public int FacultyId { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên khoa.")]
        [Display(Name = "Tên khoa")]
        public string FacultyName { get; set; } = string.Empty;

        [StringLength(500)]
        [Display(Name = "Mô tả")]
        public string? Description { get; set; }

        public ICollection<Student> Students { get; set; } = new List<Student>();
    }
}