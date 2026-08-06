using System.Diagnostics;
using System.Net.Http.Json;
using System.Text;
using Amag.Symmetry.Harness.Models;

namespace Amag.Symmetry.Harness.Arms;

public sealed record DirectApiResult(bool Success, string ResponseBody, long LatencyMs, string? ErrorMessage);

/// <summary>
/// Arm A - calls the AMAG.Symmetry.Api endpoint a question's ArmASpec declares, directly, no
/// LLM involved. Its raw response, captured fresh immediately before Arms B/C run the same
/// question, becomes that run's ground truth - handles volatile data (alarms, activity, device
/// status) correctly since all three arms observe the same live moment.
/// </summary>
public sealed class DirectApiRunner
{
    private readonly HttpClient _http;

    public DirectApiRunner(HttpClient http)
    {
        _http = http;
    }

    public async Task<DirectApiResult> RunAsync(Question question, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            using var request = new HttpRequestMessage(new HttpMethod(question.ArmASpec.Method), question.ArmASpec.Path);
            if (question.ArmASpec.Body is { } body)
            {
                request.Content = JsonContent.Create(body);
            }

            using var response = await _http.SendAsync(request, cancellationToken);
            var text = await response.Content.ReadAsStringAsync(cancellationToken);
            stopwatch.Stop();

            if (!response.IsSuccessStatusCode)
            {
                return new DirectApiResult(false, text, stopwatch.ElapsedMilliseconds, $"HTTP {(int)response.StatusCode}: {text}");
            }

            return new DirectApiResult(true, text, stopwatch.ElapsedMilliseconds, null);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            return new DirectApiResult(false, "", stopwatch.ElapsedMilliseconds, ex.Message);
        }
    }
}
