# DFID agent handoff

The shared workflow applies to every agent, including [Claude Code](CLAUDE.md). For simulator work also read [sim/AGENTS.md](sim/AGENTS.md). Use English for all repository material.

## Working rhythm

1. **Start from evidence.** Inspect the branch, recent commits, working tree and relevant open decisions. Read the [research programme](docs/RESEARCH-PROGRAMME.md), [findings](FINDINGS.md) and the affected report. For the proposed instrument study start with the [execution plan](docs/VIRTUAL-INSTRUMENT-PLAN.md). Identify the last verified result and the question this change should answer. Preserve concurrent edits.
2. **Before a new experiment**, write the question, measurable target, units, baseline, controls, assumptions, acceptance and failure criteria in its protocol. Record input revisions, seed groups and holdouts. Freeze the protocol before evaluating held-out data. Treat opened cases as regression evidence. Label exploratory results and reserve fresh cases for confirmation.
3. **After each run**, record the exact command and working directory, revision, runtime, inputs, outputs, missing cases and deviations in the study report or run manifest. Keep raw evidence and hashes where the study expects them. Label synthetic, analytical, host, bench and astronomical evidence explicitly. Compare against the declared baseline before changing parameters.
4. **At each decision**, document the outcome, reason, uncertainty, limitations and what would change the decision. Update the affected report and register in the same change. For routine code or documentation work update the relevant usage, contract or procedure when behaviour changes. Reserve findings IDs for material research results.
5. **Before switching tasks or ending a time box**, leave a checkpoint in the existing study or handoff if work is unfinished. Give the last verified revision or run, pending checks, blockers, opened holdouts and the next reproducible action. Mark unfinished work as pending. Resume from that evidence after checking the working tree.

## Where to write

| Change | Durable record |
|---|---|
| Milestone or next decision changes | [Roadmap](ROADMAP.md), with the supporting result and current status |
| New question or revised priority | [Research programme](docs/RESEARCH-PROGRAMME.md) or [next research](docs/NEXT-RESEARCH.md), linked to the study protocol |
| Assumptions, parameter grid or decision rule | Study protocol, with a new revision for changed evaluation conditions |
| Result, failed control, null result or reversal | Study report with reproduction evidence and a row in [FINDINGS.md](FINDINGS.md#recording-and-reuse) |
| Interface, CLI or reproduction change | Relevant README, examples and affected agent instructions |
| Upstream knowledge or changed dependency | [Reference inventory](docs/UPSTREAM-CONTRACTS.md) and source revision, with upstream claims attributed |
| Release | [Release index](releases/README.md), source revision, checksums and verified replay instructions |

Keep the full method in one report and link to it from summaries. Make a new document reachable from an existing index. For a small analytical result the report may include the derivation and reproduction command directly.

## Review and publication

- Compare the staged diff with the task. Reconcile numerical claims with source rows, units, denominators, uncertainty and evidence type. Recheck new IDs against the latest register before committing. A second agent may have allocated the same number.
- From the root run `python3 tools/check_docs.py` and `python3 tools/check_references.py`. For simulator changes follow the [simulator checks](sim/AGENTS.md#resume-here) and applicable [CI workflow](.github/workflows/simulator.yml). Reproduce changed results. Inspect changed figures and rendered GitHub layout separately. Record failed or unavailable checks and their impact.
- In the shared DFID checkout work as `ppotepa`. Check Git author and committer identity before committing. Stage only owned changes, run `git diff --cached --check` and inspect the staged patch. Keep the report, evidence and finding together. When publishing, verify the remote revision and report what was checked, what remains open and where to resume.
- For a documentation-only change, report the checks in the handoff or completion message. Avoid creating a research entry for routine housekeeping.

## Replaying published work

- [Adaptive observation](docs/ADAPTIVE-SUMMARY.md) uses a standalone research console. Run `./tools/AdaptivePilot/verify.sh quick` for the fixed comparison, examples and figure. Use [the full replay](tools/AdaptivePilot/README.md) to verify training, comparisons, intervals and hashes when reproducing those results. Keep the v0.5 count evaluation separate.
- [Studio](studio/MAINTENANCE.md) maps selected files and findings into an offline snapshot. For a changed mapping or source, run `python3 studio/studio.py --check`. Inspect the differences before refreshing the snapshot. Verify the offline and live views for viewer changes. The [coverage guide](studio/COVERAGE.md) distinguishes study links from scientific validation.

## Scientific scope

Read README, docs/TEMPORAL-RECONSTRUCTION.md, docs/FINGERPRINTS.md, docs/DEPENDENCIES.md and docs/GRAPH-PLAN.md. Primary mission: compare galactic environments and their inferred evolution, not detect information before light arrives. The 1 ly cube at 1000 ly is a fictional example, distinct from GERG SOL-500 radius 500 ly. Use standard causal physics; MSTD is a proposed reference-epoch mismatch label. No universal decay, no eight extra physical dimensions, no exact current weather or life claims. Distinguish RAW/OBS/LC/REF/HIST/FORE/FP; unknown is not zero; field evidence/status and time semantics are distinct. No upstream claim rewrite, duplicate solver, compulsory submodule, performance invention, or sibling modification. Keep CPU/GPU reference and optional near-memory/QPU, separate quantum optical link. Original standalone accessible SVG only; preserve existing file paths and validate numeric examples, JSON/XML, DAG and Markdown links. Run python3 tools/check_docs.py. Inspect rendered figures and GitHub layout separately; report blockers. Do not mark optional scientific P gates complete based on documentation. Changes to implementation or physical research scope require a separate decision.

## Research findings

Whenever research yields a material result, update [FINDINGS.md](FINDINGS.md) in the same change as the evidence. Follow its recording rules for stable IDs, scope, limitations, negative results and corrections. Check each summary against the linked evidence before publication. Keep projections and experimental results clearly labelled.
