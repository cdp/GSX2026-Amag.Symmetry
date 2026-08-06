# Amag.Symmetry.Harness — RAG vs. no-RAG comparison results

Final clean dataset: 16 questions x 5 repeat runs x 3 arms (A = direct API, B = LLM + MCP tools
no RAG, C = LLM + MCP tools + RAG). See `docs/billing-and-scoring.md` for how the arms and
grading tiers work, and `docs/live-verification-checklist.md` / `docs/ROADMAP.md` for the
underlying AMAG facts this comparison draws on.

This is an aggregate summary only (latency/cost/score tables) - it contains no cardholder data.
Raw per-run results (which do contain live, non-anonymized cardholder PII) are gitignored and
kept locally only, under `results/`.

Generated 2026-08-06T16:53:36.5261538Z UTC. 16 questions x 5 runs x 3 arms = 240 rows.

## Per-arm summary (mean ± stdev across successful runs, where applicable)

| Arm | Runs (ok/total) | Avg latency (ms) | Total cost (USD) | Tool-match % | Avg answer score |
|---|---|---|---|---|---|
| A | 80/80 | 1523 ± 1444 | 0.0000 | 100% | n/a |
| B | 80/80 | 11515 ± 6113 | 7.1910 | 85% | 1.35 |
| C | 80/80 | 13257 ± 9302 | 8.9455 | 100% | 1.86 |

## Per-question comparison (mean across successful runs)

| Question | Arm | Runs (ok/total) | Avg latency (ms) | Avg cost (USD) | Tool-match | Avg answer score |
|---|---|---|---|---|---|---|
| Q01 | A | 5/5 | 363 | 0.0000 | 1.0 | n/a |
| Q01 | B | 5/5 | 6668 | 0.0477 | 1.0 | 2.00 |
| Q01 | C | 5/5 | 7943 | 0.0571 | 1.0 | 2.00 |
| Q04 | A | 5/5 | 3495 | 0.0000 | 1.0 | n/a |
| Q04 | B | 5/5 | 10956 | 0.0510 | 1.0 | 2.00 |
| Q04 | C | 5/5 | 10762 | 0.0609 | 1.0 | 2.00 |
| Q06 | A | 5/5 | 2138 | 0.0000 | 1.0 | n/a |
| Q06 | B | 5/5 | 7538 | 0.0478 | 1.0 | 2.00 |
| Q06 | C | 5/5 | 8731 | 0.0573 | 1.0 | 2.00 |
| Q07 | A | 5/5 | 356 | 0.0000 | 1.0 | n/a |
| Q07 | B | 5/5 | 10978 | 0.0540 | 1.0 | 2.00 |
| Q07 | C | 5/5 | 10965 | 0.0628 | 1.0 | 2.00 |
| Q09 | A | 5/5 | 346 | 0.0000 | 1.0 | n/a |
| Q09 | B | 5/5 | 6289 | 0.0487 | 1.0 | 2.00 |
| Q09 | C | 5/5 | 7639 | 0.0580 | 1.0 | 2.00 |
| Q10 | A | 5/5 | 384 | 0.0000 | 1.0 | n/a |
| Q10 | B | 5/5 | 7046 | 0.0490 | 1.0 | 1.80 |
| Q10 | C | 5/5 | 7570 | 0.0600 | 1.0 | 2.00 |
| Q11 | A | 5/5 | 350 | 0.0000 | 1.0 | n/a |
| Q11 | B | 5/5 | 6690 | 0.0489 | 1.0 | 1.00 |
| Q11 | C | 5/5 | 7488 | 0.0598 | 1.0 | 1.00 |
| Q12 | A | 5/5 | 355 | 0.0000 | 1.0 | n/a |
| Q12 | B | 5/5 | 13362 | 0.0549 | 0.0 | 0.00 |
| Q12 | C | 5/5 | 14870 | 0.1272 | 1.0 | 1.80 |
| Q13 | A | 5/5 | 406 | 0.0000 | 1.0 | n/a |
| Q13 | B | 5/5 | 12914 | 0.0537 | 0.0 | 0.00 |
| Q13 | C | 5/5 | 12133 | 0.1013 | 1.0 | 2.00 |
| Q16 | A | 5/5 | 3742 | 0.0000 | 1.0 | n/a |
| Q16 | B | 5/5 | 7981 | 0.0298 | 1.0 | 1.00 |
| Q16 | C | 5/5 | 7759 | 0.0352 | 1.0 | 2.00 |
| Q17 | A | 5/5 | 4006 | 0.0000 | 1.0 | n/a |
| Q17 | B | 5/5 | 9566 | 0.0325 | 1.0 | 1.00 |
| Q17 | C | 5/5 | 10993 | 0.0398 | 1.0 | 2.00 |
| Q05 | A | 5/5 | 2007 | 0.0000 | 1.0 | n/a |
| Q05 | B | 5/5 | 26211 | 0.3029 | 1.0 | 1.80 |
| Q05 | C | 5/5 | 22528 | 0.3074 | 1.0 | 1.80 |
| Q14 | A | 5/5 | 467 | 0.0000 | 1.0 | n/a |
| Q14 | B | 5/5 | 19777 | 0.0846 | 0.6 | 0.00 |
| Q14 | C | 5/5 | 15547 | 0.1352 | 1.0 | 1.80 |
| Q15 | A | 5/5 | 3768 | 0.0000 | 1.0 | n/a |
| Q15 | B | 5/5 | 19950 | 0.2969 | 1.0 | 2.00 |
| Q15 | C | 5/5 | 18593 | 0.3063 | 1.0 | 2.00 |
| Q02 | A | 5/5 | 1301 | 0.0000 | 1.0 | n/a |
| Q02 | B | 5/5 | 7378 | 0.1609 | 1.0 | 1.60 |
| Q02 | C | 5/5 | 37081 | 0.2343 | 1.0 | 1.60 |
| Q08 | A | 5/5 | 885 | 0.0000 | 1.0 | n/a |
| Q08 | B | 5/5 | 10933 | 0.0749 | 1.0 | 1.40 |
| Q08 | C | 5/5 | 11507 | 0.0867 | 1.0 | 1.80 |

## Where RAG (Arm C) beat no-RAG (Arm B) on answer quality

- **Q10**: B=1.80, C=2.00
- **Q12**: B=0.00, C=1.80
- **Q13**: B=0.00, C=2.00
- **Q16**: B=1.00, C=2.00
- **Q17**: B=1.00, C=2.00
- **Q14**: B=0.00, C=1.80
- **Q08**: B=1.40, C=1.80

## Where no-RAG (Arm B) beat RAG (Arm C) on answer quality

_(none)_

## Notable findings behind these numbers

- **RAG won 7 of 16 questions, lost zero.** The biggest effect (Q12-14) was RAG fixing outright
  wrong tool selection, not just better prose - without RAG, the model repeatedly called
  `search_card_holders` instead of `check_cardholder_access_to_company`.
- **Q16/Q17** (the documentation/incident-knowledge questions) show zero variance across all 5
  runs: RAG scored a clean 2.0 every single time, citing specific confirmed operational facts
  (the `SEARCH_BY_LF_READERGROUP` dead end, the `ImportResult:ImportRecord` inconclusive
  placeholder) that only exist in project docs, not in any tool's own description.
- **Q05** ("outstanding alarms") ties at 1.80/1.80 after fixing a harness bug where answers were
  getting cut off mid-sentence at too small a token cap - the earlier "no-RAG wins" result on this
  question was a harness artifact, not a real effect.
- **Q02/Q08** were reworked mid-investigation: both originally used exact-match grading that
  failed a *correct* answer (a reasonable "too many matches, please narrow down" response, or an
  accurate-but-imprecise count) for not containing an exact digit string. Switched to
  LLM-judge-against-ground-truth grading, which surfaced real signal instead of an uninformative
  0.00/0.00 floor effect on both.
- **Q03 was dropped** ("total devices across every category including cameras") - this AMAG
  installation was never wired up to support non-reader device categories, and `CAMERA_DEVICE`
  queries reliably 502 with a server-side `NullReferenceException` in AMAG's own
  `G4TGetDevices` SOAP implementation. Out of scope for this integration, not a RAG or model
  failure.

## Why the RAG corpus doesn't include the raw generated SOAP client

The RAG index deliberately ingests only three project-authored docs (`README.md`,
`docs/ROADMAP.md`, `docs/live-verification-checklist.md`) - not the auto-generated SOAP proxy at
`src/Amag.Symmetry.Client/Generated/ServiceReference/SymmetryClient.cs` (8,740 lines, the original
AMAG API surface this whole project was built from). Checked concretely rather than assumed:

- That file has **5 XML doc comments across 8,740 lines** - it's almost entirely WCF/
  `DataContract` plumbing (serialization attributes, DTO shape declarations), not explanatory
  prose. Very low signal-to-noise for a retrieval corpus built to answer natural-language
  questions.
- It exposes **45 SOAP operations** total. **43 of those 45 are already wired up** through a
  hand-written `Amag.Symmetry.Client/Internal/*.cs` layer - someone already went through the
  entire raw contract, understood it, and re-expressed it as clean, purpose-built wrapper methods.
  The 20 MCP tools' `[Description]` attributes are a further-curated subset of *that* layer, and
  those are already injected into every prompt regardless of arm (RAG or not) - so most of what
  the raw SOAP client could tell the model is already present in every arm's context by other,
  cleaner means.
- The knowledge that actually moved the RAG-vs-no-RAG needle in this evaluation (Q12-14's
  tool-selection fix, Q16/17's confirmed incident facts) is specifically the kind that **cannot**
  be derived from the WSDL at all - e.g. "`SEARCH_BY_LF_READERGROUP` exists in the schema but
  returns empty on this installation" or "the import response placeholder is inconclusive." These
  are runtime/operational facts discovered by testing against the live system, not interface
  facts. No amount of reading the raw API contract would surface them.

Conclusion: the raw generated client was correctly left out. It would be almost entirely redundant
with what tool descriptions already provide, and a poor RAG corpus on its own terms (low prose
density, mostly exact-identifier matches rather than retrievable explanation). The corpus that was
chosen - hard-won operational notes - is precisely the category of knowledge that benefits from
retrieval and can't be picked up any other way. Not empirically tested against a live re-run (this
is a documented reasoning-based conclusion, not a measured comparison) - if that's wanted later, a
targeted addendum (just the 45 operation signatures, stripped of WCF boilerplate) plus 1-2 new
probe questions specifically requiring undocumented-operation knowledge would be the way to get
real evidence instead of inference.
