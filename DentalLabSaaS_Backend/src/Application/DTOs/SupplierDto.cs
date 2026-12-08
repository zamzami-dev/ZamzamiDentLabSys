namespace Application.DTOs
{
    public class SupplierDto
    {
        public int SupplierID { get; set; }
        public string SupplierName { get; set; } = string.Empty;
        public string? SupplierNameAr { get; set; }
        public string? ContactPerson { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Address { get; set; }
        public bool IsActive { get; set; }
        public int MaterialCount { get; set; }
        public decimal Balance { get; set; }
    }

    public class CreateSupplierCommandData
    {
        public string SupplierName { get; set; } = string.Empty;
        public string? SupplierNameAr { get; set; }
        public string? ContactPerson { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Address { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class UpdateSupplierCommandData : CreateSupplierCommandData
    {
        public int SupplierID { get; set; }
    }
}
