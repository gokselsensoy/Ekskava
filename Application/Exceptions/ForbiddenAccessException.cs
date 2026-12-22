namespace Application.Exceptions
{
    public class ForbiddenAccessException : Exception
    {
        public ForbiddenAccessException(string message = "Bu işlem için yetkiniz yok.") : base(message) { }
    }

    public class UnauthorizedException : Exception
    {
        public UnauthorizedException(string message = "Oturum açmanız gerekiyor.") : base(message) { }
    }
}
