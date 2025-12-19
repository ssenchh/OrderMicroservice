namespace OrderMicroservice.Exceptions;

public class IdempotencyConflictException : Exception
{
    public IdempotencyConflictException(string message) : base(message) { }
}