using ClosedXML.Excel;
using DemoMVC.Data;
using DemoMVC.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DemoMVC.Controllers;

[Authorize(Roles = "Admin,QuanLySinhVien,QuanLyKhoa")]
public class ImportController : Controller
{
    private const long MaximumFileSize = 10 * 1024 * 1024;
    private readonly ApplicationDbContext _context;

    public ImportController(ApplicationDbContext context) => _context = context;

    [HttpGet]
    public IActionResult Index() => View();

    [HttpGet]
    public IActionResult DownloadTemplate()
    {
        using var workbook = new XLWorkbook();
        var faculties = workbook.Worksheets.Add("Khoa");
        faculties.Cell(1, 1).Value = "TenKhoa";
        faculties.Cell(1, 2).Value = "MoTa";
        faculties.Cell(2, 1).Value = "Công nghệ thông tin";
        faculties.Cell(2, 2).Value = "Khoa mẫu";
        var students = workbook.Worksheets.Add("SinhVien");
        students.Cell(1, 1).Value = "MaSinhVien";
        students.Cell(1, 2).Value = "HoTen";
        students.Cell(1, 3).Value = "Khoa";
        students.Cell(1, 4).Value = "DiaChi";
        students.Cell(1, 5).Value = "TruongDaiHoc";
        students.Cell(1, 6).Value = "NgaySinh";
        students.Cell(1, 7).Value = "Email";
        students.Cell(2, 1).Value = "2021050001";
        students.Cell(2, 2).Value = "Nguyễn Văn A";
        students.Cell(2, 3).Value = "Công nghệ thông tin";
        students.Cell(2, 4).Value = "Hà Nội";
        students.Cell(2, 5).Value = "Đại học Mỏ - Địa chất";
        students.Cell(2, 6).Value = new DateTime(2000, 1, 15);
        students.Cell(2, 7).Value = "2021050001@student.humg.edu.vn";
        students.Cell(2, 6).Style.DateFormat.Format = "dd/MM/yyyy";
        foreach (var sheet in workbook.Worksheets)
        {
            sheet.Row(1).Style.Font.Bold = true;
            sheet.Columns().AdjustToContents();
        }
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return File(stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "MauImportQuanLySinhVien.xlsx");
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(MaximumFileSize)]
    public async Task<IActionResult> Index(IFormFile? file, string mode)
    {
        if (file is null || file.Length == 0)
        {
            ModelState.AddModelError(nameof(file), "Vui lòng chọn tệp Excel.");
            return View();
        }
        if (file.Length > MaximumFileSize)
        {
            ModelState.AddModelError(nameof(file), "Tệp không được vượt quá 10 MB.");
            return View();
        }
        if (!string.Equals(Path.GetExtension(file.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(nameof(file), "Chỉ hỗ trợ tệp Excel .xlsx.");
            return View();
        }
        var replace = string.Equals(mode, "replace", StringComparison.OrdinalIgnoreCase);
        if (!replace && !string.Equals(mode, "append", StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(nameof(mode), "Chế độ nhập không hợp lệ.");
            return View();
        }

        List<ImportedFaculty> importedFaculties;
        List<ImportedStudent> importedStudents;
        try
        {
            await using var stream = file.OpenReadStream();
            using var workbook = new XLWorkbook(stream);
            importedFaculties = ReadFaculties(workbook);
            importedStudents = ReadStudents(workbook);
        }
        catch (ArgumentException)
        {
            ModelState.AddModelError(nameof(file), "Tệp Excel không đúng định dạng hoặc thiếu worksheet/header theo mẫu.");
            return View();
        }
        catch (IOException)
        {
            ModelState.AddModelError(nameof(file), "Không thể đọc tệp Excel đã chọn.");
            return View();
        }
        catch (InvalidDataException)
        {
            ModelState.AddModelError(nameof(file), "Tệp Excel bị hỏng hoặc không đọc được.");
            return View();
        }

        var hasFacultySheet = importedFaculties.Count > 0;
        var hasStudentSheet = importedStudents.Count > 0;
        var isAdmin = User.IsInRole("Admin");
        if (!isAdmin && replace)
        {
            ModelState.AddModelError(nameof(mode), "Chỉ Admin được sử dụng chế độ ghi đè toàn bộ dữ liệu.");
            return View();
        }
        if (!isAdmin && User.IsInRole("QuanLySinhVien") && hasFacultySheet)
        {
            ModelState.AddModelError(nameof(file), "Role QuanLySinhVien chỉ được nhập dữ liệu sinh viên.");
            return View();
        }
        if (!isAdmin && User.IsInRole("QuanLyKhoa") && hasStudentSheet)
        {
            ModelState.AddModelError(nameof(file), "Role QuanLyKhoa chỉ được nhập dữ liệu khoa.");
            return View();
        }
        if (!hasFacultySheet && !hasStudentSheet)
        {
            ModelState.AddModelError(nameof(file), "Tệp không có dữ liệu. Hãy tải mẫu Excel và điền dữ liệu.");
            return View();
        }
        if (replace && (!hasFacultySheet || !hasStudentSheet))
        {
            ModelState.AddModelError(nameof(mode), "Chế độ ghi đè yêu cầu dữ liệu ở cả hai sheet Khoa và SinhVien.");
            return View();
        }

        var errors = ValidateRows(importedFaculties, importedStudents);
        if (errors.Count != 0)
        {
            ViewBag.ImportErrors = errors;
            return View();
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();
        if (replace)
        {
            await _context.Students.ExecuteDeleteAsync();
            await _context.Faculties.ExecuteDeleteAsync();
        }

        var warnings = new List<string>();
        var facultiesByName = await _context.Faculties.ToDictionaryAsync(
            faculty => faculty.FacultyName, StringComparer.OrdinalIgnoreCase);
        foreach (var row in importedFaculties)
        {
            if (facultiesByName.ContainsKey(row.Name))
            {
                if (!replace) warnings.Add($"Bỏ qua khoa đã tồn tại: {row.Name}.");
                continue;
            }
            var faculty = new Faculty { FacultyName = row.Name, Description = row.Description };
            _context.Faculties.Add(faculty);
            facultiesByName.Add(row.Name, faculty);
        }
        var importedFacultyCount = _context.ChangeTracker.Entries<Faculty>()
            .Count(entry => entry.State == EntityState.Added);
        await _context.SaveChangesAsync();

        var codes = await _context.Students.Select(student => student.StudentCode).ToHashSetAsync();
        var nextCode = await NextStudentCodeSequenceAsync();
        foreach (var row in importedStudents)
        {
            var facultyName = row.FacultyName;
            if (!facultiesByName.TryGetValue(facultyName, out var faculty))
            {
                errors.Add($"SinhVien dòng {row.RowNumber}: khoa '{facultyName}' không có trong hệ thống hoặc sheet Khoa.");
                continue;
            }
            var code = row.Code;
            if (string.IsNullOrWhiteSpace(code))
            {
                do
                {
                    if (nextCode > 9999)
                    {
                        errors.Add($"SinhVien dòng {row.RowNumber}: đã hết dải mã tự sinh 202105xxxx.");
                        break;
                    }
                    code = "202105" + (nextCode++).ToString("D4");
                } while (codes.Contains(code));
            }
            if (string.IsNullOrWhiteSpace(code)) continue;
            if (!codes.Add(code))
            {
                if (!replace) warnings.Add($"Bỏ qua mã sinh viên đã tồn tại: {code}.");
                else errors.Add($"SinhVien dòng {row.RowNumber}: mã sinh viên {code} bị trùng.");
                continue;
            }
            _context.Students.Add(new Student
            {
                StudentCode = code,
                FullName = row.FullName,
                FacultyId = faculty.FacultyId,
                Address = row.Address,
                University = row.University,
                DateOfBirth = row.DateOfBirth,
                Email = row.Email
            });
        }

        if (errors.Count != 0)
        {
            await transaction.RollbackAsync();
            ViewBag.ImportErrors = errors;
            return View();
        }
        var importedStudentCount = _context.ChangeTracker.Entries<Student>()
            .Count(entry => entry.State == EntityState.Added);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Success"] = $"Đã nhập {importedFacultyCount} khoa và {importedStudentCount} sinh viên.";
        if (warnings.Count != 0)
            TempData["Warning"] = string.Join(" ", warnings.Take(15));
        return RedirectToAction(nameof(Index));
    }

    private static List<ImportedFaculty> ReadFaculties(XLWorkbook workbook)
    {
        if (!workbook.TryGetWorksheet("Khoa", out var sheet)) return [];
        var headers = ReadHeaders(sheet);
        var nameColumn = GetColumn(headers, "TenKhoa", "Ten khoa");
        var descriptionColumn = GetColumn(headers, "MoTa", "Mo ta", required: false);
        var result = new List<ImportedFaculty>();
        var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 1;
        for (var row = 2; row <= lastRow; row++)
        {
            var name = sheet.Cell(row, nameColumn).GetString().Trim();
            if (name.Length == 0) continue;
            result.Add(new ImportedFaculty(row, name,
                descriptionColumn == 0 ? string.Empty : sheet.Cell(row, descriptionColumn).GetString().Trim()));
        }
        return result;
    }

    private static List<ImportedStudent> ReadStudents(XLWorkbook workbook)
    {
        if (!workbook.TryGetWorksheet("SinhVien", out var sheet)) return [];
        var headers = ReadHeaders(sheet);
        var codeColumn = GetColumn(headers, "MaSinhVien", "Ma sinh vien", required: false);
        var nameColumn = GetColumn(headers, "HoTen", "Ho ten");
        var facultyColumn = GetColumn(headers, "Khoa");
        var addressColumn = GetColumn(headers, "DiaChi", "Dia chi", required: false);
        var universityColumn = GetColumn(headers, "TruongDaiHoc", "Truong dai hoc", required: false);
        var birthColumn = GetColumn(headers, "NgaySinh", "Ngay sinh");
        var emailColumn = GetColumn(headers, "Email");
        var result = new List<ImportedStudent>();
        var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 1;
        for (var row = 2; row <= lastRow; row++)
        {
            var name = sheet.Cell(row, nameColumn).GetString().Trim();
            var faculty = sheet.Cell(row, facultyColumn).GetString().Trim();
            if (name.Length == 0 && faculty.Length == 0) continue;
            var birthText = sheet.Cell(row, birthColumn).GetString().Trim();
            DateTime dateOfBirth = default;
            if (sheet.Cell(row, birthColumn).DataType == XLDataType.DateTime)
            {
                dateOfBirth = sheet.Cell(row, birthColumn).GetDateTime();
            }
            else
            {
                DateTime.TryParse(birthText, out dateOfBirth);
            }
            if (dateOfBirth == default && !string.IsNullOrWhiteSpace(birthText))
            {
                DateTime.TryParseExact(birthText, ["dd/MM/yyyy", "yyyy-MM-dd", "d/M/yyyy"],
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out dateOfBirth);
            }
            result.Add(new ImportedStudent(
                row,
                codeColumn == 0 ? string.Empty : sheet.Cell(row, codeColumn).GetString().Trim(),
                name,
                faculty,
                addressColumn == 0 ? string.Empty : sheet.Cell(row, addressColumn).GetString().Trim(),
                universityColumn == 0 ? string.Empty : sheet.Cell(row, universityColumn).GetString().Trim(),
                dateOfBirth,
                sheet.Cell(row, emailColumn).GetString().Trim()));
        }
        return result;
    }

    private static Dictionary<string, int> ReadHeaders(IXLWorksheet sheet)
    {
        if (sheet.LastRowUsed() is null)
            throw new ArgumentException($"Worksheet {sheet.Name} trống.");
        return sheet.Row(1).CellsUsed().ToDictionary(
            cell => Normalize(cell.GetString()), cell => cell.Address.ColumnNumber);
    }

    private static int GetColumn(Dictionary<string, int> headers, string first, string? second = null, bool required = true)
    {
        if (headers.TryGetValue(Normalize(first), out var column) ||
            (second is not null && headers.TryGetValue(Normalize(second), out column)))
            return column;
        if (!required) return 0;
        throw new ArgumentException($"Thiếu cột bắt buộc {first}.");
    }

    private static string Normalize(string value) =>
        string.Concat(value.Where(char.IsLetterOrDigit)).ToUpperInvariant();

    private static List<string> ValidateRows(
        List<ImportedFaculty> faculties,
        List<ImportedStudent> students)
    {
        var errors = new List<string>();
        var facultyNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var faculty in faculties)
        {
            if (faculty.Name.Length > 120)
                errors.Add($"Khoa dòng {faculty.RowNumber}: tên khoa vượt quá 120 ký tự.");
            if (faculty.Description.Length > 500)
                errors.Add($"Khoa dòng {faculty.RowNumber}: mô tả vượt quá 500 ký tự.");
            if (!facultyNames.Add(faculty.Name))
                errors.Add($"Khoa dòng {faculty.RowNumber}: tên khoa bị trùng trong tệp.");
        }
        var studentCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var student in students)
        {
            if (student.FullName.Length == 0 || student.FullName.Length > 120)
                errors.Add($"SinhVien dòng {student.RowNumber}: họ tên bắt buộc và tối đa 120 ký tự.");
            if (student.FacultyName.Length == 0)
                errors.Add($"SinhVien dòng {student.RowNumber}: thiếu tên khoa.");
            if (student.Code.Length != 0 && student.Code.Length > 10)
                errors.Add($"SinhVien dòng {student.RowNumber}: mã sinh viên tối đa 10 ký tự.");
            if (student.Code.Length != 0 && !studentCodes.Add(student.Code))
                errors.Add($"SinhVien dòng {student.RowNumber}: mã sinh viên {student.Code} bị trùng trong tệp.");
            if (student.Address.Length > 250 || student.University.Length > 150)
                errors.Add($"SinhVien dòng {student.RowNumber}: địa chỉ tối đa 250 và trường tối đa 150 ký tự.");
            if (student.DateOfBirth == default)
                errors.Add($"SinhVien dòng {student.RowNumber}: NgaySinh bắt buộc và phải có định dạng dd/MM/yyyy hoặc yyyy-MM-dd.");
            else if (student.DateOfBirth.Date > DateTime.Today)
                errors.Add($"SinhVien dòng {student.RowNumber}: NgaySinh không được là ngày trong tương lai.");
            if (student.Email.Length == 0)
                errors.Add($"SinhVien dòng {student.RowNumber}: Email bắt buộc.");
            else if (student.Email.Length > 150)
                errors.Add($"SinhVien dòng {student.RowNumber}: Email tối đa 150 ký tự.");
            else
            {
                try
                {
                    var mailAddress = new System.Net.Mail.MailAddress(student.Email);
                    if (!string.Equals(mailAddress.Address, student.Email, StringComparison.OrdinalIgnoreCase))
                        errors.Add($"SinhVien dòng {student.RowNumber}: Email không hợp lệ.");
                }
                catch (FormatException)
                {
                    errors.Add($"SinhVien dòng {student.RowNumber}: Email không hợp lệ.");
                }
            }
        }
        return errors;
    }

    private async Task<int> NextStudentCodeSequenceAsync()
    {
        const string prefix = "202105";
        var codes = await _context.Students
            .Where(student => student.StudentCode.StartsWith(prefix))
            .Select(student => student.StudentCode)
            .ToListAsync();
        return codes.Select(code => code.Length == 10 && int.TryParse(code[6..], out var value) ? value : 0)
            .DefaultIfEmpty().Max() + 1;
    }

    private sealed record ImportedFaculty(int RowNumber, string Name, string Description);
    private sealed record ImportedStudent(
        int RowNumber, string Code, string FullName, string FacultyName, string Address, string University,
        DateTime DateOfBirth, string Email);
}
