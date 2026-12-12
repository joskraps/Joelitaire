namespace Joelitaire.Foundations.Core;

public sealed class NotFoundException(string message) : Exception(message);
