
using DemoMVC.Data;
using DemoMVC.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DemoMVC.Controllers
{
    public class StudentController : Controller
    {
        private readonly ApplicationDbContext _context;

        public StudentController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var students = await _context.Students
                .Include(s => s.Faculty)
                .ToListAsync();

            return View(students);
        }
        public async Task<IActionResult> List()
       {
         var students = await _context.Students
        .Include(s => s.Faculty)
        .ToListAsync();

                 return View(students);
        }   

        public IActionResult Create()
        {
            ViewBag.Faculties = _context.Faculties.ToList();
            return View();
        }
        //luu sinh vien vao database
        [HttpPost]
        public async Task<IActionResult> Create(Student student)
        {
           student.StudentCode = GenerateStudentCode();
            _context.Students.Add(student);
            await _context.SaveChangesAsync();
            return RedirectToAction("List");    

        } 
        
 // Hiển thị form sửa sinh viên
             public async Task<IActionResult> Edit(string id)
       {
    if (id == null)
        return NotFound();

    var student = await _context.Students.FindAsync(id);

    if (student == null)
        return NotFound();

    ViewBag.Faculties = _context.Faculties.ToList();

    return View(student);
}

// Lưu thông tin sau khi sửa
              [HttpPost]
               public async Task<IActionResult> Edit(string id, Student student)
{
    if (id != student.StudentCode)
        return NotFound();

    _context.Students.Update(student);
    await _context.SaveChangesAsync();

    return RedirectToAction("List");
}

public async Task<IActionResult> Delete(string id)
{
    if (id == null)
        return NotFound();

    var student = await _context.Students
        .Include(s => s.Faculty)
        .FirstOrDefaultAsync(s => s.StudentCode == id);

    if (student == null)
        return NotFound();

    return View(student);
}

[HttpPost, ActionName("Delete")]
public async Task<IActionResult> DeleteConfirmed(string id)
{
    var student = await _context.Students
        .FindAsync(id);

    if (student == null)
        return NotFound();

    _context.Students.Remove(student);
    await _context.SaveChangesAsync();

    return RedirectToAction("List");
}



       

private string GenerateStudentCode()
{
    string prefix = "202105";

    var existingCodes = _context.Students
        .Where(s => s.StudentCode.StartsWith(prefix))
        .Select(s => s.StudentCode)
        .ToList();

    int maxNumber = existingCodes
        .Where(code => code.Length == 10)
        .Select(code =>
            int.TryParse(code.Substring(6), out int number)
                ? number : 0)
        .DefaultIfEmpty(0)
        .Max();

    return prefix + (maxNumber + 1).ToString("D4");
}


    }
}
