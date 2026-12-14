using Ecommerce.API.Contracts;
using Ecommerce.Application.Catalog;
using Ecommerce.Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Ecommerce.API.Controllers;

[ApiController]
[Route("api/attributes")]
[Authorize(Policy = "CurrentAdmin")]
public sealed class AttributesController(ProductOptionsService options, IStringLocalizer<SharedResource> text)
    : ApplicationControllerBase(text)
{
    [EndpointSummary("List attributes")]
    [EndpointDescription("List dynamic product attributes such as Color and Size.")]
    [ProducesResponseType(typeof(AttributeView[]), 200)]
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct) => Ok(await options.ListAttributesAsync(ct));

    [EndpointSummary("Get an attribute")]
    [EndpointDescription("Get one dynamic attribute by ID.")]
    [ProducesResponseType(typeof(AttributeView), 200)]
    [HttpGet("{attributeId:guid}")]
    public async Task<IActionResult> Get(Guid attributeId, CancellationToken ct) =>
        await options.GetAttributeAsync(attributeId, ct) is { } value ? Ok(value) :
        FailureResponse(new(FailureKind.NotFound, "attribute_not_found", "AttributeNotFound"));

    [EndpointSummary("Create an attribute")]
    [EndpointDescription("Create a dynamic attribute. Names must be unique.")]
    [ProducesResponseType(typeof(AttributeView), 201)]
    [HttpPost]
    public async Task<IActionResult> Create(AttributeRequest request, CancellationToken ct)
    {
        var result = await options.CreateAttributeAsync(Input(request), ct);
        return result.Error is { } error ? FailureResponse(error) :
            CreatedAtAction(nameof(Get), new { attributeId = result.Value!.Id }, result.Value);
    }

    [EndpointSummary("Update an attribute")]
    [EndpointDescription("Replace an attribute's name, display name, and active state.")]
    [ProducesResponseType(typeof(AttributeView), 200)]
    [HttpPut("{attributeId:guid}")]
    public async Task<IActionResult> Update(Guid attributeId, AttributeRequest request, CancellationToken ct)
    {
        var result = await options.UpdateAttributeAsync(attributeId, Input(request), ct);
        return result.Error is { } error ? FailureResponse(error) : Ok(result.Value);
    }

    [EndpointSummary("Delete an attribute")]
    [EndpointDescription("Soft-delete an attribute only after all its values have been removed.")]
    [ProducesResponseType(204)]
    [HttpDelete("{attributeId:guid}")]
    public async Task<IActionResult> Delete(Guid attributeId, CancellationToken ct)
    {
        var result = await options.DeleteAttributeAsync(attributeId, ct);
        return result.Error is { } error ? FailureResponse(error) : NoContent();
    }

    [EndpointSummary("List attribute values")]
    [EndpointDescription("List the values available for one attribute.")]
    [ProducesResponseType(typeof(AttributeValueView[]), 200)]
    [HttpGet("{attributeId:guid}/values")]
    public async Task<IActionResult> ListValues(Guid attributeId, CancellationToken ct)
    {
        var result = await options.ListValuesAsync(attributeId, ct);
        return result.Error is { } error ? FailureResponse(error) : Ok(result.Value);
    }

    [EndpointSummary("Get an attribute value")]
    [EndpointDescription("Get one value belonging to the specified attribute.")]
    [ProducesResponseType(typeof(AttributeValueView), 200)]
    [HttpGet("{attributeId:guid}/values/{valueId:guid}")]
    public async Task<IActionResult> GetValue(Guid attributeId, Guid valueId, CancellationToken ct)
    {
        var result = await options.GetValueAsync(attributeId, valueId, ct);
        return result.Error is { } error ? FailureResponse(error) : Ok(result.Value);
    }

    [EndpointSummary("Create an attribute value")]
    [EndpointDescription("Add a unique value such as Red to an attribute such as Color.")]
    [ProducesResponseType(typeof(AttributeValueView), 201)]
    [HttpPost("{attributeId:guid}/values")]
    public async Task<IActionResult> CreateValue(Guid attributeId, AttributeValueRequest request, CancellationToken ct)
    {
        var result = await options.CreateValueAsync(attributeId, Input(request), ct);
        return result.Error is { } error ? FailureResponse(error) :
            CreatedAtAction(nameof(GetValue), new { attributeId, valueId = result.Value!.Id }, result.Value);
    }

    [EndpointSummary("Update an attribute value")]
    [EndpointDescription("Replace a value's text and display order.")]
    [ProducesResponseType(typeof(AttributeValueView), 200)]
    [HttpPut("{attributeId:guid}/values/{valueId:guid}")]
    public async Task<IActionResult> UpdateValue(Guid attributeId, Guid valueId, AttributeValueRequest request, CancellationToken ct)
    {
        var result = await options.UpdateValueAsync(attributeId, valueId, Input(request), ct);
        return result.Error is { } error ? FailureResponse(error) : Ok(result.Value);
    }

    [EndpointSummary("Delete an attribute value")]
    [EndpointDescription("Soft-delete a value if no product variant uses it.")]
    [ProducesResponseType(204)]
    [HttpDelete("{attributeId:guid}/values/{valueId:guid}")]
    public async Task<IActionResult> DeleteValue(Guid attributeId, Guid valueId, CancellationToken ct)
    {
        var result = await options.DeleteValueAsync(attributeId, valueId, ct);
        return result.Error is { } error ? FailureResponse(error) : NoContent();
    }

    private static AttributeInput Input(AttributeRequest x) => new(x.Name, x.DisplayName, x.IsActive);
    private static AttributeValueInput Input(AttributeValueRequest x) => new(x.Value, x.SortOrder);
}
