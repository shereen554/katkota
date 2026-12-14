using Ecommerce.Application.Common;
using Ecommerce.Domain.Customers;
using Ecommerce.Domain.SheinRequests;

namespace Ecommerce.Application.SheinRequests;

public interface ISheinStore
{
    Task<IApplicationTransaction> BeginSerializableAsync(CancellationToken ct);

    Task<IReadOnlyList<SheinCountry>> ListCountriesAsync(bool activeOnly, CancellationToken ct);
    Task<SheinCountry?> FindCountryAsync(int id, bool tracking, CancellationToken ct);
    void AddCountry(SheinCountry country);

    /// <summary>Requests with Country, Images and Batch loaded.</summary>
    Task<SheinRequest?> FindRequestAsync(int id, Guid? customerId, bool tracking, CancellationToken ct);
    /// <summary>A page of requests with Country, Images and Batch (without the batch's other requests).</summary>
    Task<IReadOnlyList<SheinRequest>> ListRequestsAsync(Guid? customerId, SheinRequestFilter filter, int skip, int take, CancellationToken ct);
    /// <summary>Total item quantity of every request in each given batch (for the shipping share per item).</summary>
    Task<IReadOnlyDictionary<int, int>> BatchItemCountsAsync(IReadOnlyCollection<int> batchIds, CancellationToken ct);
    Task<IReadOnlyList<SheinRequest>> FindRequestsAsync(IReadOnlyCollection<int> ids, CancellationToken ct);
    void AddRequest(SheinRequest request);

    /// <summary>Batch with Country and Requests (with their Country, Images) loaded.</summary>
    Task<SheinBatch?> FindBatchAsync(int id, bool tracking, CancellationToken ct);
    Task<IReadOnlyList<SheinBatch>> ListBatchesAsync(int skip, int take, CancellationToken ct);
    void AddBatch(SheinBatch batch);

    Task<Address?> FindAddressAsync(Guid customerId, Guid addressId, CancellationToken ct);
    Task<IReadOnlyDictionary<Guid, string?>> CustomerEmailsAsync(IReadOnlyCollection<Guid> customerIds, CancellationToken ct);

    Task SaveAsync(CancellationToken ct);
}
