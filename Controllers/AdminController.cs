using DemoMVC.Data;
using DemoMVC.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DemoMVC.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private const int PageSize = 10;
    private static readonly HashSet<string> SystemRoles =
        ["Admin", "QuanLySinhVien", "QuanLyKhoa", "NguoiDung"];
    private readonly UserManager<IdentityUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly ApplicationDbContext _context;

    public AdminController(
        UserManager<IdentityUser> userManager,
        RoleManager<IdentityRole> roleManager,
        ApplicationDbContext context)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _context = context;
    }

    public async Task<IActionResult> Users(string? search, int page = 1)
    {
        var usersQuery = _userManager.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            usersQuery = usersQuery.Where(user => user.Email != null && user.Email.Contains(term));
        }

        var total = await usersQuery.CountAsync();
        var pages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, pages);
        var users = await usersQuery.OrderBy(user => user.Email)
            .Skip((page - 1) * PageSize).Take(PageSize).ToListAsync();
        var rows = new List<AdminUserRow>();
        foreach (var user in users)
        {
            rows.Add(new AdminUserRow
            {
                Id = user.Id,
                Email = user.Email ?? user.UserName ?? string.Empty,
                EmailConfirmed = user.EmailConfirmed,
                Roles = string.Join(", ", await _userManager.GetRolesAsync(user))
            });
        }

        ViewBag.Search = search;
        return View(new PagedResult<AdminUserRow>
        {
            Items = rows,
            Page = page,
            PageSize = PageSize,
            TotalItems = total
        });
    }

    public async Task<IActionResult> UserRoles(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();
        return View(await ToUserRoleViewModel(user));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UserRoles(string id, string[]? selectedRoles)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();
        selectedRoles ??= [];
        var roleNames = await _roleManager.Roles.Select(role => role.Name!).ToListAsync();
        if (selectedRoles.Except(roleNames, StringComparer.OrdinalIgnoreCase).Any())
            return BadRequest("Có role được gửi lên không tồn tại.");

        var oldRoles = await _userManager.GetRolesAsync(user);
        if (oldRoles.Contains("Admin") && !selectedRoles.Contains("Admin", StringComparer.OrdinalIgnoreCase))
        {
            var adminCount = await _context.UserRoles
                .Where(userRole => _context.Roles.Any(role => role.Id == userRole.RoleId && role.Name == "Admin"))
                .CountAsync();
            if (adminCount <= 1)
            {
                TempData["Error"] = "Không thể gỡ role Admin cuối cùng.";
                return RedirectToAction(nameof(UserRoles), new { id });
            }
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();
        var removeResult = await _userManager.RemoveFromRolesAsync(user, oldRoles);
        if (!removeResult.Succeeded)
        {
            await transaction.RollbackAsync();
            return IdentityFailure(removeResult);
        }
        var addResult = await _userManager.AddToRolesAsync(user, selectedRoles.Distinct(StringComparer.OrdinalIgnoreCase));
        if (!addResult.Succeeded)
        {
            await transaction.RollbackAsync();
            return IdentityFailure(addResult);
        }
        await transaction.CommitAsync();
        TempData["Success"] = "Đã cập nhật quyền tài khoản.";
        return RedirectToAction(nameof(Users));
    }

    public async Task<IActionResult> Roles(string? search, int page = 1)
    {
        var query = _roleManager.Roles.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(role => role.Name != null && role.Name.Contains(term));
        }
        var total = await query.CountAsync();
        var pages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, pages);
        ViewBag.Search = search;
        return View(new PagedResult<IdentityRole>
        {
            Items = await query.OrderBy(role => role.Name).Skip((page - 1) * PageSize).Take(PageSize).ToListAsync(),
            Page = page,
            PageSize = PageSize,
            TotalItems = total
        });
    }

    public IActionResult CreateRole() => View(new RoleFormViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateRole(RoleFormViewModel input)
    {
        if (!ModelState.IsValid) return View(input);
        if (await _roleManager.RoleExistsAsync(input.Name.Trim()))
            ModelState.AddModelError(nameof(input.Name), "Tên role đã tồn tại.");
        if (!ModelState.IsValid) return View(input);
        var result = await _roleManager.CreateAsync(new IdentityRole(input.Name.Trim()));
        if (!result.Succeeded) return IdentityFailure(result, View(input));
        TempData["Success"] = "Đã tạo role.";
        return RedirectToAction(nameof(Roles));
    }

    public async Task<IActionResult> EditRole(string id)
    {
        var role = await _roleManager.FindByIdAsync(id);
        if (role is null) return NotFound();
        if (SystemRoles.Contains(role.Name ?? string.Empty))
        {
            TempData["Error"] = "Không thể đổi tên role hệ thống.";
            return RedirectToAction(nameof(Roles));
        }
        return View(new RoleFormViewModel { Id = role.Id, Name = role.Name ?? string.Empty });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditRole(string id, RoleFormViewModel input)
    {
        if (id != input.Id) return BadRequest();
        var role = await _roleManager.FindByIdAsync(id);
        if (role is null) return NotFound();
        if (SystemRoles.Contains(role.Name ?? string.Empty))
        {
            TempData["Error"] = "Không thể đổi tên role hệ thống.";
            return RedirectToAction(nameof(Roles));
        }
        if (!ModelState.IsValid) return View(input);
        var name = input.Name.Trim();
        if (await _roleManager.RoleExistsAsync(name) && !string.Equals(role.Name, name, StringComparison.OrdinalIgnoreCase))
            ModelState.AddModelError(nameof(input.Name), "Tên role đã tồn tại.");
        if (!ModelState.IsValid) return View(input);
        role.Name = name;
        var result = await _roleManager.UpdateAsync(role);
        if (!result.Succeeded) return IdentityFailure(result, View(input));
        TempData["Success"] = "Đã cập nhật role.";
        return RedirectToAction(nameof(Roles));
    }

    public async Task<IActionResult> DeleteRole(string id)
    {
        var role = await _roleManager.FindByIdAsync(id);
        return role is null ? NotFound() : View(role);
    }

    [HttpPost, ActionName("DeleteRole"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteRoleConfirmed(string id)
    {
        var role = await _roleManager.FindByIdAsync(id);
        if (role is null) return NotFound();
        if (SystemRoles.Contains(role.Name ?? string.Empty) || await _userManager.GetUsersInRoleAsync(role.Name ?? string.Empty) is { Count: > 0 })
        {
            TempData["Error"] = "Không thể xóa role hệ thống hoặc role đang được gán.";
            return RedirectToAction(nameof(Roles));
        }
        var result = await _roleManager.DeleteAsync(role);
        if (!result.Succeeded) return IdentityFailure(result);
        TempData["Success"] = "Đã xóa role.";
        return RedirectToAction(nameof(Roles));
    }

    private async Task<UserRoleViewModel> ToUserRoleViewModel(IdentityUser user) => new()
    {
        UserId = user.Id,
        Email = user.Email ?? user.UserName ?? string.Empty,
        Roles = await _userManager.GetRolesAsync(user),
        AllRoles = await _roleManager.Roles.OrderBy(role => role.Name).Select(role => role.Name!).ToListAsync()
    };

    private IActionResult IdentityFailure(IdentityResult result, IActionResult? invalidView = null)
    {
        var message = string.Join("; ", result.Errors.Select(error => error.Description));
        if (invalidView is not null)
        {
            ModelState.AddModelError(string.Empty, message);
            return invalidView;
        }
        return BadRequest(message);
    }
}
