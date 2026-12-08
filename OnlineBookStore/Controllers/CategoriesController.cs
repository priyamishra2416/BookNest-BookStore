using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OnlineBookStore.Data;

namespace OnlineBookStore.Controllers
{
    public class CategoriesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CategoriesController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string? name)
        {
            var query = _context.Categories.AsNoTracking();

            if (!string.IsNullOrEmpty(name))
            {
                query = query.Where(c => c.Name == name);
            }

            return View(await query.OrderBy(c => c.Name).ToListAsync());
        }
    }
}
