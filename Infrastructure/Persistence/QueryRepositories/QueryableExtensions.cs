using Application.Shared.Pagination;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.QueryRepositories
{
    public static class QueryableExtensions
    {
        public static async Task<PaginatedResponse<T>> ToPaginatedAsync<T>(this IQueryable<T> query, PaginatedRequest request, CancellationToken ct)
        {
            var pageNumber = Math.Max(1, request.PageNumber);
            var pageSize = Math.Max(1, request.PageSize);
            var count = await query.CountAsync(ct);
            var items = await query.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync(ct);
            return new PaginatedResponse<T>(items, count, pageNumber, pageSize);
        }

        public static string Like(string search) => $"%{search.Trim()}%";
    }
}
