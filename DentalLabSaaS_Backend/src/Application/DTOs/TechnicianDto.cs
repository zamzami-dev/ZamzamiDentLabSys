using System;
using System.Collections.Generic;

namespace Application.DTOs
{
    public class TechnicianDto
    {
        public int TechnicianID { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string FullName => $"{FirstName} {LastName}";
        public string? Specialization { get; set; }
        public decimal HourlyRate { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public bool IsActive { get; set; }
        public DateTime? HiredAt { get; set; }
    }

    public class TechnicianPerformanceDto
    {
        public int TechnicianID { get; set; }
        public string TechnicianName { get; set; } = string.Empty;
        public string? Specialization { get; set; }
        public int TotalSteps { get; set; }
        public int? TotalMinutes { get; set; }
        public decimal TotalLaborCost { get; set; }
        public double? AvgMinutesPerStep { get; set; }
        public int PassedQC { get; set; }
        public int FailedQC { get; set; }
        public double QCPassRate { get; set; }
    }

    public class CreateTechnicianCommand
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? Specialization { get; set; }
        public decimal HourlyRate { get; set; } = 0;
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public DateTime? HiredAt { get; set; }
    }
}