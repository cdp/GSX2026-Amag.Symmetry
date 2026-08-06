namespace Amag.Symmetry.Harness.Models;

/// <summary>One (question, arm, run) row - the unit both results.csv and report.md are built from.</summary>
public sealed record ArmResult(
    string QuestionId,
    string ArmName,
    int RunIndex,
    bool Success,
    long LatencyMs,
    long InputTokens,
    long OutputTokens,
    double CostUsd,
    List<string> ToolsCalled,
    double ToolMatchScore,
    double? ParamMatchScore,
    double? AnswerScore,
    string AnswerMethod,
    string? JudgeRationale,
    string FinalAnswerText,
    string? ErrorMessage);
