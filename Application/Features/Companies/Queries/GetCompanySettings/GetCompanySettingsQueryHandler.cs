using Application.Abstractions.Services;
using Application.Exceptions;
using Application.Features.Companies.DTOs;
using Application.Shared.Security;
using AutoMapper;
using Domain.SeedWork;
using MediatR;
using CompanyEntity = Domain.Entities.Company;

namespace Application.Features.Companies.Queries.GetCompanySettings
{
    public class GetCompanySettingsQueryHandler : IRequestHandler<GetCompanySettingsQuery, CompanySettingsDto>
    {
        private readonly IRepository<CompanyEntity> _repository;
        private readonly ICurrentUserService _currentUser;
        private readonly IMapper _mapper;

        public GetCompanySettingsQueryHandler(IRepository<CompanyEntity> repository, ICurrentUserService currentUser, IMapper mapper)
        {
            _repository = repository;
            _currentUser = currentUser;
            _mapper = mapper;
        }

        public async Task<CompanySettingsDto> Handle(GetCompanySettingsQuery request, CancellationToken cancellationToken)
        {
            var company = await _repository.GetByIdAsync(_currentUser.RequireCompanyId(), cancellationToken)
                          ?? throw new NotFoundException(nameof(CompanyEntity), _currentUser.CompanyId!);
            return _mapper.Map<CompanySettingsDto>(company);
        }
    }
}
