
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OnlineBookStore.Data;
using OnlineBookStore.Models;

namespace OnlineBookStore.Controllers
{
    public class BooksController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public BooksController(
            ApplicationDbContext context,
            IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        private bool IsAdmin()
        {
            return User.Identity?.IsAuthenticated == true
                && User.IsInRole("Admin");
        }

        // BOOK LIST + SEARCH + CATEGORY FILTER
        [HttpGet]
        public async Task<IActionResult> Index(
            string? category,
            string? search)
        {
            IQueryable<Book> books =
                _context.Books.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(category))
            {
                category = category.Trim();

                books = books.Where(b =>
                    b.Category != null &&
                    b.Category.ToLower() == category.ToLower());
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();
                string searchText = search.ToLower();

                books = books.Where(b =>
                    (b.Title != null &&
                     b.Title.ToLower().Contains(searchText)) ||
                    (b.Author != null &&
                     b.Author.ToLower().Contains(searchText)) ||
                    (b.Category != null &&
                     b.Category.ToLower().Contains(searchText)));
            }

            ViewBag.Category = category;
            ViewBag.Search = search;

            return View(await books
                .OrderByDescending(b => b.Id)
                .ToListAsync());
        }

        // BOOK DETAILS
        [HttpGet]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var book = await _context.Books
                .AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == id);

            if (book == null)
                return NotFound();

            return View(book);
        }

        // CREATE - GET
        [HttpGet]
        public IActionResult Create()
        {
            if (!IsAdmin())
                return Forbid();

            return View();
        }

        // CREATE - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Book book)
        {
            if (!IsAdmin())
                return Forbid();

            if (!ModelState.IsValid)
                return View(book);

            if (book.ImageFile != null &&
                book.ImageFile.Length > 0)
            {
                try
                {
                    book.Image = await SaveImage(book.ImageFile);
                }
                catch (InvalidOperationException ex)
                {
                    ModelState.AddModelError(
                        nameof(book.ImageFile), ex.Message);
                    return View(book);
                }
            }

            _context.Books.Add(book);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Book added successfully!";

            return RedirectToAction(nameof(Index));
        }

        // EDIT - GET
        [HttpGet]
        public async Task<IActionResult> Edit(int? id)
        {
            if (!IsAdmin())
                return Forbid();

            if (id == null)
                return NotFound();

            var book = await _context.Books.FindAsync(id);

            if (book == null)
                return NotFound();

            return View(book);
        }

        // EDIT - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Book book)
        {
            if (!IsAdmin())
                return Forbid();

            if (id != book.Id)
                return NotFound();

            if (!ModelState.IsValid)
                return View(book);

            var existingBook = await _context.Books
                .FirstOrDefaultAsync(b => b.Id == id);

            if (existingBook == null)
                return NotFound();

            existingBook.Title = book.Title;
            existingBook.Author = book.Author;
            existingBook.Category = book.Category;
            existingBook.Price = book.Price;
            existingBook.Stock = book.Stock;
            existingBook.Description = book.Description;

            if (book.ImageFile != null &&
                book.ImageFile.Length > 0)
            {
                try
                {
                    existingBook.Image =
                        await SaveImage(book.ImageFile);
                }
                catch (InvalidOperationException ex)
                {
                    ModelState.AddModelError(
                        nameof(book.ImageFile), ex.Message);
                    return View(book);
                }
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Book updated successfully!";

            return RedirectToAction(nameof(Index));
        }

        // DELETE - GET
        [HttpGet]
        public async Task<IActionResult> Delete(int? id)
        {
            if (!IsAdmin())
                return Forbid();

            if (id == null)
                return NotFound();

            var book = await _context.Books
                .AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == id);

            if (book == null)
                return NotFound();

            return View(book);
        }

        // DELETE - POST
        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (!IsAdmin())
                return Forbid();

            var book = await _context.Books.FindAsync(id);

            if (book == null)
                return NotFound();

            _context.Books.Remove(book);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Book deleted successfully!";

            return RedirectToAction(nameof(Index));
        }

        // SAVE BOOK IMAGE
        private async Task<string> SaveImage(IFormFile imageFile)
        {
            string webRoot = _environment.WebRootPath
                ?? Path.Combine(
                    _environment.ContentRootPath, "wwwroot");

            string folder = Path.Combine(
                webRoot, "images", "books");

            Directory.CreateDirectory(folder);

            string extension =
                Path.GetExtension(imageFile.FileName)
                    .ToLowerInvariant();

            string[] allowedExtensions =
                { ".jpg", ".jpeg", ".png", ".webp" };

            if (!allowedExtensions.Contains(extension))
            {
                throw new InvalidOperationException(
                    "Only JPG, JPEG, PNG and WEBP images are allowed.");
            }

            string fileName =
                Guid.NewGuid().ToString("N") + extension;

            string filePath = Path.Combine(folder, fileName);

            using (var stream = new FileStream(
                filePath, FileMode.Create))
            {
                await imageFile.CopyToAsync(stream);
            }

            return "/images/books/" + fileName;
        }
    }
}
