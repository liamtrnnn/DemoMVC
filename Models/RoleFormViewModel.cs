using System.ComponentModel.DataAnnotations;

namespace DemoMVC.Models;

public class RoleFormViewModel
{
    public string? Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên quyền.")]
    [StringLength(50)]
    [Display(Name = "Tên quyền")]
    public string Name { get; set; } = string.Empty;
}

public class UserRoleViewModel
{
    public string UserId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public IList<string> Roles { get; set; } = new List<string>();
    public IList<string> AllRoles { get; set; } = new List<string>();
}
