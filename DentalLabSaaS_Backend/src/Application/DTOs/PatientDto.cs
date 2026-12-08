using Domain.Enums;
using System;

namespace Application.DTOs
{
    public class PatientDto
    {
        public int PatientID { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? FirstNameAr { get; set; }
        public string? LastNameAr { get; set; }
        public string FullName => $"{FirstName} {LastName}";
        public string FullNameAr => $"{FirstNameAr} {LastNameAr}".Trim();
        public DateTime? DateOfBirth { get; set; }
        public string? Gender { get; set; }
        public string? Phone { get; set; }
        public string? Notes { get; set; }
        public int? ClinicID { get; set; }
        public string? ClinicName { get; set; }
        public int CaseCount { get; set; }
    }
}