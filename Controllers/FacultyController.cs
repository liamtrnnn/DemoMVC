using DemoMVC.Data;
using DemoMVC.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DemoMVC.Controllers;

[Authorize]
public class FacultyController : Controller
{
    private const int PageSize = 10;
    private readonly ApplicationDbContext _context;

    public FacultyController(ApplicationDbContext context) => _context = context;

    [Authorize(Roles = "Admin,QuanLyKhoa,QuanLySinhVien,NguoiDung")]
    public async Task<IActionResult> Index(string? search, int page = 1)
    {
        var query = _context.Faculties.Include(faculty => faculty.Students).AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(faculty => faculty.FacultyName.Contains(term));
        }

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);
        var model = new PagedResult<Faculty>
        {
            Items = await query.OrderBy(faculty => faculty.FacultyName)
                .Skip((page - 1) * PageSize).Take(PageSize).ToListAsync(),
            Page = page,
            PageSize = PageSize,
            TotalItems = total
        };
        ViewBag.Search = search;
        return View(model);
    }

    [Authorize(Roles = "Admin,QuanLyKhoa")]
    public IActionResult Create() => View(new FacultyFormViewModel());

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin,QuanLyKhoa")]
    public async Task<IActionResult> Create(FacultyFormViewModel input)
    {
        if (!ModelState.IsValid) return View(input);
        await ValidateUniqueNameAsync(input);
        if (!ModelState.IsValid) return View(input);
        _context.Faculties.Add(new Faculty
        {
            FacultyName = input.FacultyName.Trim(),
            Description = input.Description?.Trim()
        });
        await _context.SaveChangesAsync();
        TempData["Success"] = "Đã thêm khoa.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin,QuanLyKhoa")]
    public async Task<IActionResult> Edit(int id)
    {
        var faculty = await _context.Faculties.FindAsync(id);
        return faculty is null ? NotFound() : View(ToForm(faculty));
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin,QuanLyKhoa")]
    public async Task<IActionResult> Edit(int id, FacultyFormViewModel input)
    {
        if (id != input.FacultyId) return BadRequest();
        if (!ModelState.IsValid) return View(input);
        await ValidateUniqueNameAsync(input);
        if (!ModelState.IsValid) return View(input);
        var faculty = await _context.Faculties.FindAsync(id);
        if (faculty is null) return NotFound();
        faculty.FacultyName = input.FacultyName.Trim();
        faculty.Description = input.Description?.Trim();
        await _context.SaveChangesAsync();
        TempData["Success"] = "Đã cập nhật khoa.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin,QuanLyKhoa")]
    public async Task<IActionResult> Delete(int id)
    {
        var faculty = await _context.Faculties.Include(item => item.Students)
            .AsNoTracking().FirstOrDefaultAsync(item => item.FacultyId == id);
        return faculty is null ? NotFound() : View(faculty);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken, Authorize(Roles = "Admin,QuanLyKhoa")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var faculty = await _context.Faculties.Include(item => item.Students)
            .FirstOrDefaultAsync(item => item.FacultyId == id);
        if (faculty is null) return NotFound();
        if (faculty.Students.Count != 0)
        {
            TempData["Error"] = "Không thể xóa khoa đang có sinh viên. Hãy chuyển sinh viên sang khoa khác trước.";
            return RedirectToAction(nameof(Index));
        }

        _context.Faculties.Remove(faculty);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Đã xóa khoa.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet, Authorize(Roles = "Admin,QuanLyKhoa")]
    public IActionResult CreateModal() => PartialView("_FacultyForm", new FacultyFormViewModel());

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin,QuanLyKhoa")]
    public async Task<IActionResult> CreateAjax(FacultyFormViewModel input)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        await ValidateUniqueNameAsync(input);
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        _context.Faculties.Add(new Faculty { FacultyName = input.FacultyName.Trim(), Description = input.Description?.Trim() });
        await _context.SaveChangesAsync();
        return Json(new { success = true, message = "Đã thêm khoa.", redirectUrl = Url.Action(nameof(Index)) });
    }

    [HttpGet, Authorize(Roles = "Admin,QuanLyKhoa")]
    public async Task<IActionResult> EditModal(int id)
    {
        var faculty = await _context.Faculties.FindAsync(id);
        return faculty is null ? NotFound() : PartialView("_FacultyForm", ToForm(faculty));
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin,QuanLyKhoa")]
    public async Task<IActionResult> EditAjax(int id, FacultyFormViewModel input)
    {
        if (id != input.FacultyId) return BadRequest();
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        await ValidateUniqueNameAsync(input);
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        var faculty = await _context.Faculties.FindAsync(id);
        if (faculty is null) return NotFound();
        faculty.FacultyName = input.FacultyName.Trim();
        faculty.Description = input.Description?.Trim();
        await _context.SaveChangesAsync();
        return Json(new { success = true, message = "Đã cập nhật khoa.", redirectUrl = Url.Action(nameof(Index)) });
    }

    [HttpGet, Authorize(Roles = "Admin,QuanLyKhoa")]
    public async Task<IActionResult> DeleteModal(int id)
    {
        var faculty = await _context.Faculties.Include(item => item.Students)
            .AsNoTracking().FirstOrDefaultAsync(item => item.FacultyId == id);
        return faculty is null ? NotFound() : PartialView("_FacultyDelete", faculty);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin,QuanLyKhoa")]
    public async Task<IActionResult> DeleteAjax(int id)
    {
        var faculty = await _context.Faculties.Include(item => item.Students)
            .FirstOrDefaultAsync(item => item.FacultyId == id);
        if (faculty is null) return NotFound();
        if (faculty.Students.Count != 0)
            return Conflict(new { message = "Không thể xóa khoa đang có sinh viên." });
        _context.Faculties.Remove(faculty);
        await _context.SaveChangesAsync();
        return Json(new { success = true, message = "Đã xóa khoa.", redirectUrl = Url.Action(nameof(Index)) });
    }

    private async Task ValidateUniqueNameAsync(FacultyFormViewModel input)
    {
        var name = input.FacultyName.Trim();
        if (await _context.Faculties.AnyAsync(faculty =>
                faculty.FacultyName == name && faculty.FacultyId != input.FacultyId))
            ModelState.AddModelError(nameof(input.FacultyName), "Tên khoa đã tồn tại.");
    }

    private static FacultyFormViewModel ToForm(Faculty faculty) => new()
    {
        FacultyId = faculty.FacultyId,
        FacultyName = faculty.FacultyName,
        Description = faculty.Description
    };
}
