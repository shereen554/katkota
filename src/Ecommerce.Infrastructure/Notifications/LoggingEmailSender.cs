using Ecommerce.Application.Identity;
using Microsoft.Extensions.Logging;

namespace Ecommerce.Infrastructure.Notifications;

/// <summary>
/// Placeholder email adapter: logs the message instead of sending it. Replace it with a provider adapter
/// (SMTP, SendGrid, ...) once the business email account exists. The address is masked. The values (such as a
/// password reset code) are logged only when Email:LogMessageValues is true, which must stay off outside Development.
/// </summary>
public sealed class LoggingEmailSender(ILogger<LoggingEmailSender> logger, bool logValues) : IEmailSender
{
    public Task SendAsync(string email, string template, IReadOnlyDictionary<string, string> values, CancellationToken ct)
    {
        var at = email.IndexOf('@');
        var masked = at > 1 ? email[0] + new string('*', at - 1) + email[at..] : "****";
        if (logValues)
            logger.LogWarning("Email (not sent, no provider configured): to={Email} template={Template} values={Values}",
                masked, template, string.Join(" | ", values.Select(x => $"{x.Key}={x.Value}")));
        else
            logger.LogWarning("Email (not sent, no provider configured): to={Email} template={Template}", masked, template);
        return Task.CompletedTask;
    }
}
