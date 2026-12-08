using Microsoft.EntityFrameworkCore;
using OnlineBookStore.Models;

namespace OnlineBookStore.Data
{
    public static class CategorySeeder
    {
        public static void Seed(ApplicationDbContext db)
        {
            // Table na ho to banaye (purana data safe rehta hai)
            db.Database.ExecuteSqlRaw(@"
IF OBJECT_ID(N'dbo.Categories', N'U') IS NULL
CREATE TABLE dbo.Categories (
    Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Categories PRIMARY KEY,
    Name nvarchar(max) NOT NULL,
    Description nvarchar(max) NOT NULL,
    Icon nvarchar(max) NOT NULL
);");

            if (db.Categories.Any())
            {
                return;
            }

            // Default categories + books me pehle se use hui categories
            var names = new[] { "Fiction", "Education", "Technology", "Business" }
                .Concat(db.Books.Select(b => b.Category).Distinct().ToList())
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Distinct(StringComparer.OrdinalIgnoreCase);

            foreach (var name in names)
            {
                db.Categories.Add(new Category { Name = name, Icon = "bi-book" });
            }

            db.SaveChanges();
        }
    }
}
