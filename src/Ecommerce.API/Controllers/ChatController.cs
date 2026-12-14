using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Ecommerce.API.Contracts;
using Ecommerce.Application.Chat;
using Ecommerce.Application.Common;
using Ecommerce.Application.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Ecommerce.API.Contracts
{
    public sealed class ChatMessageRequest
    {
        [Description("Message text, up to 2000 characters. Text or imageUrl (or both) is required.")]
        [StringLength(2000, ErrorMessage = "ChatMessageInvalid")]
        public string? Text { get; set; }

        [Description("Optional https image link (no upload yet).")]
        [StringLength(2000, ErrorMessage = "ChatImageUrlInvalid")]
        public string? ImageUrl { get; set; }
    }
}

namespace Ecommerce.API.Controllers
{
    internal static class ChatPaging
    {
        public const string Description =
            "Without after/before: the newest messages (up to take, default 50), oldest first. Poll with after = the newest createdAt you have " +
            "to get only new messages; load older ones with before = the oldest createdAt you have. Opening the thread marks it read. " +
            "conversationId is null until the first message.";

        public static bool Invalid(int take) => take is < 1 or > 100;
    }

    /// <summary>The signed-in Customer's chats: one per Order and one per SHEIN request.</summary>
    [ApiController]
    [Authorize(Policy = "CurrentCustomer")]
    public sealed class CustomerChatController(ChatService chat, AccountService accounts, IStringLocalizer<SharedResource> text)
        : ApplicationControllerBase(text)
    {
        [HttpGet("api/orders/{orderId:guid}/messages")]
        [EndpointSummary("Chat of one of my Orders")]
        [EndpointDescription(ChatPaging.Description)]
        [ProducesResponseType(typeof(ChatThreadView), 200)]
        [ProducesResponseType(typeof(ApiErrorResponse), 404)]
        public Task<IActionResult> OrderThread(Guid orderId, [FromQuery] DateTimeOffset? after, [FromQuery] DateTimeOffset? before,
            [FromQuery] int take = 50, CancellationToken ct = default) =>
            Thread(ChatTargetKey.ForOrder(orderId), after, before, take, ct);

        [HttpPost("api/orders/{orderId:guid}/messages")]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting(Ecommerce.API.Security.RequestLimits.Chat)]
        [ProducesResponseType(typeof(ApiErrorResponse), 429)]
        [EndpointSummary("Send a message about one of my Orders")]
        [EndpointDescription("Errors: 400 invalid_message (empty or too long), 400 invalid_image_url (https only), 404 order_not_found, 409 conversation_closed.")]
        [ProducesResponseType(typeof(ChatMessageView), 200)]
        [ProducesResponseType(typeof(ApiErrorResponse), 400)]
        [ProducesResponseType(typeof(ApiErrorResponse), 409)]
        public Task<IActionResult> OrderSend(Guid orderId, ChatMessageRequest x, CancellationToken ct) =>
            Send(ChatTargetKey.ForOrder(orderId), x, ct);

        [HttpGet("api/shein/requests/{requestId:int}/messages")]
        [EndpointSummary("Chat of one of my SHEIN requests")]
        [EndpointDescription(ChatPaging.Description + " Quote cards (kind SheinQuote) show quoteUnitPrice, quoteTotal, quoteDeposit and quoteExpiresAt; accept or reject the latest quote with POST /api/shein/requests/{id}/accept or /reject.")]
        [ProducesResponseType(typeof(ChatThreadView), 200)]
        [ProducesResponseType(typeof(ApiErrorResponse), 404)]
        public Task<IActionResult> SheinThread(int requestId, [FromQuery] DateTimeOffset? after, [FromQuery] DateTimeOffset? before,
            [FromQuery] int take = 50, CancellationToken ct = default) =>
            Thread(ChatTargetKey.ForShein(requestId), after, before, take, ct);

        [HttpPost("api/shein/requests/{requestId:int}/messages")]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting(Ecommerce.API.Security.RequestLimits.Chat)]
        [ProducesResponseType(typeof(ApiErrorResponse), 429)]
        [EndpointSummary("Send a message about one of my SHEIN requests")]
        [ProducesResponseType(typeof(ChatMessageView), 200)]
        [ProducesResponseType(typeof(ApiErrorResponse), 400)]
        [ProducesResponseType(typeof(ApiErrorResponse), 409)]
        public Task<IActionResult> SheinSend(int requestId, ChatMessageRequest x, CancellationToken ct) =>
            Send(ChatTargetKey.ForShein(requestId), x, ct);

        [HttpGet("api/conversations")]
        [EndpointSummary("My conversations")]
        [EndpointDescription("Newest activity first, with unreadCount (Admin and system messages I have not read).")]
        [ProducesResponseType(typeof(ConversationSummaryView[]), 200)]
        public async Task<IActionResult> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        {
            if (await accounts.CurrentCustomerIdAsync(User) is not { } userId) return Forbid();
            if (Paging.Invalid(page, pageSize)) return Errors.ApiErrors.Result(HttpContext, 400, "invalid_pagination", "InvalidPagination");
            return Ok(await chat.ListAsync(userId, new(false, null, null), (page - 1) * pageSize, pageSize, ct));
        }

        [HttpGet("api/conversations/unread-count")]
        [EndpointSummary("Number of unread chat messages for me")]
        [ProducesResponseType(typeof(int), 200)]
        public async Task<IActionResult> Unread(CancellationToken ct) =>
            await accounts.CurrentCustomerIdAsync(User) is { } userId ? Ok(await chat.UnreadCountAsync(userId, ct)) : Forbid();

        private async Task<IActionResult> Thread(ChatTargetKey key, DateTimeOffset? after, DateTimeOffset? before, int take, CancellationToken ct)
        {
            if (await accounts.CurrentCustomerIdAsync(User) is not { } userId) return Forbid();
            if (ChatPaging.Invalid(take)) return Errors.ApiErrors.Result(HttpContext, 400, "invalid_pagination", "InvalidPagination");
            return Respond(await chat.GetThreadAsync(key, userId, after?.UtcDateTime, before?.UtcDateTime, take, ct));
        }

        private async Task<IActionResult> Send(ChatTargetKey key, ChatMessageRequest x, CancellationToken ct)
        {
            if (await accounts.CurrentCustomerIdAsync(User) is not { } userId) return Forbid();
            return Respond(await chat.SendAsync(key, userId, userId, x.Text, x.ImageUrl, ct));
        }

        private IActionResult Respond<T>(Outcome<T> result) => result.Error is { } error ? FailureResponse(error) : Ok(result.Value);
    }

    /// <summary>Admin chat inbox and replies. Any Admin can answer; reading marks the conversation read for all Admins.</summary>
    [ApiController]
    [Authorize(Policy = "CurrentAdmin")]
    public sealed class AdminChatController(ChatService chat, AccountService accounts, IStringLocalizer<SharedResource> text)
        : ApplicationControllerBase(text)
    {
        [HttpGet("api/admin/conversations")]
        [EndpointSummary("Chat inbox")]
        [EndpointDescription("Newest activity first. needsReply=true: open conversations whose last message is from the Customer. closed: true/false. search: order number or SHEIN-<id>. unreadCount = Customer messages no Admin has read.")]
        [ProducesResponseType(typeof(ConversationSummaryView[]), 200)]
        public async Task<IActionResult> List([FromQuery] bool needsReply = false, [FromQuery] bool? closed = null,
            [FromQuery] string? search = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        {
            if (Paging.Invalid(page, pageSize)) return Errors.ApiErrors.Result(HttpContext, 400, "invalid_pagination", "InvalidPagination");
            return Ok(await chat.ListAsync(null, new(needsReply, closed, search?.Trim()), (page - 1) * pageSize, pageSize, ct));
        }

        [HttpGet("api/admin/conversations/unread-count")]
        [EndpointSummary("Customer messages no Admin has read")]
        [ProducesResponseType(typeof(int), 200)]
        public async Task<IActionResult> Unread(CancellationToken ct) => Ok(await chat.UnreadCountAsync(null, ct));

        [HttpGet("api/admin/orders/{orderId:guid}/messages")]
        [EndpointSummary("Chat of an Order")]
        [EndpointDescription(ChatPaging.Description)]
        [ProducesResponseType(typeof(ChatThreadView), 200)]
        [ProducesResponseType(typeof(ApiErrorResponse), 404)]
        public Task<IActionResult> OrderThread(Guid orderId, [FromQuery] DateTimeOffset? after, [FromQuery] DateTimeOffset? before,
            [FromQuery] int take = 50, CancellationToken ct = default) =>
            Thread(ChatTargetKey.ForOrder(orderId), after, before, take, ct);

        [HttpPost("api/admin/orders/{orderId:guid}/messages")]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting(Ecommerce.API.Security.RequestLimits.Chat)]
        [ProducesResponseType(typeof(ApiErrorResponse), 429)]
        [EndpointSummary("Reply about an Order")]
        [EndpointDescription("Also starts the conversation when the Customer has not written yet. 409 conversation_closed when closed.")]
        [ProducesResponseType(typeof(ChatMessageView), 200)]
        [ProducesResponseType(typeof(ApiErrorResponse), 400)]
        [ProducesResponseType(typeof(ApiErrorResponse), 409)]
        public Task<IActionResult> OrderSend(Guid orderId, ChatMessageRequest x, CancellationToken ct) =>
            Send(ChatTargetKey.ForOrder(orderId), x, ct);

        [HttpGet("api/admin/shein/requests/{requestId:int}/messages")]
        [EndpointSummary("Chat of a SHEIN request")]
        [EndpointDescription(ChatPaging.Description + " Sending a quote (PUT .../quote) adds a SheinQuote card automatically.")]
        [ProducesResponseType(typeof(ChatThreadView), 200)]
        [ProducesResponseType(typeof(ApiErrorResponse), 404)]
        public Task<IActionResult> SheinThread(int requestId, [FromQuery] DateTimeOffset? after, [FromQuery] DateTimeOffset? before,
            [FromQuery] int take = 50, CancellationToken ct = default) =>
            Thread(ChatTargetKey.ForShein(requestId), after, before, take, ct);

        [HttpPost("api/admin/shein/requests/{requestId:int}/messages")]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting(Ecommerce.API.Security.RequestLimits.Chat)]
        [ProducesResponseType(typeof(ApiErrorResponse), 429)]
        [EndpointSummary("Reply about a SHEIN request")]
        [ProducesResponseType(typeof(ChatMessageView), 200)]
        [ProducesResponseType(typeof(ApiErrorResponse), 400)]
        [ProducesResponseType(typeof(ApiErrorResponse), 409)]
        public Task<IActionResult> SheinSend(int requestId, ChatMessageRequest x, CancellationToken ct) =>
            Send(ChatTargetKey.ForShein(requestId), x, ct);

        [HttpPost("api/admin/conversations/{conversationId:guid}/close")]
        [EndpointSummary("Close a conversation (read-only)")]
        [EndpointDescription("Both sides can still read it but cannot send (409 conversation_closed). Reopen with .../reopen.")]
        [ProducesResponseType(typeof(ConversationSummaryView), 200)]
        [ProducesResponseType(typeof(ApiErrorResponse), 404)]
        public async Task<IActionResult> Close(Guid conversationId, CancellationToken ct) =>
            Respond(await chat.SetClosedAsync(conversationId, true, ct));

        [HttpPost("api/admin/conversations/{conversationId:guid}/reopen")]
        [EndpointSummary("Reopen a closed conversation")]
        [ProducesResponseType(typeof(ConversationSummaryView), 200)]
        [ProducesResponseType(typeof(ApiErrorResponse), 404)]
        public async Task<IActionResult> Reopen(Guid conversationId, CancellationToken ct) =>
            Respond(await chat.SetClosedAsync(conversationId, false, ct));

        private async Task<IActionResult> Thread(ChatTargetKey key, DateTimeOffset? after, DateTimeOffset? before, int take, CancellationToken ct)
        {
            if (ChatPaging.Invalid(take)) return Errors.ApiErrors.Result(HttpContext, 400, "invalid_pagination", "InvalidPagination");
            return Respond(await chat.GetThreadAsync(key, null, after?.UtcDateTime, before?.UtcDateTime, take, ct));
        }

        private async Task<IActionResult> Send(ChatTargetKey key, ChatMessageRequest x, CancellationToken ct)
        {
            if (await accounts.CurrentUserIdAsync(User) is not { } adminId) return Forbid();
            return Respond(await chat.SendAsync(key, null, adminId, x.Text, x.ImageUrl, ct));
        }

        private IActionResult Respond<T>(Outcome<T> result) => result.Error is { } error ? FailureResponse(error) : Ok(result.Value);
    }
}
