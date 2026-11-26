using System.ComponentModel.DataAnnotations;

namespace DemoMVC.Models;

public class FacultyFormViewModel
{
    public int FacultyId { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên khoa.")]
    [StringLength(120, ErrorMessage = "Tên khoa không vượt quá 120 ký tự.")]
    [Display(Name = "Tên khoa")]
    public string FacultyName { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Mô tả")]
    public string? Description { get; set; }
}
