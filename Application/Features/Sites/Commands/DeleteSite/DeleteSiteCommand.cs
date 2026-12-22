using Application.Abstractions.Messaging;

namespace Application.Features.Sites.Commands.DeleteSite
{
    public class DeleteSiteCommand : ICommand
    {
        public Guid Id { get; set; }
    }
}
