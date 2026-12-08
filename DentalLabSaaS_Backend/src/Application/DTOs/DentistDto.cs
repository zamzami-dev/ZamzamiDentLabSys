namespace Application.DTOs
{
    public class DentistDto
    {
        public int DentistID { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? FirstNameAr { get; set; }
        public string? LastNameAr { get; set; }
        public string FullName => $"{FirstName} {LastName}";
        public string FullNameAr => $"{FirstNameAr} {LastNameAr}".Trim();
        public string? Specialty { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? LicenseNumber { get; set; }
        public bool IsActive { get; set; }
        public int? ClinicID { get; set; }
        public string? ClinicName { get; set; }
        public int CaseCount { get; set; }
    }
}