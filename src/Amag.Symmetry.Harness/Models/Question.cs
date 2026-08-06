using System.Text.Json;

namespace Amag.Symmetry.Harness.Models;

public sealed record ArmASpec(string Method, string Path, JsonElement? Body);

public sealed record Question(
    string Id,
    string Text,
    ArmASpec ArmASpec,
    List<string> ExpectedTools,
    Dictionary<string, string>? KeyParams,
    string? AnswerCheckField,
    string Difficulty,
    string? Notes,
    // For "no single right answer" documentation/knowledge questions (e.g. Q16/Q17) where Arm A's
    // spec is a placeholder with no real ground truth - a plain-English description of what a
    // good answer should cover, judged on its own merits instead of "consistent with the JSON
    // below" (which produced false 0 scores for genuinely good answers when the ground truth was
    // irrelevant - confirmed live on Q17).
    string? JudgeRubric = null);
