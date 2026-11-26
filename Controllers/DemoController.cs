using DemoMVC.Data;
using DemoMVC.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DemoMVC.Controllers
{
    [Authorize(Roles = "Admin")]
    public class DemoController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DemoController(ApplicationDbContext context)
        {
            _context = context;
        }
        public async Task<IActionResult> Index()
       
       
        {   
         var demos = await _context.Demos.ToListAsync();

         return View(demos);
        }




        [HttpGet]
         public IActionResult Create()
        {
          return View();
        }


        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Demo demo)
        {
              if (ModelState.IsValid)
       {
        _context.Demos.Add(demo);

        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
        }

          return View(demo);
        }
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
         var demo = await _context.Demos.FindAsync(id);

         if (demo == null)
        {
        return NotFound();
        }

         return View(demo);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Demo demo)
        {
         if (id != demo.Id)
        {
                  return NotFound();
        }

           if (ModelState.IsValid)
        {
         _context.Demos.Update(demo);

        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
        }

           return View(demo);
        }
        [HttpGet]
         public async Task<IActionResult> Delete(int id)
        {
             var demo = await _context.Demos.FindAsync(id);

            if (demo == null)
        {
        return NotFound();
        }

               return View(demo);
        }
        [HttpPost, ValidateAntiForgeryToken]
         public async Task<IActionResult> DeleteConfirmed(int id)
         {
              var demo = await _context.Demos.FindAsync(id);

             if (demo != null)
            {
             _context.Demos.Remove(demo);

                 await _context.SaveChangesAsync();
             }

             return RedirectToAction(nameof(Index));
        }






    }
}