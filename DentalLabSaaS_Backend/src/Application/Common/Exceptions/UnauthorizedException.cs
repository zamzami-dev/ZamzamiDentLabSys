using System;

namespace Application.Common.Exceptions
{
    /// <summary>
    /// Thrown when the supplied credentials are missing, invalid or belong to a
    /// disabled account. Mapped to HTTP 401 so clients can distinguish an
    /// authentication failure from an authorisation failure (403).
    /// </summary>
    public class UnauthorizedException : Exception
    {
        public UnauthorizedException() : base("Invalid credentials.") { }
        public UnauthorizedException(string message) : base(message) { }
    }
}
