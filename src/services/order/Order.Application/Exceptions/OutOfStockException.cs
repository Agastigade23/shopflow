namespace Order.Application.Exceptions;

public sealed class OutOfStockException(string message) : Exception(message);
