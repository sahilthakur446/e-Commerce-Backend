namespace eCommerce.Utilities.Exceptions
{
    public abstract class AppException : Exception
    {
        public int StatusCode { get; }

        protected AppException(string message, int statusCode, Exception? innerException = null)
            : base(message, innerException)
        {
            StatusCode = statusCode;
        }
    }

    public sealed class BadRequestException : AppException
    {
        public BadRequestException(string message, Exception? innerException = null)
            : base(message, 400, innerException) { }
    }

    public sealed class UnauthorizedException : AppException
    {
        public UnauthorizedException(string message, Exception? innerException = null)
            : base(message, 401, innerException) { }
    }

    public sealed class ForbiddenException : AppException
    {
        public ForbiddenException(string message, Exception? innerException = null)
            : base(message, 403, innerException) { }
    }

    public sealed class NotFoundException : AppException
    {
        public NotFoundException(string message, Exception? innerException = null)
            : base(message, 404, innerException) { }
    }

    public sealed class ConflictException : AppException
    {
        public ConflictException(string message, Exception? innerException = null)
            : base(message, 409, innerException) { }
    }
}
