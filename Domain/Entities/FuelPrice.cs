using Domain.SeedWork;

namespace Domain.Entities
{
    /// <summary>Bir ilde bir günün akaryakıt pompa fiyatı. Herkese açık veridir, şirkete bağlı değildir.</summary>
    public class FuelPrice : Entity
    {
        public DateOnly Date { get; private set; }
        /// <summary>İl plaka kodu (34 = İstanbul).</summary>
        public int ProvinceCode { get; private set; }
        public decimal Diesel { get; private set; }
        public decimal? Gasoline { get; private set; }

        private FuelPrice() { }

        public void Update(decimal diesel, decimal? gasoline)
        {
            Diesel = diesel;
            Gasoline = gasoline;
        }

        public static FuelPrice Create(DateOnly date, int provinceCode, decimal diesel, decimal? gasoline) =>
            new() { Id = Guid.NewGuid(), Date = date, ProvinceCode = provinceCode, Diesel = diesel, Gasoline = gasoline };
    }
}
