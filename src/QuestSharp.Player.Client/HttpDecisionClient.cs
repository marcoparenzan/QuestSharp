using System.Net.Http.Json;
using RalfAI.Decisions;

namespace QuestSharp.Player.Client;

/// <summary>The decision model seen from the browser: the server holds the key and makes the call.</summary>
public sealed class HttpDecisionClient(HttpClient http) : IDecisionClient
{
    public async Task<DecisionResult> DecideAsync(DecisionRequest request, CancellationToken ct = default)
    {
        using var response = await http.PostAsJsonAsync("decide", request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<DecisionResult>(ct) ?? throw new InvalidOperationException("Empty answer from the decision model.");
    }
}
