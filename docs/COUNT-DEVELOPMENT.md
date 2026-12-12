# Development replay of the four spectral cells

**F053 · Synthetic development evidence.** The [frozen sampling addendum](COUNT-SAMPLING.md) at b7e87f7 produced 128 million synthetic detections in Python. Each of four cells has 10000 paired trials of 1600 detections per aperture. Only labels 150000–150007 were used. This is a regression fixture for a future .NET implementation. The evaluation streams remain unopened.

## What changed when the wavelength scale moved?

| Cell | Expected rejections per 10000 | Development rejections | Protocol interval | Correlation of paired right counts |
|---|---:|---:|---:|---:|
| Aligned equal mixtures | 465.31 | 473 | 403–530 | −0.003174 |
| Target contrast +0.25 | 7690.56 | 7651 | 7562–7817 | −0.018460 |
| Target alone shifted by +0.1 | 1598.37 | 1549 | 1489–1710 | +0.014439 |
| Both shifted by +0.1 | 464.83 | 457 | 402–530 | +0.001155 |

All four counts fall in the original prediction intervals and all 24 development marginal checks passed. Sample variances of the source count ranged from 395.48 to 409.40 against an expectation of 400. The result reproduces a known failure. When only the target moved, the test raised 1549 false alarms compared with 473 at alignment. At the specified true contrast it detected 76.51% of changes, short of the desired 80%. Agreement with the model supports the sampling check. It leaves the instrument design open.

Independent review reconstructed all eight streams in reverse block and word order using 17-trial groups and again in forward 63-trial batches. Both paths matched every record hash from the 100-trial replay. The reviewer recomputed thresholds at 92 decimal digits using mpmath 1.3.0 and checked all marginal intervals. The two independent passes together took 34.5 s. These checks use the same SHA-256 primitive and Python environment. A later [standalone .NET audit](#independent-net-replay) checked cross-runtime agreement on these same development draws.

## What the rates support

**F058 · Exploratory uncertainty check.** The protocol prediction intervals answer whether the counts agree with the specified simulator. A confidence interval instead describes rates consistent with the observed counts under a sampling model. Calculate equal-tailed exact binomial limits and allocate 0.05/8 to each tail across four cells. Under independent trials within each cell, joint coverage is at least 95% by the union bound. The development streams are deterministic. These limits illustrate sampling precision under the model and omit any hardware, calibration and session uncertainty.

![False alarms of 4.73%, 4.57% and 15.49% and detection of 76.51%, with simultaneous intervals.](figures/spectral-development.svg)

| Case | Observed | Simultaneous interval | What the development sample supports |
|---|---:|---:|---|
| Aligned equal mixtures | 4.73% | 4.22–5.29% | Limit of 5% unresolved |
| Both shifted | 4.57% | 4.06–5.12% | Limit of 5% unresolved |
| Only target shifted | 15.49% | 14.60–16.41% | Entire interval above 5% |
| Contrast +0.25 | 76.51% | 75.43–77.56% | Entire interval below 80% |

Values are rounded to the nearest 0.01 percentage point. The analytical model already specifies its probabilities. These intervals ask what we could infer from samples alone. Keep the four protocol prediction bands unchanged. For field validation, repeated exposures sharing a calibration can violate the independent-trial assumption.

Run with `python3 -` from the repository root at base 9a26269 using SciPy 1.15.3. All four cells took about 0.3 s using the F053 tallies and no extra draws.

```python
from scipy.stats import beta
for x in (473,7651,1549,457):
    lo=beta.ppf(.05/8,x,10001-x)
    hi=beta.isf(.05/8,x+1,10000-x)
    print(x,lo,hi)
```

### Decision boundary check

Re-reading the recorded counts with intentionally incorrect decision rules exposes two errors that can hide in an aggregate check. These are exploratory mutations of the scoring rule on existing development data.

| Cell | At exactly +48 | Correct ≥48 | Strict >48 | Absolute difference ≥48 | Reversed order ≥48 |
|---|---:|---:|---:|---:|---:|
| Aligned | 46 | 473 | 427 | 962 | 489 |
| Contrast | 136 | 7651 | 7515 | 7653 | 2 |
| Target shift | 95 | 1549 | 1454 | 1642 | 93 |
| Common shift | 29 | 457 | 428 | 922 | 465 |

A strict cutoff loses 306 detections in total but still passes both aligned and common-shift prediction intervals. A two-sided cutoff leaves the contrast cell inside its interval but roughly doubles the aligned alarm count. Require exact pair-level agreement, including sign and equality at the boundary.

A [separate bound](TWO-BIN-SHIFT-LIMIT.md) asks whether another two-bin decision could overcome unknown shifts with more counts.

## Evidence and quick retally

The [summary](evidence/F053.txt) records five lines per cell. For each of its two streams it gives the label, first block digest and SHA-256 of the entire record sequence, followed by totals for source, B and right events and the sample variance of source counts. The fifth line gives cell index, rejections, interval status and correlation.

The [compressed development records](evidence/F053.bin.gz) contain eight consecutive streams in ascending label order with the [specified little-endian layout](COUNT-SAMPLING.md#development-checks-before-evaluation). Trial identity is positional. Uncompressed size is 640000 bytes and SHA-256 is `0ea3a4a653824bf60046779f54a72d4285d374cbdb55f42d77d379c4a2e040b7`. Keep the truth columns out of inference. Only the right counts and known total are needed by the scorer.

Run the following with `python3 -` from the repository root. It checks all eight record hashes and tallies signed decisions from the binary rows without NumPy. The four boundary counts in each list correspond to −48, 47, 48 and 49.

```python
from hashlib import sha256
from pathlib import Path
from struct import iter_unpack
from collections import Counter
import gzip

root=Path("docs/evidence")
raw=gzip.decompress((root/"F053.bin.gz").read_bytes())
lines=(root/"F053.txt").read_text().splitlines()
assert sha256(raw).hexdigest()=="0ea3a4a653824bf60046779f54a72d4285d374cbdb55f42d77d379c4a2e040b7"
assert len(raw)==640000 and len(lines)==20
for cell in range(4):
    streams=[]
    for j in (0,1):
        index=cell*2+j
        part=raw[index*80000:(index+1)*80000]
        label,first,digest=lines[5*cell+2*j].split()
        assert int(label)==150000+index and sha256(part).hexdigest()==digest
        path=("target","reference")[j]
        key=sha256(f"dfid-v05/1|{cell}|{path}|{label}".encode()).digest()
        assert sha256(key+bytes(8)).hexdigest()==first
        rows=list(iter_unpack("<4H",part))
        assert len(rows)==10000
        assert all(bg+a+b==1600 and r<=1600 for bg,a,b,r in rows)
        totals=[sum(a+b for bg,a,b,r in rows),sum(b for bg,a,b,r in rows),sum(r for bg,a,b,r in rows)]
        assert totals==list(map(int,lines[5*cell+2*j+1].split()[:3]))
        streams.append([r for bg,a,b,r in rows])
    counts=Counter(t-r for t,r in zip(*streams,strict=True))
    hits=sum(v for d,v in counts.items() if d>=48)
    name,count,passed,corr=lines[5*cell+4].split()
    low,high=[(403,530),(7562,7817),(1489,1710),(402,530)][cell]
    assert int(name)==cell and hits==int(count) and low<=hits<=high and passed=="True"
    print(cell,hits,[counts[d] for d in (-48,47,48,49)])
    print("strict",hits-counts[48],"absolute",sum(v for d,v in counts.items() if abs(d)>=48),
          "swapped",sum(v for d,v in counts.items() if d<=-48))
```

## Full reproduction

Use f90874e or later for the report and fixtures. From the repository root run the following command using Python 3.13.5, NumPy 2.2.4 and SciPy 1.15.3. The first run took 16.5 s. A second run retaining the compressed records took 16.5 s and produced identical summary output. Compare the uncompressed digest because gzip headers can vary. The command creates an isolated run directory. The working tree may contain later reports, but the settings are those of b7e87f7.

```sh
set -e
mkdir -p sim/runs
d=$(mktemp -d sim/runs/development.XXXXXX)
sed -n '/^# Full replay begins$/,/^# Full replay ends$/p' docs/COUNT-DEVELOPMENT.md >"$d/replay.py"
(cd "$d" && python3 replay.py >log)
diff -u docs/evidence/F053.txt "$d/log"
gzip -dc "$d/development.bin.gz" | sha256sum
```

```python
# Full replay begins
from pathlib import Path
import gzip
records=bytearray()
from hashlib import sha256
import numpy as np
from scipy.stats import binom,norm

assert [d>=48 for d in (-48,47,48,49)]==[False,False,True,True]
limits=[(403,530),(7562,7817),(1489,1710),(402,530)]
for cell in range(4):
    sides=[]
    for j,path in enumerate(("target","reference")):
        label=150000+2*cell+j
        key=sha256(f"dfid-v05/1|{cell}|{path}|{label}".encode()).digest()
        def block(i):
            return sha256(key+i.to_bytes(8,"little")).digest()
        shifted=cell==3 or (cell==2 and j==0)
        contrast=cell==1 and j==0
        split=11 if contrast else 12
        a,b=((1657866223850866,7785228011691088) if shifted
             else (1429039484972163,7578159769768829))
        cut=np.array([2**52]*8+[a]*(split-8)+[b]*(16-split),dtype=np.uint64)
        c=.25*contrast
        h=.1*shifted
        p=.25+.25*((1+c)*norm.cdf(1+h)+(1-c)*norm.cdf(-1+h))
        assert abs(sum(map(int,cut))/(16*2**53)-p)<=1e-12
        rows=np.empty((10000,4),dtype="<u2")
        for t in range(0,10000,100):
            raw=b"".join(block(i) for i in range(400*t,400*(t+100)))
            words=np.frombuffer(raw,dtype="<u8").reshape(100,1600)
            z=words&15
            rows[t:t+100]=np.column_stack([v.sum(axis=1) for v in
                (z<8,(z>=8)&(z<split),z>=split,(words>>11)<cut[z])])
        assert (rows[:,:3].sum(axis=1)==1600).all() and rows.max()<=1600
        records.extend(rows.tobytes())
        src=1600-rows[:,0]
        right=rows[:,3].astype(int)
        sides.append(right)
        totals=[src.sum(),rows[:,2].sum(),right.sum()]
        print(label,block(0).hex(),sha256(rows.tobytes()).hexdigest())
        print(*totals,f"{src.var(ddof=1):.4f}")
        for value,q in zip(totals,(.5,(16-split)/16,p)):
            low,high=binom.ppf([.01/48,1-.01/48],16000000,q)
            assert low<=value<=high
    hits=np.count_nonzero(sides[0]-sides[1]>=48)
    lo,hi=limits[cell]
    print(cell,hits,lo<=hits<=hi,f"{np.corrcoef(sides)[0,1]:.6f}")
assert len(records)==640000
Path("development.bin.gz").write_bytes(gzip.compress(records,compresslevel=9,mtime=0))
# Full replay ends
```

## Independent .NET replay

**F063 · Software regression.** The [standalone C# check](../tools/check_count_replay.cs) regenerated the eight development streams from the [specified bytes](COUNT-SAMPLING.md#stream-and-event-layout) with SHA-256. It checked the first digest of each stream, every record against the compressed Python fixture and every signed decision against the reference right counts. The fixture was validated against its published uncompressed hash before comparison. Only the two measured right counts go to the decision function.

| Traversal | Trials per batch | Record matches | Decisions matched | Rejections in protocol order | At +48 |
|---|---:|---:|---:|---|---|
| Forward | 128 | 80,000 | 40,000 | 473, 7651, 1549, 457 | 46, 136, 95, 29 |
| Reverse trials, blocks and words | 37 | 80,000 | 40,000 | 473, 7651, 1549, 457 | 46, 136, 95, 29 |

Both passes gave the same 640,000-byte digest as F053. The aggregation, missing-support, zero-flux, invalid-input and signed-boundary checks passed. In temporary test copies changing the comparison from `>= 48` to `> 48` failed the boundary check and dropping the fourth word failed the row-total check. The F053 marginal checks apply to these identical records.

From the repository root with .NET 10 on PATH run `dotnet run --file tools/check_count_replay.cs -c Release`. On the development host the SDK was 10.0.405, runtime 10.0.16, Linux x64. With inputs from fea5da2 and checker SHA-256 `2ee46edc7bdfd96d399bf43b4187cf826d27504520f7e4a3322a72f528a68599`, the first invocation took 11.25 s including build, 8.63 s for the two passes together. No cases were dropped. The repeat traverses the same 128 million detections. No evaluation streams were opened.

This verifies a separate research checker. The [main console milestone](VIRTUAL-INSTRUMENT-PLAN.md#first-implementation-milestone) still needs its own export, malformed-input tests, retally and review. The adaptive pilot can use this as a reference check on the original sampling convention. Its new observation model needs separate tests.
