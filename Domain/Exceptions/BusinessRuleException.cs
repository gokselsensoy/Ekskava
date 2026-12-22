namespace Domain.Exceptions
{
    /// <summary>
    /// Bir iş kuralı ihlal edildiğinde fırlatılır (GlobalExceptionHandlingMiddleware 400 döner).
    /// </summary>
    public class BusinessRuleException : DomainException
    {
        public BusinessRuleException(string message) : base(message) { }
    }

    /// <summary>
    /// Kullanıcının bu işlemi yapmaya yetkisi yok (403).
    /// </summary>
    public class ForbiddenDomainException : DomainException
    {
        public ForbiddenDomainException(string message) : base(message) { }
    }
}
