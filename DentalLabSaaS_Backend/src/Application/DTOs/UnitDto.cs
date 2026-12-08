namespace Application.DTOs
{
    public class UnitDto
    {
        public int UnitID { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? NameAr { get; set; }
        public string Symbol { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public int UsageCount { get; set; }
    }

    public class CreateUnitCommandData
    {
        public string Name { get; set; } = string.Empty;
        public string? NameAr { get; set; }
        public string Symbol { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }

    public class UpdateUnitCommandData : CreateUnitCommandData
    {
        public int UnitID { get; set; }
    }
}
