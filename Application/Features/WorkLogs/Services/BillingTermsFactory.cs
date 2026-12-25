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
        /// <param name="unit">Puantajda seçilen birim; seçilmediyse makinenin varsayılanı.</param>
        public static BillingTerms Create(Machine? machine, Site? site, int? tripCount, BillingUnit? unit = null)
        {
            if (machine is null)
                return site?.PricePerTrip is { } price && tripCount > 0 ? new BillingTerms(BillingUnit.Trip, price) : new BillingTerms(BillingUnit.Hour, null);
            var chosen = unit ?? machine.BillingUnit;
            return new BillingTerms(chosen, chosen == BillingUnit.Trip ? site?.PricePerTrip ?? machine.PricePerTrip : machine.PriceFor(chosen));
        }
    }
}
