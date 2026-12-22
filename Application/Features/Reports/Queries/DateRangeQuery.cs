using FluentValidation;

namespace Application.Features.Reports.Queries
{
    public abstract class DateRangeQuery
    {
        public DateOnly From { get; set; }
        public DateOnly To { get; set; }
    }

    public class DateRangeQueryValidator<T> : AbstractValidator<T> where T : DateRangeQuery
    {
        public DateRangeQueryValidator()
        {
            RuleFor(x => x.From).NotEmpty();
            RuleFor(x => x.To).NotEmpty().GreaterThanOrEqualTo(x => x.From).WithMessage("Bitiş tarihi başlangıçtan önce olamaz.");
            RuleFor(x => x).Must(x => x.To.DayNumber - x.From.DayNumber <= 3660).WithName("To").WithMessage("Tarih aralığı en fazla 10 yıl olabilir.");
        }
    }
}
