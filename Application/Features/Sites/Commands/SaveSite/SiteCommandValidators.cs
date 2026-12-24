using Application.Features.Sites.DTOs;
using FluentValidation;

namespace Application.Features.Sites.Commands.SaveSite
{
    public class SiteInputValidator<T> : AbstractValidator<T> where T : SiteInput
    {
        public SiteInputValidator()
        {
            RuleFor(x => x.Name).NotEmpty().MaximumLength(200).WithMessage("Şantiye adı gereklidir.");
            RuleFor(x => x.Status).IsInEnum();
            RuleFor(x => x.PricePerTrip).GreaterThanOrEqualTo(0).When(x => x.PricePerTrip.HasValue);
            RuleFor(x => x.EndDate).GreaterThanOrEqualTo(x => x.StartDate).When(x => x.StartDate.HasValue && x.EndDate.HasValue)
                .WithMessage("Bitiş tarihi başlangıçtan önce olamaz.");
        }
    }

    public class CreateSiteCommandValidator : SiteInputValidator<CreateSiteCommand>
    {
        public CreateSiteCommandValidator() => RuleFor(x => x.NewCustomerName).MaximumLength(200);
    }
    public class UpdateSiteCommandValidator : SiteInputValidator<UpdateSiteCommand> { }
}
