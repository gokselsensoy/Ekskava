using Application.Abstractions.Messaging;
using Application.Features.Sites.DTOs;

namespace Application.Features.Sites.Commands.SaveSite
{
    public class CreateSiteCommand : SiteInput, ICommand<Guid> { }

    public class UpdateSiteCommand : SiteInput, ICommand
    {
        public Guid Id { get; set; }
    }
}
