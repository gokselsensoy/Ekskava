using Domain.SeedWork;

namespace Domain.Entities
{
    /// <summary>Bir operatör ödemesinin tek bir puantaja sayılan kısmı (DriverPayment aggregate'inin parçası).</summary>
    public class WorkLogPayment : Entity, ITenantEntity
    {
        public Guid CompanyId { get; private set; }
        public Guid DriverPaymentId { get; private set; }
        public Guid WorkLogId { get; private set; }
        public decimal Amount { get; private set; }

        private WorkLogPayment() { }

        internal static WorkLogPayment Create(Guid companyId, Guid paymentId, Guid workLogId, decimal amount) => new()
        {
            Id = Guid.NewGuid(), CompanyId = companyId, DriverPaymentId = paymentId, WorkLogId = workLogId, Amount = amount
        };
    }
}
