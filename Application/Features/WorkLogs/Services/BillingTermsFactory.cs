using Domain.Entities;
using Domain.Enums;
using Domain.ValueObjects;

namespace Application.Features.WorkLogs.Services
{
    /// <summary>
    /// Puantajın müşteriye hangi birimden, kaç liradan faturalanacağını belirler.
    /// Şantiyede anlaşılan sefer fiyatı, seferle çalışan kamyonun kendi fiyatının yerine geçer.
    /// </summary>
    public static class BillingTermsFactory
    {
        public static BillingTerms Create(Machine? machine, Site? site, int? tripCount)
        {
            if (machine is null)
                return site?.PricePerTrip is { } price && tripCount > 0 ? new BillingTerms(BillingUnit.Trip, price) : new BillingTerms(BillingUnit.Hour, null);
            return machine.BillingUnit == BillingUnit.Trip
                ? new BillingTerms(BillingUnit.Trip, site?.PricePerTrip ?? machine.DefaultHourlyBillingRate)
                : new BillingTerms(machine.BillingUnit, machine.DefaultHourlyBillingRate);
        }
    }
}
