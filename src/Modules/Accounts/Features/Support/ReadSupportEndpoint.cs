using System.Net.Mail;

namespace Joelitaire.Modules.Accounts;

internal static class ReadSupportEndpoint
{
    internal static IResult Handle(IConfiguration configuration)
    {
        var email = configuration["Support:Email"]?.Trim();
        var operatorName = configuration["Support:OperatorName"]?.Trim();
        return Results.Ok(new
        {
            Email = MailAddress.TryCreate(email, out var address) && address.Address == email ? email : null,
            OperatorName = string.IsNullOrWhiteSpace(operatorName) ? null : operatorName,
        });
    }
}
