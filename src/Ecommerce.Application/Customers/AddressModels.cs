namespace Ecommerce.Application.Customers;

public sealed record AddressInput(string? Title, string FullName, string Phone, string Country, string City,
    string? Area, string Street, string? Building, string? Floor, string? Apartment, bool IsDefault, int? DeliveryZoneId = null);

public sealed record AddressView(Guid Id, string? Title, string FullName, string Phone, string Country,
    string City, string? Area, string Street, string? Building, string? Floor, string? Apartment,
    bool IsDefault, DateTime CreatedAt, DateTime? UpdatedAt, int? DeliveryZoneId, string? Governorate);
