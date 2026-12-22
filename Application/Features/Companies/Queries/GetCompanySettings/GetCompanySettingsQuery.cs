using Application.Features.Companies.DTOs;
using MediatR;

namespace Application.Features.Companies.Queries.GetCompanySettings
{
    public class GetCompanySettingsQuery : IRequest<CompanySettingsDto> { }
}
