# Adaptive observation data v1

[Download the data](https://github.com/clickbytes/DFID/releases/tag/adaptive-data-v1) · [Checksums](SHA256SUMS) · [Results and limitations](../../docs/ADAPTIVE-SUMMARY.md) · [Replay from source](../../tools/AdaptivePilot/README.md)

The four archives contain the simulated photon counts, recorded decisions and summary tables behind the adaptive observation studies. They let you inspect a session or recompute an interval without running the .NET generator. The [source revision](https://github.com/clickbytes/DFID/tree/0efe981476ff0bcd5a01bcc89b2a88f53d72b844) fixes the code, policy tables and expected hashes. The tag applies to these research data only. The simulator version is unchanged.

## Choose a download

| Archive | Question | Directories | Simulated sessions |
|---|---|---|---:|
| [Adaptive · 250 MB](https://github.com/clickbytes/DFID/releases/download/adaptive-data-v1/DFID-adaptive-data-v1-adaptive.tar.gz) | How did the trained scheduler compare with simple rules? | `fixed`, `train`, `select`, `assessment` | 2,654,208 |
| [Feedback · 184 MB](https://github.com/clickbytes/DFID/releases/download/adaptive-data-v1/DFID-adaptive-data-v1-feedback.tar.gz) | Did the fifth measurement help choose the sixth? | `planning`, `feedback` | 2,064,384 |
| [Budget · 479 MB](https://github.com/clickbytes/DFID/releases/download/adaptive-data-v1/DFID-adaptive-data-v1-budget.tar.gz) | How did observing time and count rates affect success? | `budget` | 5,308,416 |
| [Transfer · 584 MB](https://github.com/clickbytes/DFID/releases/download/adaptive-data-v1/DFID-adaptive-data-v1-transfer.tar.gz) | How sensitive was the decision to background drift? | `transfer` | 6,488,064 |

The seven stages cover **16,515,072 sessions**. Planning reused training observations. The adaptive archive also includes the [8,192 coupled ambiguity controls](../../docs/ADAPTIVE-RESULTS.md#f070--readout-identity), counted separately. The [development count replay](../../docs/COUNT-DEVELOPMENT.md#independent-net-replay) has its own inputs. The archives contain synthetic regression data only. The reserved v0.5 evaluation streams remain unopened.

## Download and verify

Allow 4.2 GB for all four downloads and their extracted files. From the repository root, run the following in Bash with curl, GNU coreutils and tar. To download one study, keep only its name in the first loop. Each archive adds distinct files to the same directory.

```bash
set -e
work=$(mktemp -d)
echo "$work"
url=https://github.com/clickbytes/DFID/releases/download/adaptive-data-v1
for study in adaptive feedback budget transfer; do
    file="DFID-adaptive-data-v1-$study.tar.gz"
    curl -fsSL --retry 3 "$url/$file" -o "$work/$file"
done
cp releases/adaptive-data-v1/SHA256SUMS "$work/"
(
    cd "$work"
    sha256sum --ignore-missing -c SHA256SUMS
    for archive in *.tar.gz; do tar -xzf "$archive"; done
)
data="$work/DFID-adaptive-data-v1"
for folder in "$data"/*/; do
    (cd "$folder" && sha256sum --quiet -c SHA256SUMS)
done
```

The outer check compares the downloads with the manifest in Git. For all four archives expect four `OK` lines. Each inner check verifies the individual files against its study manifest and is silent on success. Use `sha256sum -c SHA256SUMS` without `--ignore-missing` to require all four downloads.

## Read the records

The binary files have no header. Every record starts with 36 little-endian signed 32-bit counts laid out as two regions × nine possible readings × two bands. These are potential readings shared by the schedules. Only the readings selected by a schedule are available to it. The remaining bytes encode study-specific actions and outcomes. Use the linked Python readers for ordering, reshaping and code values.

| File | Records per file | Bytes per record | Reader |
|---|---:|---:|---|
| `fixed/fixed.bin` | 110,592 | 160 | [Fixed schedules](../../tools/AdaptivePilot/audit.py) |
| `train/fit0.bin` | 221,184 | 159 | [Training](../../tools/AdaptivePilot/policy_audit.py) |
| `train/fit1.bin`, `train/fit2.bin` | 221,184 | 149 | [Repeat fits](../../tools/AdaptivePilot/policy_audit.py) |
| `select/select.bin` | 110,592 | 206 | [Selection](../../tools/AdaptivePilot/policy_audit.py) |
| `assessment/assess.bin`, `assessment/wide.bin` | 884,736 | 206 | [Comparisons](../../tools/AdaptivePilot/policy_audit.py) |
| `assessment/ambiguous.bin` | 8,192 | 153 | [Ambiguity control](../../tools/AdaptivePilot/policy_audit.py) |
| `feedback/feedback.bin` | 2,064,384 | 161 | [Matched feedback](../../tools/AdaptivePilot/feedback_audit.py) |
| `budget/budget.bin` | 5,308,416 | 152 | [Budget grid](../../tools/AdaptivePilot/budget_audit.py) |
| `transfer/transfer.bin` | 6,488,064 | 146 | [Background shifts](../../tools/AdaptivePilot/transfer_audit.py) |

For example, after downloading **transfer**, keep the same shell and use the [reference Python environment](../../tools/AdaptivePilot/README.md). These commands recompute all 22 settings from the archived counts and compare the intervals with both the download and the published table.

```bash
python3 -B tools/AdaptivePilot/transfer_audit.py "$data/transfer" "$work/recomputed.csv"
cmp "$work/recomputed.csv" "$data/transfer-intervals.csv"
cmp "$work/recomputed.csv" docs/evidence/transfer-v1/intervals.csv
```

The other interval tables are `intervals.csv` for the adaptive assessment, `feedback-intervals.csv` and `budget-intervals.csv`. The feedback archive also includes [two console examples](../../docs/evidence/feedback-v1/examples.txt). To regenerate all records and check the eight manifests from scratch, follow the [full replay procedure](../../tools/AdaptivePilot/README.md).

## Publication checks

On 12 December 2026 the four downloads and the [published manifest](https://github.com/clickbytes/DFID/releases/download/adaptive-data-v1/SHA256SUMS) matched the local release files. All 38 extracted files matched the reviewed inputs byte for byte. The eight inner manifests also matched the copies in Git under [adaptive](../../docs/evidence/adaptive-v1/), [feedback](../../docs/evidence/feedback-v1/), [budget](../../docs/evidence/budget-v1/) and [transfer](../../docs/evidence/transfer-v1/).

The Python audits reproduced all four interval tables from the archived counts. The transfer example above ran on the public download. The [full replay record](../../docs/ADAPTIVE-SUMMARY.md#reproduce-and-resume) covers regeneration from source. These checks used the same observations and add no independent trials.
