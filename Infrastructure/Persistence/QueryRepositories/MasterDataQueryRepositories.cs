using Application.Abstractions.QueryRepositories;
using Application.Features.Customers.DTOs;
using Application.Features.Customers.Queries.GetCustomers;
using Application.Features.Drivers.DTOs;
using Application.Features.Drivers.Queries.GetDrivers;
using Application.Features.Lookups.DTOs;
using Application.Features.Machines.DTOs;
using Application.Features.Machines.Queries.GetMachines;
using Application.Features.Machines.Queries.GetMaintenanceRecords;
using Application.Features.Sites.DTOs;
using Application.Features.Sites.Queries.GetSites;
using Application.Features.Users.DTOs;
using Application.Shared.Pagination;
using Application.Shared.Time;
using AutoMapper;
using AutoMapper.QueryableExtensions;
using Domain.Enums;
using Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

using static Infrastructure.Persistence.QueryRepositories.QueryHelpers;

namespace Infrastructure.Persistence.QueryRepositories
{
    public class CompanyQueryRepository : ICompanyQueryRepository
    {
        private readonly ApplicationDbContext _context;
        public CompanyQueryRepository(ApplicationDbContext context) => _context = context;

        public Task<bool> ShowEarningsToDriversAsync(CancellationToken cancellationToken = default) =>
            NotDeleted(_context.Companies).Where(c => c.Id == _context.CurrentCompanyId).Select(c => c.ShowEarningsToDrivers).FirstOrDefaultAsync(cancellationToken);
    }

    public class UserQueryRepository : IUserQueryRepository
    {
        private readonly ApplicationDbContext _context;
        public UserQueryRepository(ApplicationDbContext context) => _context = context;

        public async Task<List<UserDto>> GetUsersAsync(CancellationToken cancellationToken = default)
        {
            var list = await (
                from m in _context.CompanyMembers.AsNoTracking()
                join u in _context.Users on m.UserId equals u.Id
                join d in _context.Drivers on m.DriverId equals (Guid?)d.Id into drivers
                from d in drivers.DefaultIfEmpty()
                // Operatörde bu şirketin operatör kartındaki ad gösterilir; hesap başka şirkette farklı adla açılmış olabilir.
                let name = d != null ? d.FullName : u.FullName
                orderby m.Role, name
                select new UserDto
                {
                    Id = u.Id,
                    FullName = name,
                    Email = u.Email,
                    Username = u.Username,
                    Role = m.Role.ToString(),
                    DriverId = m.DriverId,
                    IsActive = m.IsActive,
                    LastLoginAt = m.LastLoginAt,
                    CreatedAt = m.CreatedAt
                }).ToListAsync(cancellationToken);

            // DİKKAT: ayrı sorgu olmalı. IgnoreQueryFilters alt sorguda kullanılsa bile sorgunun TAMAMINA uygulanır
            // ve yukarıdaki listede başka şirketlerin kullanıcıları görünürdü.
            var ids = list.Select(u => u.Id).ToList();
            var companyId = _context.CurrentCompanyId;
            var shared = await _context.CompanyMembers.IgnoreQueryFilters([QueryFilters.Tenant]).AsNoTracking()
                .Where(m => ids.Contains(m.UserId) && m.CompanyId != companyId)
                .Select(m => m.UserId).Distinct().ToListAsync(cancellationToken);
            foreach (var user in list) user.IsShared = shared.Contains(user.Id);
            return list;
        }
    }

    public class DriverQueryRepository : IDriverQueryRepository
    {
        private readonly ApplicationDbContext _context;
        public DriverQueryRepository(ApplicationDbContext context) => _context = context;

        public Task<PaginatedResponse<DriverListItemDto>> GetDriversAsync(GetDriversQuery request, CancellationToken cancellationToken = default)
        {
            var today = AppClock.Today;
            var query = NotDeleted(_context.Drivers).AsNoTracking();
            if (!request.IncludeInactive) query = query.Where(d => d.IsActive);
            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var like = QueryableExtensions.Like(request.Search);
                query = query.Where(d => EF.Functions.ILike(d.FullName, like));
            }

            return query.OrderBy(d => d.FullName).Select(d => new DriverListItemDto
            {
                Id = d.Id,
                FullName = d.FullName,
                EmploymentType = d.EmploymentType.ToString(),
                SubcontractorName = d.SubcontractorName,
                IsActive = d.IsActive,
                HasAccount = d.UserId != null,
                LicenseExpiryDate = d.LicenseExpiryDate,
                CurrentPayType = d.Rates.Where(r => r.EffectiveFrom <= today).OrderByDescending(r => r.EffectiveFrom).Select(r => (PayType?)r.PayType).FirstOrDefault(),
                CurrentRate = d.Rates.Where(r => r.EffectiveFrom <= today).OrderByDescending(r => r.EffectiveFrom).Select(r => (decimal?)r.Amount).FirstOrDefault()
            }).ToPaginatedAsync(request, cancellationToken);
        }

        public async Task<DriverDetailDto?> GetDriverByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var d = await NotDeleted(_context.Drivers).AsNoTracking().Include(x => x.Rates).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (d is null) return null;
            var current = d.GetRateAt(AppClock.Today);
            var account = d.UserId is null ? null : await _context.Users.AsNoTracking().Where(u => u.Id == d.UserId).Select(u => new { u.Email, u.Username }).FirstOrDefaultAsync(cancellationToken);
            return new DriverDetailDto
            {
                Id = d.Id,
                FullName = d.FullName,
                EmploymentType = d.EmploymentType.ToString(),
                SubcontractorName = d.SubcontractorName,
                IsActive = d.IsActive,
                HasAccount = d.UserId != null,
                LicenseExpiryDate = d.LicenseExpiryDate,
                LicenseInfo = d.LicenseInfo,
                Notes = d.Notes,
                UserId = d.UserId,
                Username = account?.Username,
                Email = account?.Email,
                CurrentPayType = current?.PayType,
                CurrentRate = current?.Amount,
                Rates = d.Rates.OrderByDescending(r => r.EffectiveFrom).Select(r => new DriverRateDto
                {
                    Id = r.Id,
                    EffectiveFrom = r.EffectiveFrom,
                    ValidUntil = d.GetRateValidUntil(r),
                    PayType = r.PayType.ToString(),
                    Amount = r.Amount,
                    OvertimeEnabled = r.OvertimeEnabled,
                    StandardDailyHours = r.StandardDailyHours,
                    OvertimeHourlyRate = r.OvertimeHourlyRate,
                    Note = r.Note
                }).ToList()
            };
        }
    }

    public class MachineQueryRepository : IMachineQueryRepository
    {
        private readonly ApplicationDbContext _context;
        private readonly IMapper _mapper;

        public MachineQueryRepository(ApplicationDbContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        public Task<PaginatedResponse<MachineDto>> GetMachinesAsync(GetMachinesQuery request, CancellationToken cancellationToken = default)
        {
            var query = NotDeleted(_context.Machines).AsNoTracking();
            if (!request.IncludeInactive) query = query.Where(m => m.IsActive);
            if (request.Type.HasValue) query = query.Where(m => m.Type == request.Type);
            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var like = QueryableExtensions.Like(request.Search);
                query = query.Where(m => EF.Functions.ILike(m.Name, like) || (m.PlateNumber != null && EF.Functions.ILike(m.PlateNumber, like)));
            }
            if (request.OnlyServiceDue)
                query = query.Where(m => m.ServiceInterval != null && m.CurrentMeterReading >= (m.LastServiceMeterReading ?? 0) + m.ServiceInterval - 25);

            return query.OrderBy(m => m.Name).ProjectTo<MachineDto>(_mapper.ConfigurationProvider).ToPaginatedAsync(request, cancellationToken);
        }

        public Task<PaginatedResponse<MaintenanceRecordDto>> GetMaintenanceRecordsAsync(GetMaintenanceRecordsQuery request, CancellationToken cancellationToken = default)
        {
            var query = NotDeleted(_context.MaintenanceRecords).AsNoTracking();
            if (request.MachineId.HasValue) query = query.Where(m => m.MachineId == request.MachineId);
            if (request.StartDate.HasValue) query = query.Where(m => m.Date >= request.StartDate);
            if (request.EndDate.HasValue) query = query.Where(m => m.Date <= request.EndDate);

            var machines = _context.Machines.IgnoreQueryFilters([QueryFilters.SoftDelete]);
            return query.OrderByDescending(m => m.Date).ThenByDescending(m => m.CreatedAt).Select(m => new MaintenanceRecordDto
            {
                Id = m.Id,
                MachineId = m.MachineId,
                MachineName = machines.Where(x => x.Id == m.MachineId).Select(x => x.Name).FirstOrDefault()!,
                Date = m.Date,
                Type = m.Type.ToString(),
                MeterReading = m.MeterReading,
                Cost = m.Cost,
                PerformedBy = m.PerformedBy,
                Description = m.Description,
                ResetsServiceCounter = m.ResetsServiceCounter
            }).ToPaginatedAsync(request, cancellationToken);
        }
    }

    public class SiteQueryRepository : ISiteQueryRepository
    {
        private readonly ApplicationDbContext _context;
        private readonly IMapper _mapper;

        public SiteQueryRepository(ApplicationDbContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        public Task<PaginatedResponse<SiteDto>> GetSitesAsync(GetSitesQuery request, CancellationToken cancellationToken = default)
        {
            var query = NotDeleted(_context.Sites).AsNoTracking();
            if (request.Status.HasValue) query = query.Where(s => s.Status == request.Status);
            if (request.CustomerId.HasValue) query = query.Where(s => s.CustomerId == request.CustomerId);
            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var like = QueryableExtensions.Like(request.Search);
                query = query.Where(s => EF.Functions.ILike(s.Name, like) || (s.Address != null && EF.Functions.ILike(s.Address, like)));
            }

            return query.OrderBy(s => s.Status).ThenBy(s => s.Name).Select(s => new SiteDto
            {
                Id = s.Id,
                Name = s.Name,
                CustomerId = s.CustomerId,
                CustomerName = NotDeleted(_context.Customers).Where(c => c.Id == s.CustomerId).Select(c => c.Name).FirstOrDefault(),
                Address = s.Address,
                Status = s.Status.ToString(),
                StartDate = s.StartDate,
                EndDate = s.EndDate,
                DumpSite = s.DumpSite,
                PricePerTrip = s.PricePerTrip,
                Notes = s.Notes
            }).ToPaginatedAsync(request, cancellationToken);
        }

        public Task<PaginatedResponse<CustomerDto>> GetCustomersAsync(GetCustomersQuery request, CancellationToken cancellationToken = default)
        {
            var query = NotDeleted(_context.Customers).AsNoTracking();
            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var like = QueryableExtensions.Like(request.Search);
                query = query.Where(c => EF.Functions.ILike(c.Name, like) || (c.ContactName != null && EF.Functions.ILike(c.ContactName, like)));
            }
            return query.OrderBy(c => c.Name).Select(c => new CustomerDto
            {
                Id = c.Id,
                Name = c.Name,
                ContactName = c.ContactName,
                TaxNumber = c.TaxNumber,
                Notes = c.Notes,
                ActiveSiteCount = NotDeleted(_context.Sites).Count(s => s.CustomerId == c.Id && s.Status == SiteStatus.Active)
            }).ToPaginatedAsync(request, cancellationToken);
        }
    }

    public class LookupQueryRepository : ILookupQueryRepository
    {
        private readonly ApplicationDbContext _context;
        public LookupQueryRepository(ApplicationDbContext context) => _context = context;

        public async Task<LookupsDto> GetLookupsAsync(bool includeManagerLists, Guid? selfDriverId, CancellationToken cancellationToken = default)
        {
            var dto = new LookupsDto
            {
                Machines = (await NotDeleted(_context.Machines).AsNoTracking().Where(m => m.IsActive).OrderBy(m => m.Name)
                    .Select(m => new { m.Id, m.Name, m.Type, m.MeterType, m.CurrentMeterReading, m.PlateNumber, m.BillingUnit, m.DefaultHourlyBillingRate, m.PricePerTrip, m.PricePerM3, m.PricePerKg }).ToListAsync(cancellationToken))
                    .Select(m =>
                    {
                        var truck = m.Type == MachineType.DumpTruck;
                        var prices = new (BillingUnit Unit, decimal? Price)[] { (BillingUnit.Hour, m.DefaultHourlyBillingRate), (BillingUnit.Trip, m.PricePerTrip), (BillingUnit.CubicMeter, m.PricePerM3), (BillingUnit.Kilogram, m.PricePerKg) }
                            .Where(x => truck != (x.Unit == BillingUnit.Hour)).ToList();
                        // Yönetici her birimi seçebilir; operatöre yalnızca fiyatı girilmiş birimler sunulur (hiçbiri girilmemişse hepsi).
                        var units = includeManagerLists || prices.All(x => x.Price is null) ? prices : prices.Where(x => x.Price.HasValue).ToList();
                        return new MachineLookupItem(m.Id, m.Name, m.Type.ToString(), m.MeterType.ToString(), m.CurrentMeterReading, m.PlateNumber, m.BillingUnit.ToString(),
                            units.Select(x => x.Unit.ToString()).ToList(), includeManagerLists ? prices.Where(x => x.Price.HasValue).ToDictionary(x => x.Unit.ToString(), x => x.Price!.Value) : null);
                    }).ToList(),
            };
            var today = Application.Shared.Time.AppClock.Today;
            var customers = await NotDeleted(_context.Customers).AsNoTracking().OrderBy(c => c.Name).Select(c => new LookupItem(c.Id, c.Name)).ToListAsync(cancellationToken);
            var customerNames = customers.ToDictionary(c => c.Id, c => c.Name);
            var sites = (await NotDeleted(_context.Sites).AsNoTracking().OrderBy(s => s.Name)
                    .Select(s => new { s.Id, s.Name, s.CustomerId, s.PricePerTrip, s.Status }).ToListAsync(cancellationToken))
                .Select(s => includeManagerLists
                    ? new SiteLookupItem(s.Id, s.Name, s.CustomerId, s.CustomerId is { } c ? customerNames.GetValueOrDefault(c) : null, s.PricePerTrip, s.Status == SiteStatus.Active)
                    : new SiteLookupItem(s.Id, s.Name, null, null, null, s.Status == SiteStatus.Active)).ToList();
            dto.Sites = sites.Where(s => s.IsActive).ToList();

            if (includeManagerLists)
            {
                dto.Drivers = (await NotDeleted(_context.Drivers).AsNoTracking().Where(d => d.IsActive).OrderBy(d => d.FullName)
                    .Select(d => new
                    {
                        d.Id, d.FullName, d.EmploymentType,
                        PayType = _context.DriverRates.Where(r => r.DriverId == d.Id && r.EffectiveFrom <= today).OrderByDescending(r => r.EffectiveFrom).Select(r => (PayType?)r.PayType).FirstOrDefault()
                    }).ToListAsync(cancellationToken))
                    .Select(d => new DriverLookupItem(d.Id, d.FullName, d.EmploymentType.ToString(), d.PayType == PayType.Hourly)).ToList();
                dto.Customers = customers;
                dto.AllSites = sites;
            }
            else if (selfDriverId is { } selfId)
            {
                dto.Drivers = (await NotDeleted(_context.Drivers).AsNoTracking().Where(d => d.Id == selfId)
                    .Select(d => new
                    {
                        d.Id, d.FullName, d.EmploymentType,
                        PayType = _context.DriverRates.Where(r => r.DriverId == d.Id && r.EffectiveFrom <= today).OrderByDescending(r => r.EffectiveFrom).Select(r => (PayType?)r.PayType).FirstOrDefault()
                    }).ToListAsync(cancellationToken))
                    .Select(d => new DriverLookupItem(d.Id, d.FullName, d.EmploymentType.ToString(), d.PayType == PayType.Hourly)).ToList();
            }
            return dto;
        }
    }
}
