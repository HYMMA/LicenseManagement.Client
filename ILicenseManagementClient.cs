using LicenseManagement.Client.Models;
using LicenseManagement.Client.Requests;

namespace LicenseManagement.Client;

/// <summary>
/// Client interface for the License Management API.
/// </summary>
/// <remarks>
/// All non-success HTTP responses throw <see cref="Exceptions.LicenseManagementException"/>.
/// The exception's <c>StatusCode</c>, <c>ResponseContent</c>, and <c>CorrelationId</c> properties
/// can be used for diagnostics and support escalation.
///
/// On 429 Too Many Requests the API returns a <c>Retry-After</c> header in seconds; callers should
/// configure a Polly retry policy on the registered <see cref="System.Net.Http.HttpClient"/> that
/// honours it. See <see cref="Extensions.ServiceCollectionExtensions"/>.
///
/// Methods that create resources accept an optional idempotency key. Supplying a stable key
/// (stored alongside the operation in the caller's database) ensures that a retried request after
/// a transient failure produces the same result rather than a duplicate.
/// </remarks>
public interface ILicenseManagementClient
{
    #region Licenses

    /// <summary>
    /// Gets a license by product and computer.
    /// </summary>
    /// <param name="productId">The product ID (ULID with PRD_ prefix).</param>
    /// <param name="computerId">The computer ID (ULID with PC_ prefix).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The license if found.</returns>
    /// <exception cref="Exceptions.LicenseManagementException">Thrown when the API returns a non-success status (including 404).</exception>
    Task<License?> GetLicenseAsync(string productId, string computerId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a computer's signed license file in the format its software reads, to hand to a computer without internet access.
    /// </summary>
    /// <param name="productId">The product ID (ULID with PRD_ prefix).</param>
    /// <param name="computerId">The computer ID (ULID with PC_ prefix).</param>
    /// <param name="format">The format to sign the license in.</param>
    /// <param name="validDays">How many days the file works; the product's policy can shorten it. Null leaves it to the server.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The file's text exactly as the server signed it. Save it unchanged: the signature covers it.</returns>
    /// <exception cref="Exceptions.LicenseManagementException">Thrown when the API returns a non-success status (including 404), or anything but a license in <paramref name="format"/>.</exception>
    Task<string> GetSignedLicenseAsync(string productId, string computerId, SignedLicenseFormat format, int? validDays = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new trial license.
    /// </summary>
    /// <param name="request">The license creation request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The created license.</returns>
    Task<License> CreateLicenseAsync(CreateLicenseRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new trial license with an idempotency key. Repeated calls with the same key
    /// (within the server's idempotency window) replay the original response instead of creating
    /// a duplicate.
    /// </summary>
    Task<License> CreateLicenseAsync(CreateLicenseRequest request, string? idempotencyKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates a license (attach or detach a receipt).
    /// </summary>
    /// <param name="request">The license update request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task UpdateLicenseAsync(UpdateLicenseRequest request, CancellationToken cancellationToken = default);

    #endregion

    #region Receipts

    /// <summary>
    /// Gets a receipt by code.
    /// </summary>
    /// <param name="code">The receipt code.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The receipt.</returns>
    /// <exception cref="Exceptions.LicenseManagementException">Thrown when the API returns a non-success status (including 404).</exception>
    Task<Receipt?> GetReceiptAsync(string code, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new receipt.
    /// </summary>
    /// <param name="request">The receipt creation request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The created receipt.</returns>
    Task<Receipt> CreateReceiptAsync(CreateReceiptRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new receipt with an idempotency key. Repeated calls with the same key replay the
    /// original response.
    /// </summary>
    Task<Receipt> CreateReceiptAsync(CreateReceiptRequest request, string? idempotencyKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an existing receipt.
    /// </summary>
    /// <param name="request">The receipt update request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task UpdateReceiptAsync(UpdateReceiptRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Generates a receipt code for a product and email combination.
    /// </summary>
    /// <param name="productName">The product name.</param>
    /// <param name="email">The buyer's email address.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The generated receipt code.</returns>
    Task<string> GenerateReceiptCodeAsync(string productName, string email, CancellationToken cancellationToken = default);

    /// <summary>
    /// Atomically rotates a receipt's code on the server. The existing receipt is voided and a
    /// replacement is inserted inside a single transaction, so a partial failure cannot leave the
    /// buyer without seats.
    /// </summary>
    /// <param name="code">The current receipt code to rotate.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The new receipt code.</returns>
    /// <exception cref="Exceptions.LicenseManagementException">Thrown when the receipt is not found or the operation fails.</exception>
    Task<string> ResetReceiptCodeAsync(string code, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all receipts for a buyer and product combination.
    /// </summary>
    /// <param name="buyerEmail">The buyer's email address.</param>
    /// <param name="productId">The product ID (ULID with PRD_ prefix).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A list of receipts, or empty if none found.</returns>
    Task<IEnumerable<Receipt>> GetReceiptsAsync(string buyerEmail, string productId, CancellationToken cancellationToken = default);

    #endregion

    #region Products

    /// <summary>
    /// Gets a product by ID.
    /// </summary>
    /// <param name="productId">The product ID (ULID with PRD_ prefix).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The product.</returns>
    /// <exception cref="Exceptions.LicenseManagementException">Thrown when the API returns a non-success status (including 404).</exception>
    Task<Product?> GetProductAsync(string productId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all products for the vendor.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A list of products.</returns>
    Task<IEnumerable<Product>> GetProductsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new product.
    /// </summary>
    /// <param name="request">The product creation request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The created product.</returns>
    Task<Product> CreateProductAsync(CreateProductRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new product with an idempotency key. Repeated calls with the same key replay the
    /// original response.
    /// </summary>
    Task<Product> CreateProductAsync(CreateProductRequest request, string? idempotencyKey, CancellationToken cancellationToken = default);

    #endregion

    #region Computers

    /// <summary>
    /// Gets a computer by device identifier.
    /// </summary>
    /// <param name="macAddress">The device identifier (typically MAC address or hardware ID).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The computer.</returns>
    /// <exception cref="Exceptions.LicenseManagementException">Thrown when the API returns a non-success status (including 404).</exception>
    Task<Computer?> GetComputerAsync(string macAddress, CancellationToken cancellationToken = default);

    /// <summary>
    /// Registers a new computer.
    /// </summary>
    /// <param name="request">The computer registration request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The registered computer.</returns>
    Task<Computer> RegisterComputerAsync(RegisterComputerRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Registers a new computer with an idempotency key. Repeated calls with the same key replay
    /// the original response.
    /// </summary>
    Task<Computer> RegisterComputerAsync(RegisterComputerRequest request, string? idempotencyKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all computers registered to a receipt.
    /// </summary>
    /// <param name="receiptCode">The receipt code.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A list of computers.</returns>
    Task<IEnumerable<Computer>> GetComputersAsync(string receiptCode, CancellationToken cancellationToken = default);

    #endregion

    #region Signing Keys

    /// <summary>
    /// Gets the vendor's public signing key.
    /// </summary>
    /// <param name="format">The key format: "xml" or "pem". Default is "xml".</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The public key in the requested format.</returns>
    Task<string> GetPublicKeyAsync(string format = "xml", CancellationToken cancellationToken = default);

    #endregion

    #region Webhooks

    /// <summary>
    /// Gets all webhooks for the vendor.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A list of webhooks.</returns>
    Task<IEnumerable<Webhook>> GetWebhooksAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a webhook by ID. Returns <c>null</c> when the webhook does not exist (404).
    /// </summary>
    /// <param name="webhookId">The webhook ID (ULID).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The webhook if found, null otherwise.</returns>
    Task<Webhook?> GetWebhookAsync(string webhookId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new webhook.
    /// </summary>
    /// <param name="request">The webhook creation request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The created webhook including the signing secret.</returns>
    Task<WebhookCreated> CreateWebhookAsync(CreateWebhookRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new webhook with an idempotency key. Repeated calls with the same key replay the
    /// original response.
    /// </summary>
    Task<WebhookCreated> CreateWebhookAsync(CreateWebhookRequest request, string? idempotencyKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates a webhook.
    /// </summary>
    /// <param name="webhookId">The webhook ID (ULID).</param>
    /// <param name="request">The webhook update request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task UpdateWebhookAsync(string webhookId, UpdateWebhookRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a webhook.
    /// </summary>
    /// <param name="webhookId">The webhook ID (ULID).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task DeleteWebhookAsync(string webhookId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Rotates the webhook secret.
    /// </summary>
    /// <param name="webhookId">The webhook ID (ULID).</param>
    /// <param name="immediateRotation">If true, immediately invalidate the old secret.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The new secret information.</returns>
    Task<WebhookSecretRotated> RotateWebhookSecretAsync(string webhookId, bool immediateRotation = false, CancellationToken cancellationToken = default);

    /// <summary>
    /// Completes secret rotation by removing the old secret.
    /// </summary>
    /// <param name="webhookId">The webhook ID (ULID).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task CompleteSecretRotationAsync(string webhookId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets webhook delivery history.
    /// </summary>
    /// <param name="webhookId">The webhook ID (ULID).</param>
    /// <param name="limit">Maximum number of deliveries to return (default 50).</param>
    /// <param name="offset">Offset for pagination (default 0).</param>
    /// <param name="status">Optional status filter (pending, success, failed, retrying, dead_letter).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A list of webhook deliveries.</returns>
    Task<IEnumerable<WebhookDelivery>> GetWebhookDeliveriesAsync(string webhookId, int limit = 50, int offset = 0, string? status = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a specific webhook delivery. Returns <c>null</c> when the delivery does not exist (404).
    /// </summary>
    /// <param name="webhookId">The webhook ID (ULID).</param>
    /// <param name="deliveryId">The delivery ID (ULID).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The delivery details, or null if not found.</returns>
    Task<WebhookDeliveryDetail?> GetWebhookDeliveryAsync(string webhookId, string deliveryId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Replays a failed webhook delivery.
    /// </summary>
    /// <param name="webhookId">The webhook ID (ULID).</param>
    /// <param name="deliveryId">The delivery ID (ULID).</param>
    /// <param name="targetUrl">Optional override URL for the replay.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The replay delivery result.</returns>
    Task<WebhookDelivery> ReplayWebhookDeliveryAsync(string webhookId, string deliveryId, string? targetUrl = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets webhook health status.
    /// </summary>
    /// <param name="webhookId">The webhook ID (ULID).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The webhook health status.</returns>
    Task<WebhookHealth> GetWebhookHealthAsync(string webhookId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets webhook delivery statistics.
    /// </summary>
    /// <param name="webhookId">The webhook ID (ULID).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The webhook statistics.</returns>
    Task<WebhookStats> GetWebhookStatsAsync(string webhookId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets available webhook event types.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The available event types.</returns>
    Task<WebhookEventTypes> GetWebhookEventTypesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends a test webhook to the specified endpoint.
    /// </summary>
    /// <param name="webhookId">The webhook ID (ULID).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task TestWebhookAsync(string webhookId, CancellationToken cancellationToken = default);

    #endregion
}
