using System.Collections.Generic;

namespace Application.DTOs
{
    public class ProductDto
    {
        public int ProductID { get; set; }
        public string ProductCode { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public string? ProductNameAr { get; set; }
        public int? CategoryID { get; set; }
        public string? CategoryName { get; set; }
        public int? UnitID { get; set; }
        public string? UnitName { get; set; }
        public string? Material { get; set; }
        public decimal BasePrice { get; set; }
        public byte TurnaroundDays { get; set; }
        public bool RequiresShade { get; set; }
        public bool IsActive { get; set; }
        public decimal MaterialCost { get; set; }
    }

    public class CreateProductCommand
    {
        public int? CategoryID { get; set; }
        public int? UnitID { get; set; }
        public string ProductCode { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public string? ProductNameAr { get; set; }
        public string? Material { get; set; }
        public decimal BasePrice { get; set; } = 0;
        public byte TurnaroundDays { get; set; } = 3;
        public bool RequiresShade { get; set; } = true;
    }

    public class ProductCategoryDto
    {
        public int CategoryID { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string? CategoryNameAr { get; set; }
        public string? Description { get; set; }
        public int ProductCount { get; set; }
    }

    public class CreateProductCategoryCommandData
    {
        public string CategoryName { get; set; } = string.Empty;
        public string? CategoryNameAr { get; set; }
        public string? Description { get; set; }
    }

    public class UpdateProductCategoryCommandData : CreateProductCategoryCommandData
    {
        public int CategoryID { get; set; }
    }

    public class ProductMaterialDto
    {
        public int ID { get; set; }
        public int ProductID { get; set; }
        public int? MaterialID { get; set; }
        public string? MaterialName { get; set; }
        public string? Unit { get; set; }
        public decimal UnitCost { get; set; }
        public decimal QtyPerUnit { get; set; }
        public decimal LineCost { get; set; }
        public string? Notes { get; set; }
    }

    public class SaveProductMaterialCommandData
    {
        public int MaterialID { get; set; }
        public decimal QtyPerUnit { get; set; }
        public string? Notes { get; set; }
    }

    public class ProductStageDto
    {
        public int ProductStageID { get; set; }
        public int StageTypeID { get; set; }
        public string StageName { get; set; } = string.Empty;
        public byte SortOrder { get; set; }
        public bool IsRequired { get; set; }
    }

    public class SaveProductStageItem
    {
        public int StageTypeID { get; set; }
        public byte SortOrder { get; set; }
        public bool IsRequired { get; set; } = true;
    }
}
