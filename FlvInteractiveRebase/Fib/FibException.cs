using System;

namespace FlvInteractiveRebase.Fib
{
    internal class FibException : Exception
    {
        public FibException()
        {
        }

        public FibException(string? message) : base(message)
        {
        }

        public FibException(string? message, Exception? innerException) : base(message, innerException)
        {
        }
    }
}
