using DemoMVC.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DemoMVC.Data;

public static class DbInitializer
{
    private static readonly string[] Roles =
    [
        "Admin",
        "QuanLySinhVien",
        "QuanLyKhoa",
        "NguoiDung"
    ];

    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;
        var context = provider.GetRequiredService<ApplicationDbContext>();
        await context.Database.MigrateAsync();

        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in Roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(new IdentityRole(role));
                EnsureSucceeded(result, $"tạo role {role}");
            }
        }

        await SeedFacultiesAsync(context);
        await SeedStudentsAsync(context);
        await SeedAdministratorAsync(
            provider.GetRequiredService<UserManager<IdentityUser>>(),
            provider.GetRequiredService<IConfiguration>(),
            provider.GetRequiredService<IWebHostEnvironment>());
    }

    private static async Task SeedFacultiesAsync(ApplicationDbContext context)
    {
        if (await context.Faculties.AnyAsync())
        {
            return;
        }

        context.Faculties.AddRange(
            new Faculty { FacultyName = "Công nghệ thông tin", Description = "Khoa Công nghệ thông tin" },
            new Faculty { FacultyName = "Cơ điện", Description = "Khoa Cơ điện" },
            new Faculty { FacultyName = "Mỏ", Description = "Khoa Mỏ" },
            new Faculty { FacultyName = "Môi trường", Description = "Khoa Môi trường" },
            new Faculty { FacultyName = "Kinh tế và Quản trị kinh doanh", Description = "Khoa Kinh tế" });
        await context.SaveChangesAsync();
    }

    private static async Task SeedStudentsAsync(ApplicationDbContext context)
    {
        var faculties = await context.Faculties.OrderBy(faculty => faculty.FacultyId).ToListAsync();
        if (faculties.Count == 0)
        {
            return;
        }

        var existingCodes = await context.Students
            .Select(student => student.StudentCode)
            .ToHashSetAsync(StringComparer.OrdinalIgnoreCase);

        var existingSeedStudents = await context.Students
            .Where(student => student.StudentCode.StartsWith("202105") &&
                              student.StudentCode.Length == 10)
            .ToListAsync();
        foreach (var student in existingSeedStudents)
        {
            if (!int.TryParse(student.StudentCode[6..], out var number) || number is < 1 or > 100)
            {
                continue;
            }

            var index = number - 1;
            if (student.DateOfBirth == new DateTime(2000, 1, 1))
            {
                student.DateOfBirth = new DateTime(
                    1998 + ((number * 7) % 8),
                    1 + ((number * 5) % 12),
                    1 + ((number * 13) % 28));
            }

            student.Email = BuildSeedEmail(student.StudentCode);
        }

        if (existingSeedStudents.Count > 0)
        {
            await context.SaveChangesAsync();
        }

        var surnames = new[] { "Nguyễn", "Trần", "Lê", "Phạm", "Hoàng", "Huỳnh", "Vũ", "Đặng", "Bùi", "Đỗ" };
        var middleNames = new[] { "Anh", "Minh", "Thành", "Thu", "Hải", "Ngọc", "Hoàng", "Gia", "Quang", "Khánh" };
        var givenNames = new[] { "Nam", "Lan", "Hương", "Khang", "Hà", "Long", "Mai", "Dũng", "Vy", "Tuấn" };
        var addresses = new[] { "Hà Nội", "Hải Phòng", "Bắc Ninh", "Ninh Bình", "Thanh Hóa", "Nam Định", "Thái Nguyên", "Quảng Ninh", "Vĩnh Phúc", "Hưng Yên" };

        var additions = new List<Student>(100);
        for (var number = 1; number <= 100; number++)
        {
            var code = "202105" + number.ToString("D4");
            if (existingCodes.Contains(code))
            {
                continue;
            }

            var index = number - 1;
            additions.Add(new Student
            {
                StudentCode = code,
                FullName = $"{surnames[index % surnames.Length]} {middleNames[(index / surnames.Length) % middleNames.Length]} {givenNames[(index / (surnames.Length * middleNames.Length)) % givenNames.Length]}",
                FacultyId = faculties[index % faculties.Count].FacultyId,
                Address = addresses[index % addresses.Length],
                University = "Đại học Mỏ - Địa chất",
                DateOfBirth = new DateTime(
                    1998 + ((number * 7) % 8),
                    1 + ((number * 5) % 12),
                    1 + ((number * 13) % 28)),
                Email = BuildSeedEmail(code)
            });
        }

        if (additions.Count > 0)
        {
            context.Students.AddRange(additions);
            await context.SaveChangesAsync();
        }
    }

    private static string BuildSeedEmail(string studentCode)
    {
        return $"{studentCode.ToLowerInvariant()}@student.humg.edu.vn";
    }

    private static async Task SeedAdministratorAsync(
        UserManager<IdentityUser> userManager,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        var email = configuration["AdminAccount:Email"]
            ?? throw new InvalidOperationException("Chưa cấu hình AdminAccount:Email.");
        var password = configuration["AdminAccount:Password"]
            ?? throw new InvalidOperationException("Chưa cấu hình AdminAccount:Password.");
        if (!environment.IsDevelopment() &&
            string.Equals(password, "Admin@12345", StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Production phải đặt AdminAccount:Password khác mật khẩu mẫu Admin@12345.");
        }

        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new IdentityUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };
            EnsureSucceeded(await userManager.CreateAsync(user, password), "tạo tài khoản quản trị");
        }
        else if (!user.EmailConfirmed)
        {
            user.EmailConfirmed = true;
            EnsureSucceeded(await userManager.UpdateAsync(user), "xác thực tài khoản quản trị");
        }

        if (!await userManager.IsInRoleAsync(user, "Admin"))
        {
            EnsureSucceeded(await userManager.AddToRoleAsync(user, "Admin"), "gán role Admin");
        }
    }

    private static void EnsureSucceeded(IdentityResult result, string operation)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Không thể {operation}: {string.Join("; ", result.Errors.Select(error => error.Description))}");
        }
    }
}
