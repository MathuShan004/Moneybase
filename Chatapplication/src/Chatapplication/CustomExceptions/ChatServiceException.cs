namespace Chatapplication.CustomExceptions
{
    public class ChatServiceException : Exception
    {
        public int StatusCode { get; }

        public ChatServiceException(string message, int statusCode = 500) : base(message)
        {
            StatusCode = statusCode;
        }

        public ChatServiceException(string message, Exception innerException, int statusCode = 500)
            : base(message, innerException)
        {
            StatusCode = statusCode;
        }
    }
    public class QueueFullException : ChatServiceException
    {
        public QueueFullException() : base("All chat queues are currently full. Please try again later.", 503)
        {
        }
    }
    public class ChatNotFoundException : ChatServiceException
    {
        public ChatNotFoundException(string chatId)
            : base($"Chat session '{chatId}' was not found.", 404)
        {
        }
    }

    public class InvalidChatRequestException : ChatServiceException
    {
        public InvalidChatRequestException(string message) : base(message, 400)
        {
        }
    }

    public class AgentUnavailableException : ChatServiceException
    {
        public AgentUnavailableException()
            : base("No agents are currently available to handle your request.", 503)
        {
        }
    }
}
