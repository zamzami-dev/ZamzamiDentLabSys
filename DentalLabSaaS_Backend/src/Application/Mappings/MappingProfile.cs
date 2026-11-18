using Application.DTOs;
using AutoMapper;
using Domain.Entities;

namespace Application.Mappings
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            CreateMap<Clinic, ClinicDto>()
                .ForMember(dest => dest.DentistCount, opt => opt.MapFrom(src => src.Dentists.Count(d => !d.IsDeleted)))
                .ForMember(dest => dest.CaseCount, opt => opt.MapFrom(src => src.Cases.Count(c => !c.IsDeleted)));

            CreateMap<Dentist, DentistDto>();
            CreateMap<Patient, PatientDto>();
            CreateMap<Product, ProductDto>();
            CreateMap<ProductCategory, ProductCategoryDto>();
            CreateMap<Technician, TechnicianDto>();
            CreateMap<Material, MaterialDto>();
            CreateMap<Invoice, InvoiceDto>();
            CreateMap<Payment, PaymentDto>();
            CreateMap<Notification, NotificationDto>();
        }
    }
}