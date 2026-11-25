using System.Collections.Generic;

namespace Application.DTOs
{
    public class ProductDto
    {
        public int ProductID { get; set; }
        public string ProductCode { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public int? CategoryID { get; set; }
        public string? CategoryName { get; set; }
        public string? Material { get; set; }
        public decimal BasePrice { get; set; }
        public byte TurnaroundDays { get; set; }
        public bool RequiresShade { get; set; }
        public bool IsActive { get; set; }
    }

    public class CreateProductCommand
    {
        public int? CategoryID { get; set; }
        public string ProductCode { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public string? Material { get; set; }
        public decimal BasePrice { get; set; } = 0;
        public byte TurnaroundDays { get; set; } = 3;
        public bool RequiresShade { get; set; } = true;
    }

    public class ProductCategoryDto
    {
        public int CategoryID { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int ProductCount { get; set; }
    }
}