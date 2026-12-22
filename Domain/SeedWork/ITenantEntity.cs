namespace Domain.SeedWork
{
    /// <summary>
    /// Bir şirkete (tenant) ait olan varlıklar. Global query filter ile
    /// her kullanıcı yalnızca kendi şirketinin verisini görür.
    /// </summary>
    public interface ITenantEntity
    {
        Guid CompanyId { get; }
    }
}
