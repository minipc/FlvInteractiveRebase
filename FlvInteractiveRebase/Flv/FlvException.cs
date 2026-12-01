using System;

namespace FlvInteractiveRebase.Flv
{
    internal class FlvException : Exception
    {
        public FlvException()
        {
        }

        public FlvException(string? message) : base(message)
        {
        }

        public FlvException(string? message, Exception? innerException) : base(message, innerException)
        {
        }
    }
}
