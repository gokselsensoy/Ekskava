using Domain.SeedWork;

namespace Infrastructure.Persistence.QueryRepositories
{
    internal static class QueryHelpers
    {
        /// <summary>
        /// Silinmemiş kayıtlar. Raporlarda silinmiş operatör/makine adlarını göstermek için
        /// IgnoreQueryFilters([SoftDelete]) kullanılıyor; EF bu çağrıyı SORGUNUN TAMAMINA uygular.
        /// Bu yüzden ana tablolarda silinmiş kayıtlar açıkça elenir.
        /// </summary>
        public static IQueryable<T> NotDeleted<T>(IQueryable<T> query) where T : class, ISoftDeletableEntity
            => query.Where(x => !x.IsDeleted);
    }
}
