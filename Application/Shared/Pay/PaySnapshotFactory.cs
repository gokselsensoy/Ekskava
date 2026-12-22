using Domain.Entities;
using Domain.ValueObjects;

namespace Application.Shared.Pay
{
    public static class PaySnapshotFactory
    {
        public static PaySnapshot Create(DriverRate? rate, Company company) =>
            rate is null
                ? PaySnapshot.Undefined(company.StandardDailyHours, company.OvertimeMultiplier)
                // Fazla mesai kapalıysa günlük normal süre 24 saat sayılır: hiçbir saat fazla mesai olmaz.
                : new PaySnapshot(rate.PayType, rate.Amount, rate.OvertimeHourlyRate,
                    rate.OvertimeEnabled ? rate.StandardDailyHours ?? company.StandardDailyHours : 24m,
                    company.OvertimeMultiplier);
    }
}
