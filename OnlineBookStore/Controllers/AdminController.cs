using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OnlineBookStore.Data;
using OnlineBookStore.Models;

namespace OnlineBookStore.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public AdminController(
            ApplicationDbContext context,
            IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }


        // =========================================================
        // ADMIN DASHBOARD
        // URL: /Admin
        // =========================================================

        public async Task<IActionResult> Index()
        {
            ViewBag.TotalBooks = await _context.Books.CountAsync();

            ViewBag.TotalStock = await _context.Books
                .SumAsync(b => (int?)b.Stock) ?? 0;

            ViewBag.InventoryValue = await _context.Books
                .SumAsync(b => (decimal?)(b.Price * b.Stock)) ?? 0;

            ViewBag.TotalOrders = await _context.Orders.CountAsync();

            ViewBag.PendingOrders = await _context.Orders
                .CountAsync(o => o.Status == "Pending");

            ViewBag.ConfirmedOrders = await _context.Orders
                .CountAsync(o => o.Status == "Confirmed");

            ViewBag.TotalRevenue = await _context.Orders
                .Where(o =>
                    o.Status == "Confirmed" ||
                    o.Status == "Shipped" ||
                    o.Status == "Delivered")
                .SumAsync(o => (decimal?)o.TotalAmount) ?? 0;

            ViewBag.RecentOrders = await _context.Orders
                .OrderByDescending(o => o.OrderDate)
                .Take(5)
                .ToListAsync();

            return View();
        }


        // =========================================================
        // MANAGE BOOKS
        // URL: /Admin/Books
        // =========================================================

        public async Task<IActionResult> Books()
        {
            var books = await _context.Books
                .AsNoTracking()
                .OrderByDescending(b => b.Id)
                .ToListAsync();

            return View(books);
        }


        // =========================================================
        // ADD BOOK - GET
        // =========================================================

        [HttpGet]
        public IActionResult AddBook()
        {
            return View();
        }


        // =========================================================
        // ADD BOOK - POST
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddBook(Book book)
        {
            if (!ModelState.IsValid)
            {
                return View(book);
            }

            // Upload image
            if (book.ImageFile != null && book.ImageFile.Length > 0)
            {
                book.Image = await SaveBookImage(book.ImageFile);
            }

            _context.Books.Add(book);

            await _context.SaveChangesAsync();

            TempData["Success"] = "Book added successfully!";

            return RedirectToAction(nameof(Books));
        }


        // =========================================================
        // EDIT BOOK - GET
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> EditBook(int id)
        {
            var book = await _context.Books
                .FirstOrDefaultAsync(b => b.Id == id);

            if (book == null)
            {
                return NotFound();
            }

            return View(book);
        }


        // =========================================================
        // EDIT BOOK - POST
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditBook(int id, Book book)
        {
            if (id != book.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(book);
            }

            try
            {
                var existingBook = await _context.Books
                    .FirstOrDefaultAsync(b => b.Id == id);

                if (existingBook == null)
                {
                    return NotFound();
                }


                // Update basic information
                existingBook.Title = book.Title;
                existingBook.Author = book.Author;
                existingBook.Category = book.Category;
                existingBook.Price = book.Price;
                existingBook.Stock = book.Stock;
                existingBook.Description = book.Description;


                // If new image selected
                if (book.ImageFile != null && book.ImageFile.Length > 0)
                {
                    // Delete old image
                    DeleteBookImage(existingBook.Image);

                    // Save new image
                    existingBook.Image = await SaveBookImage(book.ImageFile);
                }


                await _context.SaveChangesAsync();

                TempData["Success"] = "Book updated successfully!";

                return RedirectToAction(nameof(Books));
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!BookExists(id))
                {
                    return NotFound();
                }

                throw;
            }
        }


        // =========================================================
        // DELETE BOOK - GET
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> DeleteBook(int id)
        {
            var book = await _context.Books
                .AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == id);

            if (book == null)
            {
                return NotFound();
            }

            return View(book);
        }


        // =========================================================
        // DELETE BOOK - POST
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteBook(int id, Book book)
        {
            var existingBook = await _context.Books
                .FirstOrDefaultAsync(b => b.Id == id);

            if (existingBook == null)
            {
                TempData["Error"] = "Book not found.";

                return RedirectToAction(nameof(Books));
            }


            // Delete image from wwwroot
            DeleteBookImage(existingBook.Image);


            _context.Books.Remove(existingBook);

            await _context.SaveChangesAsync();

            TempData["Success"] = "Book deleted successfully!";

            return RedirectToAction(nameof(Books));
        }


        // =========================================================
        // SAVE BOOK IMAGE
        // =========================================================

        private async Task<string> SaveBookImage(IFormFile imageFile)
        {
            string[] allowedExtensions =
            {
                ".jpg",
                ".jpeg",
                ".png",
                ".webp"
            };

            string extension =
                Path.GetExtension(imageFile.FileName).ToLowerInvariant();


            if (!allowedExtensions.Contains(extension))
            {
                throw new InvalidOperationException(
                    "Only JPG, JPEG, PNG and WEBP images are allowed.");
            }


            // wwwroot/images/books
            string folderPath = Path.Combine(
                _environment.WebRootPath,
                "images",
                "books"
            );


            if (!Directory.Exists(folderPath))
            {
                Directory.CreateDirectory(folderPath);
            }


            // Unique filename
            string fileName =
                Guid.NewGuid().ToString() + extension;


            string filePath = Path.Combine(
                folderPath,
                fileName
            );


            using (var stream = new FileStream(
                filePath,
                FileMode.Create))
            {
                await imageFile.CopyToAsync(stream);
            }


            // Save relative path in database
            return "/images/books/" + fileName;
        }


        // =========================================================
        // DELETE BOOK IMAGE
        // =========================================================

        private void DeleteBookImage(string? imagePath)
        {
            if (string.IsNullOrEmpty(imagePath))
            {
                return;
            }


            string fileName =
                Path.GetFileName(imagePath);


            string filePath = Path.Combine(
                _environment.WebRootPath,
                "images",
                "books",
                fileName
            );


            if (System.IO.File.Exists(filePath))
            {
                System.IO.File.Delete(filePath);
            }
        }


        // =========================================================
        // ORDERS
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Orders()
        {
            var orders = await _context.Orders
                .Include(o => o.OrderItems)
                .OrderByDescending(o => o.OrderDate)
                .AsNoTracking()
                .ToListAsync();

            return View(orders);
        }


        // =========================================================
        // ORDER DETAILS
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> OrderDetails(int id)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }


        // =========================================================
        // UPDATE ORDER STATUS
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateOrderStatus(
            int id,
            string status)
        {
            var order = await _context.Orders
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return NotFound();
            }


            var allowedStatuses = new[]
            {
                "Pending",
                "Confirmed",
                "Processing",
                "Shipped",
                "Delivered",
                "Cancelled"
            };


            if (!allowedStatuses.Contains(status))
            {
                TempData["Error"] =
                    "Invalid order status.";

                return RedirectToAction(
                    nameof(OrderDetails),
                    new { id }
                );
            }


            order.Status = status;

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Order status updated successfully!";

            return RedirectToAction(
                nameof(OrderDetails),
                new { id }
            );
        }


        // =========================================================
        // CATEGORIES
        // URL: /Admin/Categories
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Categories()
        {
            return View(await _context.Categories
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .ToListAsync());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddCategory(string? name, string? description)
        {
            name = name?.Trim() ?? "";

            if (await CheckCategoryName(name, 0))
            {
                _context.Categories.Add(new Category
                {
                    Name = name,
                    Description = description?.Trim() ?? "",
                    Icon = "bi-book"
                });
                await _context.SaveChangesAsync();
                TempData["Success"] = "Category added successfully!";
            }

            return RedirectToAction(nameof(Categories));
        }

        [HttpGet]
        public async Task<IActionResult> EditCategory(int id)
        {
            var category = await _context.Categories.FindAsync(id);

            return category == null ? NotFound() : View(category);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCategory(int id, string? name, string? description)
        {
            var category = await _context.Categories.FindAsync(id);

            if (category == null)
            {
                return NotFound();
            }

            name = name?.Trim() ?? "";

            if (!await CheckCategoryName(name, id))
            {
                return RedirectToAction(nameof(EditCategory), new { id });
            }

            // Is category ki books me bhi naya naam
            var books = await _context.Books
                .Where(b => b.Category == category.Name)
                .ToListAsync();

            books.ForEach(b => b.Category = name);

            category.Name = name;
            category.Description = description?.Trim() ?? "";

            await _context.SaveChangesAsync();
            TempData["Success"] = "Category updated successfully!";

            return RedirectToAction(nameof(Categories));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCategory(int id)
        {
            var category = await _context.Categories.FindAsync(id);

            if (category == null)
            {
                return NotFound();
            }

            if (await _context.Books.AnyAsync(b => b.Category == category.Name))
            {
                TempData["Error"] = "Is category me books hain, isliye delete nahi ho sakti.";
            }
            else
            {
                _context.Categories.Remove(category);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Category deleted successfully!";
            }

            return RedirectToAction(nameof(Categories));
        }

        private async Task<bool> CheckCategoryName(string name, int id)
        {
            if (name.Length == 0 || name.Length > 100)
            {
                TempData["Error"] = "Category name 1 se 100 characters ka hona chahiye.";
                return false;
            }

            if (await _context.Categories.AnyAsync(c => c.Id != id && c.Name == name))
            {
                TempData["Error"] = "Ye category pehle se hai.";
                return false;
            }

            return true;
        }


        // =========================================================
        // HELPER
        // =========================================================

        private bool BookExists(int id)
        {
            return _context.Books
                .Any(b => b.Id == id);
        }
    }
}