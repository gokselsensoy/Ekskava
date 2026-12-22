using Application.Abstractions.Messaging;
using Domain.Enums;

namespace Application.Features.Alerts.Commands.CloseAlert
{
    /// <summary>Uyarıyı çözüldü / yok sayıldı olarak kapatır (veya Status=Open ile yeniden açar).</summary>
    public class CloseAlertCommand : ICommand
    {
        public List<Guid> Ids { get; set; } = new();
        public AlertStatus Status { get; set; } = AlertStatus.Resolved;
        public string? Note { get; set; }
    }
}
