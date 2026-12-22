using Domain.Entities;
using Domain.Enums;
using Domain.SeedWork;

namespace Application.Features.Records.Services
{
    /// <summary>Kayıt tipine göre doğru repository'den onaylanabilir kaydı yükler/siler.</summary>
    public class RecordLoader
    {
        private readonly IRepository<WorkLog> _workLogs;
        private readonly IRepository<FuelEntry> _fuelEntries;
        private readonly IRepository<Expense> _expenses;

        public RecordLoader(IRepository<WorkLog> workLogs, IRepository<FuelEntry> fuelEntries, IRepository<Expense> expenses)
        {
            _workLogs = workLogs;
            _fuelEntries = fuelEntries;
            _expenses = expenses;
        }

        public async Task<ApprovableRecord?> GetAsync(RecordType type, Guid id, CancellationToken ct) => type switch
        {
            RecordType.WorkLog => await _workLogs.GetByIdAsync(id, ct),
            RecordType.FuelEntry => await _fuelEntries.GetByIdAsync(id, ct),
            RecordType.Expense => await _expenses.GetByIdAsync(id, ct),
            _ => null
        };

        public void Delete(ApprovableRecord record)
        {
            switch (record)
            {
                case WorkLog w: _workLogs.Delete(w); break;
                case FuelEntry f: _fuelEntries.Delete(f); break;
                case Expense e: _expenses.Delete(e); break;
            }
        }
    }
}
