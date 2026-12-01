using System.Net.Http.Json;

namespace BookShop.Orders.Infrastructure.Acl;

internal sealed class PaymentGatewayAdapter(HttpClient httpClient)
{
    public async Task<ExternalPaymentResponse> AuthorizeAsync(
        ExternalPaymentRequest request,
        CancellationToken cancellationToken)
    {
        using var response = await httpClient.PostAsJsonAsync(
            "payments/authorize",
            request,
            cancellationToken);

        response.EnsureSuccessStatusCode();

        var result = await response.Content
            .ReadFromJsonAsync<ExternalPaymentResponse>(
                cancellationToken: cancellationToken);

        return result ?? throw new InvalidOperationException(
            "Payment gateway returned an empty response.");
    }
}