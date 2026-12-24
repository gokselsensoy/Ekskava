using Application.Abstractions.Messaging;
using Application.Features.Sites.DTOs;

namespace Application.Features.Sites.Commands.SaveSite
{
    public class CreateSiteCommand : SiteInput, ICommand<Guid>
    {
        /// <summary>CustomerId boşken doldurulursa bu adla yeni müşteri de açılır.</summary>
        public string? NewCustomerName { get; set; }
    }

    public class UpdateSiteCommand : SiteInput, ICommand
    {
        public Guid Id { get; set; }
    }
}
