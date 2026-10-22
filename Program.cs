using DemoMVC.Data;
using Microsoft.EntityFrameworkCore;
using System.Linq;
var builder = WebApplication.CreateBuilder(args);



builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));


// Add services to the container.
builder.Services.AddControllersWithViews();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider
        .GetRequiredService<DemoMVC.Data.ApplicationDbContext>();

    if (!context.Faculties.Any())
    {
        context.Faculties.AddRange(
            new DemoMVC.Models.Faculty
            {
                FacultyName = "Công nghệ thông tin"
            },
            new DemoMVC.Models.Faculty
            {
                FacultyName = "Cơ điện"
            },
            new DemoMVC.Models.Faculty
            {
                FacultyName = "Mỏ"
            },
            new DemoMVC.Models.Faculty
            {
                FacultyName = "Môi trường"
            },
            new DemoMVC.Models.Faculty
            {
                FacultyName = "Kinh tế và Quản trị kinh doanh"
            },
            new DemoMVC.Models.Faculty
            {
                FacultyName = "Trắc địa - Bản đồ và Quản lý đất đai"
            }
        );

        context.SaveChanges();
    }
}


using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider
        .GetRequiredService<DemoMVC.Data.ApplicationDbContext>();

    if (!context.Faculties.Any())
    {
        context.Faculties.AddRange(
            new DemoMVC.Models.Faculty
            {
                FacultyName = "Khoa Công nghệ thông tin"
            },
            new DemoMVC.Models.Faculty
            {
                FacultyName = "Khoa Cơ điện"
            },
            new DemoMVC.Models.Faculty
            {
                FacultyName = "Khoa Mỏ"
            },
            new DemoMVC.Models.Faculty
            {
                FacultyName = "Khoa Trắc địa - Bản đồ và Quản lý đất đai"
            },
            new DemoMVC.Models.Faculty
            {
                FacultyName = "Khoa Môi trường"
            },
            new DemoMVC.Models.Faculty
            {
                FacultyName = "Khoa Kinh tế và Quản trị kinh doanh"
            }
        );

        context.SaveChanges();
    }
}


// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
