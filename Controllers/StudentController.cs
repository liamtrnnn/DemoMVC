using DemoMVC.Data;
using DemoMVC.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DemoMVC.Controllers;

[Authorize]
public class StudentController : Controller
{
    private const int PageSize = 10;
    private readonly ApplicationDbContext _context;

    public StudentController(ApplicationDbContext context) => _context = context;

    [Authorize(Roles = "Admin,QuanLySinhVien,QuanLyKhoa,NguoiDung")]
    public async Task<IActionResult> Index(string? search, int page = 1)
    {
        var query = _context.Students.Include(student => student.Faculty).AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(student =>
                student.StudentCode.Contains(term) ||
                student.FullName.Contains(term) ||
                    student.Email.Contains(term) ||
                student.Faculty!.FacultyName.Contains(term));
        }

        var count = await query.CountAsync();
        var pages = Math.Max(1, (int)Math.Ceiling(count / (double)PageSize));
        page = Math.Clamp(page, 1, pages);
        var model = new PagedResult<Student>
        {
            Items = await query.OrderBy(student => student.StudentCode)
                .Skip((page - 1) * PageSize).Take(PageSize).ToListAsync(),
            Page = page,
            PageSize = PageSize,
            TotalItems = count
        };
        ViewBag.Search = search;
        return View(model);
    }

    public IActionResult List(string? searchString, int page = 1) =>
        RedirectToAction(nameof(Index), new { search = searchString, page });

    [Authorize(Roles = "Admin,QuanLySinhVien")]
    public async Task<IActionResult> Create()
    {
        await LoadFacultiesAsync();
        return View(new StudentFormViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin,QuanLySinhVien")]
    public async Task<IActionResult> Create(StudentFormViewModel input)
    {
        await ValidateFacultyAsync(input.FacultyId);
        if (!ModelState.IsValid)
        {
            await LoadFacultiesAsync();
            return View(input);
        }

        var student = new Student
        {
            StudentCode = await GenerateStudentCodeAsync(),
            FullName = input.FullName.Trim(),
            FacultyId = input.FacultyId,
            Address = input.Address.Trim(),
            University = input.University.Trim(),
            DateOfBirth = input.DateOfBirth,
            Email = input.Email.Trim().ToLowerInvariant()
        };
        _context.Students.Add(student);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Đã thêm sinh viên {student.StudentCode}.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin,QuanLySinhVien")]
    public async Task<IActionResult> Edit(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return BadRequest();
        var student = await _context.Students.FindAsync(id);
        if (student is null) return NotFound();
        await LoadFacultiesAsync();
        return View(ToForm(student));
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin,QuanLySinhVien")]
    public async Task<IActionResult> Edit(string id, StudentFormViewModel input)
    {
        if (id != input.StudentCode) return BadRequest();
        await ValidateFacultyAsync(input.FacultyId);
        if (!ModelState.IsValid)
        {
            await LoadFacultiesAsync();
            return View(input);
        }

        var student = await _context.Students.FindAsync(id);
        if (student is null) return NotFound();
        student.FullName = input.FullName.Trim();
        student.FacultyId = input.FacultyId;
        student.Address = input.Address.Trim();
        student.University = input.University.Trim();
        student.DateOfBirth = input.DateOfBirth;
        student.Email = input.Email.Trim().ToLowerInvariant();
        await _context.SaveChangesAsync();
        TempData["Success"] = "Đã cập nhật thông tin sinh viên.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin,QuanLySinhVien")]
    public async Task<IActionResult> Delete(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return BadRequest();
        var student = await _context.Students.Include(item => item.Faculty)
            .AsNoTracking().FirstOrDefaultAsync(item => item.StudentCode == id);
        return student is null ? NotFound() : View(student);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken, Authorize(Roles = "Admin,QuanLySinhVien")]
    public async Task<IActionResult> DeleteConfirmed(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return BadRequest();
        var student = await _context.Students.FindAsync(id);
        if (student is null) return NotFound();
        _context.Students.Remove(student);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Đã xóa sinh viên.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet, Authorize(Roles = "Admin,QuanLySinhVien")]
    public async Task<IActionResult> CreateModal()
    {
        await LoadFacultiesAsync();
        return PartialView("_StudentForm", new StudentFormViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin,QuanLySinhVien")]
    public async Task<IActionResult> CreateAjax(StudentFormViewModel input)
    {
        await ValidateFacultyAsync(input.FacultyId);
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        var student = new Student
        {
            StudentCode = await GenerateStudentCodeAsync(),
            FullName = input.FullName.Trim(),
            FacultyId = input.FacultyId,
            Address = input.Address.Trim(),
            University = input.University.Trim(),
            DateOfBirth = input.DateOfBirth,
            Email = input.Email.Trim().ToLowerInvariant()
        };
        _context.Students.Add(student);
        await _context.SaveChangesAsync();
        return Json(new { success = true, message = "Đã thêm sinh viên.", redirectUrl = Url.Action(nameof(Index)) });
    }

    [HttpGet, Authorize(Roles = "Admin,QuanLySinhVien")]
    public async Task<IActionResult> EditModal(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return BadRequest();
        var student = await _context.Students.FindAsync(id);
        if (student is null) return NotFound();
        await LoadFacultiesAsync();
        return PartialView("_StudentForm", ToForm(student));
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin,QuanLySinhVien")]
    public async Task<IActionResult> EditAjax(string id, StudentFormViewModel input)
    {
        if (id != input.StudentCode) return BadRequest();
        if (string.IsNullOrWhiteSpace(id)) return BadRequest();
        await ValidateFacultyAsync(input.FacultyId);
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        var student = await _context.Students.FindAsync(id);
        if (student is null) return NotFound();
        student.FullName = input.FullName.Trim();
        student.FacultyId = input.FacultyId;
        student.Address = input.Address.Trim();
        student.University = input.University.Trim();
        student.DateOfBirth = input.DateOfBirth;
        student.Email = input.Email.Trim().ToLowerInvariant();
        await _context.SaveChangesAsync();
        return Json(new { success = true, message = "Đã cập nhật sinh viên.", redirectUrl = Url.Action(nameof(Index)) });
    }

    [HttpGet, Authorize(Roles = "Admin,QuanLySinhVien")]
    public async Task<IActionResult> DeleteModal(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return BadRequest();
        var student = await _context.Students.Include(item => item.Faculty)
            .AsNoTracking().FirstOrDefaultAsync(item => item.StudentCode == id);
        return student is null ? NotFound() : PartialView("_StudentDelete", student);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin,QuanLySinhVien")]
    public async Task<IActionResult> DeleteAjax(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return BadRequest();
        var student = await _context.Students.FindAsync(id);
        if (student is null) return NotFound();
        _context.Students.Remove(student);
        await _context.SaveChangesAsync();
        return Json(new { success = true, message = "Đã xóa sinh viên.", redirectUrl = Url.Action(nameof(Index)) });
    }

    private async Task LoadFacultiesAsync() =>
        ViewBag.Faculties = await _context.Faculties.AsNoTracking().OrderBy(item => item.FacultyName).ToListAsync();

    private async Task ValidateFacultyAsync(int facultyId)
    {
        if (!await _context.Faculties.AnyAsync(faculty => faculty.FacultyId == facultyId))
            ModelState.AddModelError(nameof(StudentFormViewModel.FacultyId), "Khoa được chọn không tồn tại.");
    }

    private async Task<string> GenerateStudentCodeAsync()
    {
        const string prefix = "202105";
        var codes = await _context.Students.Where(student => student.StudentCode.StartsWith(prefix))
            .Select(student => student.StudentCode).ToListAsync();
        var max = codes.Select(code => code.Length == 10 && int.TryParse(code[6..], out var value) ? value : 0)
            .DefaultIfEmpty().Max();
        if (max >= 9999) throw new InvalidOperationException("Đã hết dải mã sinh viên 202105xxxx.");
        return prefix + (max + 1).ToString("D4");
    }

    private static StudentFormViewModel ToForm(Student student) => new()
    {
        StudentCode = student.StudentCode,
        FullName = student.FullName,
        FacultyId = student.FacultyId,
        Address = student.Address,
        University = student.University,
        DateOfBirth = student.DateOfBirth,
        Email = student.Email
    };
}
