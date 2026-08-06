# Harness billing and scoring reference

## Token use: this coding session vs. the harness's own test calls

These are two separate consumers of Anthropic capacity, and possibly two separate payment paths.

- **The harness's calls** (Arms B/C running Sonnet 5, plus the Haiku 4.5 judge) go through
  `new AnthropicClient()` in the harness's C# code, which reads `ANTHROPIC_API_KEY` from the
  environment and calls the pay-per-token Messages API directly. This draws straight from the
  Anthropic Console credit balance, metered per input/output token at Sonnet 5 / Haiku 4.5 rates.
  This is what hit "credit balance too low" during the first full run (see `results/full-run-v2/`
  history) - it's a plain billing/credits issue, not a harness bug.
- **A Claude Code / VSCode coding session** (e.g. the assistant used to build this harness) is a
  different client - it does not go through the harness's code at all. Claude Code authenticates
  either via a Claude subscription (Pro/Max/Team login) or via an API key, depending on how it was
  set up; that choice isn't visible from inside the harness's code or sandbox.

Why this matters: **if Claude Code is authenticated via the same `ANTHROPIC_API_KEY`** used by the
harness, then a coding session's own reasoning/tool-use tokens draw from the *same* credit pool as
the harness's test calls - the two compete for the same balance, and a long coding session could
contribute to a harness run hitting a billing wall. If Claude Code instead runs on a subscription
plan, it's a separate meter with its own included-usage/overage terms, unrelated to the harness's
pay-per-token spend.

To check which applies: `claude.ai` -> account/billing settings (subscription) vs.
`console.anthropic.com` -> Usage (API key spend - the same place the harness's own cost shows up).

## RAG comparison scoring method

Three grading tiers, all in `Grading/AnswerJudge.cs`, chosen per-question by what each question
declares in `Questions/questions.json`:

1. **Deterministic** (cheapest, exact) - used when a question sets `answerCheckField` (e.g.
   `"$.length"`, `"$.username"`). A tiny JSON-path evaluator pulls that value straight out of Arm
   A's live ground truth, then checks whether that exact value appears as a substring in the
   candidate's final answer text. Binary: 2.0 if found, 0.0 if not. No LLM involved.
   (E.g. Q01, Q07, Q08.)

2. **LLM-judge against ground truth** - used when there's no `answerCheckField` but real ground
   truth exists. Claude Haiku 4.5 - deliberately a different, cheaper model than the Sonnet 5
   being tested, kept off the "hot path" so its own tokens/latency never fold into what's being
   measured, and so an arm never grades its own work - is given Arm A's raw ground-truth JSON
   (capped at 150,000 chars) plus the candidate's answer, and scores:
   - 2 = fully correct and consistent with the ground truth
   - 1 = partially correct, or correct but incomplete/vague
   - 0 = wrong, hallucinated, or contradicts the ground truth

   with a one-line rationale.

3. **Rubric-based LLM-judge** - used only for "no single right answer" documentation/knowledge
   questions (currently Q16, Q17) where Arm A's ground truth is a meaningless placeholder (there's
   no REST call that proves correctness for e.g. "how do I know an import succeeded"). Instead of
   comparing to ground truth, Haiku 4.5 grades against a plain-English `judgeRubric` written per
   question describing what a good answer covers, with an explicit bar for citing the specific
   RAG-sourced fact to earn the top score rather than just generic caution. Same 0/1/2 scale.

Separately, **tool-match** is its own metric (`Grading/ToolMatchScorer.cs`) - an exact-set
comparison between a question's declared `expectedTools` and what the model actually called,
independent of whether the final answer text was any good.

### Known limitation

The LLM-judge tiers are inherently somewhat noisy/subjective on a 3-point scale, and can be
corrupted by unrelated harness issues rather than reflecting a real quality difference. Confirmed
live: Q05's initial "no-RAG beat RAG" result (1.6 vs 1.2 avg) turned out to be an artifact of
`McpToolUseRunner`'s old `MaxTokens = 1024` cap cutting answers off mid-sentence on data-heavy
questions (Q02/Q03/Q05/Q14/Q15 were all landing at ~1024-1300 output tokens across every run, both
arms) - the judge was effectively scoring "did the model finish before running out of tokens," not
answer quality. Fixed by raising `MaxTokens` to 4096 and re-running the affected questions (see
`Program.cs`'s `resume`/`merge` subcommands for how a targeted re-run gets spliced back into an
existing results set). Treat individual question scores as directional, not gospel, especially
with only 5 samples per arm.
