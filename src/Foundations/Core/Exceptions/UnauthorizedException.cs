namespace Joelitaire.Foundations.Core;

public sealed class UnauthorizedException(string message) : Exception(message);
