
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using OnlineBookStore.Data;
using OnlineBookStore.Models;

namespace OnlineBookStore.Controllers
{
    public class CartController : Controller
    {
        private readonly ApplicationDbContext _context;
        private const string CartSessionKey = "ShoppingCart";

        public CartController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET CART
        private List<CartItem> GetCart()
        {
            var json = HttpContext.Session.GetString(CartSessionKey);

            if (string.IsNullOrWhiteSpace(json))
                return new List<CartItem>();

            try
            {
                return JsonConvert.DeserializeObject<List<CartItem>>(json)
                    ?? new List<CartItem>();
            }
            catch (JsonException)
            {
                return new List<CartItem>();
            }
        }

        // SAVE CART
        private void SaveCart(List<CartItem> cart)
        {
            HttpContext.Session.SetString(
                CartSessionKey,
                JsonConvert.SerializeObject(cart));
        }

        // CART PAGE
        [HttpGet]
        public IActionResult Index()
        {
            var cart = GetCart();

            ViewBag.CartCount = cart.Sum(x => x.Quantity);
            ViewBag.Total = cart.Sum(x => x.Price * x.Quantity);

            return View(cart);
        }

        // ADD TO CART
        [HttpGet]
        public async Task<IActionResult> AddToCart(int id)
        {
            return await AddBookToCart(id);
        }

        // SUPPORT EXISTING ADD LINKS
        [HttpGet]
        public async Task<IActionResult> Add(int id)
        {
            return await AddBookToCart(id);
        }

        private async Task<IActionResult> AddBookToCart(int id)
        {
            var book = await _context.Books
                .AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == id);

            if (book == null)
            {
                TempData["Error"] = "Book not found.";
                return RedirectToAction("Index", "Books");
            }

            if (book.Stock <= 0)
            {
                TempData["Error"] = "This book is out of stock.";
                return RedirectToAction("Index", "Books");
            }

            var cart = GetCart();
            var item = cart.FirstOrDefault(x => x.BookId == id);

            if (item != null)
            {
                if (item.Quantity >= book.Stock)
                {
                    TempData["Error"] =
                        $"Only {book.Stock} copies are available.";
                }
                else
                {
                    item.Quantity++;
                    TempData["Success"] = "Cart quantity updated.";
                }
            }
            else
            {
                cart.Add(new CartItem
                {
                    Id = book.Id,
                    BookId = book.Id,
                    Title = book.Title,
                    Author = book.Author,
                    Category = book.Category,
                    Price = book.Price,
                    Quantity = 1
                });

                TempData["Success"] = "Book added to cart!";
            }

            SaveCart(cart);
            return RedirectToAction(nameof(Index));
        }

        // INCREASE QUANTITY
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Increase(int bookId)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(x => x.BookId == bookId);

            if (item == null)
                return RedirectToAction(nameof(Index));

            var book = await _context.Books
                .AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == bookId);

            if (book == null)
            {
                cart.Remove(item);
                SaveCart(cart);
                TempData["Error"] = "Book is no longer available.";
                return RedirectToAction(nameof(Index));
            }

            if (item.Quantity < book.Stock)
            {
                item.Quantity++;
            }
            else
            {
                TempData["Error"] =
                    $"Only {book.Stock} copies are available.";
            }

            SaveCart(cart);
            return RedirectToAction(nameof(Index));
        }

        // DECREASE QUANTITY
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Decrease(int bookId)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(x => x.BookId == bookId);

            if (item != null)
            {
                if (item.Quantity > 1)
                    item.Quantity--;
                else
                    cart.Remove(item);
            }

            SaveCart(cart);
            return RedirectToAction(nameof(Index));
        }

        // REMOVE ITEM
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Remove(int bookId)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(x => x.BookId == bookId);

            if (item != null)
            {
                cart.Remove(item);
                TempData["Success"] = "Book removed from cart.";
            }

            SaveCart(cart);
            return RedirectToAction(nameof(Index));
        }

        // CLEAR CART
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Clear()
        {
            HttpContext.Session.Remove(CartSessionKey);
            TempData["Success"] = "Cart cleared successfully!";

            return RedirectToAction(nameof(Index));
        }

        // CHECKOUT PAGE
        [HttpGet]
        public async Task<IActionResult> Checkout()
        {
            var cart = GetCart();

            if (!cart.Any())
            {
                TempData["Error"] = "Your cart is empty.";
                return RedirectToAction(nameof(Index));
            }

            foreach (var item in cart)
            {
                var book = await _context.Books
                    .AsNoTracking()
                    .FirstOrDefaultAsync(b => b.Id == item.BookId);

                if (book == null || item.Quantity > book.Stock)
                {
                    TempData["Error"] =
                        $"{item.Title} is unavailable in the requested quantity.";

                    return RedirectToAction(nameof(Index));
                }

                item.Price = book.Price;
            }

            SaveCart(cart);
            ViewBag.Total = cart.Sum(x => x.Price * x.Quantity);

            return View(cart);
        }

        // PLACE ORDER
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PlaceOrder(
            string FullName,
            string Email,
            string Phone,
            string Address,
            string City,
            string State,
            string Pincode)
        {
            var cart = GetCart();

            if (!cart.Any())
            {
                TempData["Error"] = "Your cart is empty.";
                return RedirectToAction(nameof(Index));
            }

            if (string.IsNullOrWhiteSpace(FullName) ||
                string.IsNullOrWhiteSpace(Email) ||
                string.IsNullOrWhiteSpace(Phone) ||
                string.IsNullOrWhiteSpace(Address) ||
                string.IsNullOrWhiteSpace(City) ||
                string.IsNullOrWhiteSpace(State) ||
                string.IsNullOrWhiteSpace(Pincode))
            {
                TempData["Error"] = "Please fill all required fields.";
                return RedirectToAction(nameof(Checkout));
            }

            var strategy = _context.Database.CreateExecutionStrategy();
            int orderId = 0;

            // Execute the entire transaction through EF Core's strategy.
            await strategy.ExecuteAsync(async () =>
            {
                await using var transaction =
                    await _context.Database.BeginTransactionAsync();

                try
                {
                    var orderBooks = new List<(Book Book, int Quantity)>();

                    foreach (var item in cart)
                    {
                        var book = await _context.Books
                            .FirstOrDefaultAsync(b => b.Id == item.BookId);

                        if (book == null ||
                            item.Quantity <= 0 ||
                            item.Quantity > book.Stock)
                        {
                            throw new InvalidOperationException(
                                $"Insufficient stock for {item.Title}. Please review your cart.");
                        }

                        orderBooks.Add((book, item.Quantity));
                    }

                    decimal totalAmount = orderBooks.Sum(
                        x => x.Book.Price * x.Quantity);

                    var order = new Order
                    {
                        FullName = FullName.Trim(),
                        Email = Email.Trim(),
                        Phone = Phone.Trim(),
                        Address = Address.Trim(),
                        City = City.Trim(),
                        State = State.Trim(),
                        Pincode = Pincode.Trim(),
                        Status = "Confirmed",
                        OrderDate = DateTime.Now,
                        TotalAmount = totalAmount
                    };

                    _context.Orders.Add(order);
                    await _context.SaveChangesAsync();

                    foreach (var entry in orderBooks)
                    {
                        var book = entry.Book;

                        _context.OrderItems.Add(new OrderItem
                        {
                            OrderId = order.Id,
                            BookId = book.Id,
                            BookTitle = book.Title,
                            Price = book.Price,
                            Quantity = entry.Quantity
                        });

                        book.Stock -= entry.Quantity;
                    }

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    orderId = order.Id;
                }
                catch
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            });

            // Clear cart only after successful order creation.
            HttpContext.Session.Remove(CartSessionKey);

            TempData["Success"] = "Order placed successfully!";

            return RedirectToAction(
                nameof(OrderConfirmation),
                new { id = orderId });
        }

        // ORDER CONFIRMATION
        [HttpGet]
        public async Task<IActionResult> OrderConfirmation(int id)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
                return NotFound();

            return View(order);
        }
    }
}