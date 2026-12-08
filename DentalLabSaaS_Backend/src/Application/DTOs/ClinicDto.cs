using Application.Features.Clinics.Commands;
using Domain.Enums;
using System.Collections.Generic;

namespace Application.DTOs
{
    public class ClinicDto
    {
        public int ClinicID { get; set; }
        public string ClinicName { get; set; } = string.Empty;
        public string? ClinicNameAr { get; set; }
        public string? ContactPerson { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Address { get; set; }
        public string? TaxNumber { get; set; }
        public string PaymentTerms { get; set; } = string.Empty;
        public decimal CreditLimit { get; set; }
        public decimal BalanceDue { get; set; }
        public bool PortalEnabled { get; set; }
        public bool IsActive { get; set; }
        public int DentistCount { get; set; }
        public int CaseCount { get; set; }
    }

    public class CreateClinicCommand
    {
        public string ClinicName { get; set; } = string.Empty;
        public string? ClinicNameAr { get; set; }
        public string? ContactPerson { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Address { get; set; }
        public string? TaxNumber { get; set; }
        public PaymentTerms PaymentTerms { get; set; } = PaymentTerms.Net30;
        public decimal CreditLimit { get; set; } = 0;
    }

    public class UpdateClinicCommand
    {
        public UpdateClinicCommand(UpdateClinicCommandData data)
        {
            Data = data;
        }

        public int ClinicID { get; set; }
        public string ClinicName { get; set; } = string.Empty;
        public string? ClinicNameAr { get; set; }
        public string? ContactPerson { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Address { get; set; }
        public string? TaxNumber { get; set; }
        public PaymentTerms PaymentTerms { get; set; } = PaymentTerms.Net30;
        public decimal CreditLimit { get; set; } = 0;
        public bool IsActive { get; set; } = true;
        public UpdateClinicCommandData Data { get; }
    }

    public class ClinicDetailDto : ClinicDto
    {
        public List<DentistDto> Dentists { get; set; } = new();
        public List<PatientDto> Patients { get; set; } = new();
        public List<InvoiceListDto> RecentInvoices { get; set; } = new();
    }
}