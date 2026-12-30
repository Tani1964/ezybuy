namespace ezybuy.services;

public class InsufficientStockException(string productId)
    : Exception($"Not enough stock for product '{productId}'.");
