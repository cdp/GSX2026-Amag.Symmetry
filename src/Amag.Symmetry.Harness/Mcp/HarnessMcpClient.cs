using Microsoft.Extensions.Logging;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace Amag.Symmetry.Harness.Mcp;

/// <summary>
/// Spawns the real, already-built Amag.Symmetry.Mcp.exe over stdio and talks the actual MCP
/// protocol to it - deliberately not a REST-level reimplementation of its tools. The whole point
/// of this harness is measuring tool-selection accuracy against the ACTUAL production tool
/// descriptions; a hand-copied reimplementation would silently drift from Tools/*.cs on every
/// future edit to the real server.
///
/// The safety gate (blocking the 6 mutating tools) lives INSIDE CallToolAsync, not as a separate
/// wrapper a caller could forget to apply - this is the one and only call path Arms B/C use to
/// execute a tool, so the guard is structurally impossible to bypass.
/// </summary>
public sealed class HarnessMcpClient : IAsyncDisposable
{
    // Matches the 6 mutating tool names from src/Amag.Symmetry.Mcp/Tools/DeviceCommandTools.cs
    // and CardHolderMutationTools.cs - never executed by this harness regardless of what an LLM
    // arm decides to call, since this points at a live production access-control system.
    private static readonly HashSet<string> MutatingToolNames = new(StringComparer.Ordinal)
    {
        "grant_door_access", "set_card_active", "add_cardholder", "add_card", "grant_card_access", "remove_card_access",
    };

    private readonly McpClient _client;
    private readonly ILogger _logger;

    private HarnessMcpClient(McpClient client, ILogger logger)
    {
        _client = client;
        _logger = logger;
    }

    public static async Task<HarnessMcpClient> StartAsync(string mcpExePath, string apiBaseUrl, ILogger logger, CancellationToken cancellationToken)
    {
        if (!File.Exists(mcpExePath))
        {
            throw new FileNotFoundException($"Amag.Symmetry.Mcp.exe not found at {mcpExePath} - build it first: dotnet build src\\Amag.Symmetry.Mcp", mcpExePath);
        }

        var transport = new StdioClientTransport(new StdioClientTransportOptions
        {
            Name = "amag-symmetry-harness",
            Command = mcpExePath,
            Arguments = [],
            EnvironmentVariables = new Dictionary<string, string?> { ["AMAG_API_BASE_URL"] = apiBaseUrl },
        });

        var client = await McpClient.CreateAsync(transport, cancellationToken: cancellationToken);
        return new HarnessMcpClient(client, logger);
    }

    public async Task<IList<McpClientTool>> ListToolsAsync(CancellationToken cancellationToken) =>
        await _client.ListToolsAsync(cancellationToken: cancellationToken);

    /// <summary>Result of one tool call: whether it actually executed, its text content, and whether the safety guard blocked it.</summary>
    public async Task<(bool Success, string ResultText, bool Blocked)> CallToolAsync(string toolName, IReadOnlyDictionary<string, object?> arguments, CancellationToken cancellationToken)
    {
        if (MutatingToolNames.Contains(toolName))
        {
            var argsDescription = string.Join(", ", arguments.Select(a => $"{a.Key}={a.Value}"));
            _logger.LogWarning("BLOCKED mutating tool call: {Tool}({Args}) - the eval harness never executes mutating tools against a live production system.", toolName, argsDescription);
            return (false, "[Blocked by eval harness safety guard: this is a mutating tool and this harness never executes mutating tools against the live system.]", true);
        }

        var result = await _client.CallToolAsync(toolName, arguments, cancellationToken: cancellationToken);
        var text = string.Join("\n", result.Content.OfType<TextContentBlock>().Select(b => b.Text));
        return (result.IsError != true, text, false);
    }

    public async ValueTask DisposeAsync() => await _client.DisposeAsync();
}
