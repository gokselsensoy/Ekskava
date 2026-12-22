using Application.Features.AlertRules.DTOs;
using Application.Features.Companies.DTOs;
using Application.Features.Customers.DTOs;
using Application.Features.Machines.DTOs;
using Application.Features.Users.DTOs;
using AutoMapper;
using Domain.Entities;

namespace Application.Mappings
{
    public class CompanyProfile : Profile
    {
        public CompanyProfile()
        {
            CreateMap<Company, CompanySettingsDto>();
        }
    }

    public class UserProfile : Profile
    {
        public UserProfile()
        {
            CreateMap<User, UserDto>();
        }
    }

    public class MachineProfile : Profile
    {
        public MachineProfile()
        {
            CreateMap<Machine, MachineDto>()
                .ForMember(d => d.NextServiceAt, o => o.MapFrom(s => s.ServiceInterval.HasValue ? (s.LastServiceMeterReading ?? 0) + s.ServiceInterval : null))
                .ForMember(d => d.RemainingToService, o => o.MapFrom(s => s.ServiceInterval.HasValue ? (s.LastServiceMeterReading ?? 0) + s.ServiceInterval - s.CurrentMeterReading : null));
        }
    }

    public class CustomerProfile : Profile
    {
        public CustomerProfile()
        {
            CreateMap<Customer, CustomerDto>().ForMember(d => d.ActiveSiteCount, o => o.Ignore());
        }
    }

    public class AlertRuleProfile : Profile
    {
        public AlertRuleProfile()
        {
            CreateMap<AlertRule, AlertRuleDto>().ForMember(d => d.OpenAlertCount, o => o.Ignore());
        }
    }
}
