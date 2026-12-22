using System.Text.Encodings.Web;
using Joelitaire.Foundations.Mailing;
using Mediator;
using Microsoft.AspNetCore.Identity;

namespace Joelitaire.Modules.Accounts;

public sealed class RequestPasswordRecoveryHandler(UserManager<IdentityUser> users, IEmailDelivery mail,
    ILogger<RequestPasswordRecoveryHandler> logger) : ICommandHandler<RequestPasswordRecovery, Unit>
{
    public async ValueTask<Unit> Handle(RequestPasswordRecovery command, CancellationToken cancellation)
    {
        var user = await users.FindByNameAsync(command.Username).ConfigureAwait(false);
        if (user is not { EmailConfirmed: true, Email: not null } ||
            !await users.HasPasswordAsync(user).ConfigureAwait(false))
            return Unit.Value;

        var token = await users.GeneratePasswordResetTokenAsync(user).ConfigureAwait(false);
        var query = QueryString.Create(new Dictionary<string, string?> { ["user"] = user.Id, ["token"] = token });
        var link = HtmlEncoder.Default.Encode(command.Origin.GetLeftPart(UriPartial.Authority) + "/#reset-password" + query);
        try
        {
            await mail.DeliverAsync(new MailMessage(user.Email, "Reset your Joelitaire password",
                $"<p>Use this link within 24 hours to reset your Joelitaire password.</p><p><a href=\"{link}\">Reset password</a></p><p>If you did not request this, you can ignore this email.</p>"),
                cancellation).ConfigureAwait(false);
        }
        catch (Exception error) when (!cancellation.IsCancellationRequested)
        {
            logger.LogWarning("Could not send password recovery for {AccountId} ({ErrorType})", user.Id, error.GetType().Name);
        }

        return Unit.Value;
    }
}
