using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Http;

namespace OnlineBookStore.Models
{
    public class Book
    {
        public int Id { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = "";

        [Required]
        [StringLength(150)]
        public string Author { get; set; } = "";

        [Required]
        [StringLength(100)]
        public string Category { get; set; } = "";

        [Required]
        [Range(1, 100000)]
        public decimal Price { get; set; }

        [Required]
        [Range(0, 10000)]
        public int Stock { get; set; }

        [StringLength(2000)]
        public string Description { get; set; } = "";

        // Image filename/path stored in database
        public string? Image { get; set; }

        // Image file selected from Add/Edit Book form
        [NotMapped]
        public IFormFile? ImageFile { get; set; }
    }
}