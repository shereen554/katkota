using Ecommerce.Application.Orders;
using Microsoft.Extensions.Logging;

namespace Ecommerce.Infrastructure.Notifications;

/// <summary>
/// Placeholder WhatsApp adapter: logs the message instead of sending it. Replace it with a provider adapter
/// (e.g. Meta WhatsApp Cloud API) once the business WhatsApp account and approved templates exist.
/// The phone number is masked in the log.
/// </summary>
public sealed class LoggingWhatsAppSender(ILogger<LoggingWhatsAppSender> logger) : IWhatsAppSender
{
    public Task SendAsync(string phone, string template, IReadOnlyList<string> parameters, CancellationToken ct)
    {
        var masked = phone.Length > 4 ? new string('*', phone.Length - 4) + phone[^4..] : "****";
        logger.LogInformation("WhatsApp (not sent, no provider configured): to={Phone} template={Template} values={Values}",
            masked, template, string.Join(" | ", parameters));
        return Task.CompletedTask;
    }
}
