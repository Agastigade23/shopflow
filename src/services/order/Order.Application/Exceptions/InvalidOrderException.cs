namespace Order.Application.Exceptions;

public sealed class InvalidOrderException(string message) : Exception(message);
