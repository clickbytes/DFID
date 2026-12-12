# DFID.Sim — console simulator design

The [C# and .NET 10 console prototype](../sim/README.md) accompanies the [research programme](RESEARCH-PROGRAMME.md). This concept repository holds the design. The software checks leave the [research gates](GRAPH-PLAN.md) unchanged.

The geometry command answers one question. Given the [fictional cube](../examples/cube-scenario.json), when did the light from each face centre leave? This small calculation exercises input validation, physical units, time conventions, computation and reporting before any large grid is allocated.

## Project references

Use five production projects. Each row lists the direct project references allowed in the proposed solution. The prefix `DFID.Sim.` is omitted.

| Project | May reference | Owns |
|---|---|---|
| Core | None | Shared scientific values and their invariants |
| Application | Core | Use cases, request and result types, contracts required by those use cases |
| Simulation | Core, Application | Numerical methods and adapters to upstream scientific models |
| Machine | Core, Application | Virtual resources, queue discipline and replay of aggregate workloads |
| Cli | Core, Application, Simulation, Machine | Argument parsing, file mapping, output, exit codes and wiring in Program |

Only the Cli composition root selects concrete simulation classes. A command handler calls a use case through its constructor dependencies. Application never constructs a CPU or GPU implementation. Simulation implements the contracts that Application consumes. No library reads console state, environment variables or the working directory.

Keep related code in folders and namespaces until a separate dependency, deployment target or enforceable access boundary warrants another project. Use plain types and functions. There is no requirement for aggregates, repositories, a mediator or a dependency injection framework.

## What belongs in Core

- Introduce small immutable values such as `DistanceLy`, `DurationYears`, `EpochYears` and `CubeGeometry`. Validate finite numbers, positive side length and nonnegative distances. An epoch may be negative. Subtracting two epochs in the same frame yields a duration.
- Keep the frame and origin explicit. Reject incompatible frames at comparison time. Validate model-specific restrictions such as an external observer in the geometry method that needs them.
- As measurements enter the workflow, preserve units, source, field availability, evidence and time semantics separately. A measured zero must survive a round trip as a known value. An unknown value cannot take part in arithmetic as zero.
- Promote a type into Core when it expresses a shared scientific rule. JSON property names, scenario defaults, random generators, numerical buffers and device handles stay with their owners.

Use the [temporal contract](TEMPORAL-RECONSTRUCTION.md) and [fingerprint contract](FINGERPRINTS.md) for meanings. Preserve distinctions between RAW, OBS, LC, REF, HIST, FORE and FP when those products are introduced.

## First vertical slice and target responsibilities

Invocation from the sim directory:

```sh
./dfid geometry --scenario ../examples/cube-scenario.json --format json
```

| Target role | Single responsibility | Focused test |
|---|---|---|
| GeometryCommand | Parse options and translate failures to exit codes | Unknown option fails before calculation |
| CubeScenarioReader | Map the supported schema to a typed request | Reject unsupported schema or frame |
| CalculateGeometry | Coordinate one calculation and return its result | Pass only model inputs to the calculator |
| StaticAlignedGeometry | Apply the specified flat, static, aligned geometry | Shift reception by one year and verify all emission epochs shift equally |
| GeometryJsonWriter | Serialize the result to the supplied stream | Standard output contains one valid JSON document |

The example contains both inputs and expected answers. Read the side, centre distance, frame, reception epoch and reference epoch. Compute the face distances, emission epochs, spread and angular width independently. Changing an expected answer in a test copy must leave the calculation unchanged.

For the supplied case expect −999.5, −1000 and −1000.5 years at the near face centre, centre and far face centre, a one-year spread and approximately 3.43775 arcminutes under the small-angle approximation. Keep depth and reference-state observation flags false. Use explicit tolerances for floating-point comparisons. Changing only the reference epoch must leave emission times unchanged.

Write diagnostics to standard error. Return 0 for success, 2 for invalid input and 1 for an execution failure. Test the executable with a valid fixture, a malformed file and a nonpositive side length.

## Applying SOLID as the engine grows

| Principle | Design decision | How to check it |
|---|---|---|
| SRP | Separate scenario mapping, experiment orchestration, numerical work and presentation | A change to terminal layout touches no numerical class |
| OCP | Add a second projection method through the existing projection contract when it supports the same assumptions | Only the new implementation, registration and tests change |
| LSP | Implementations accepting the same input domain preserve units, masks, uncertainty semantics and declared numerical tolerances | Run shared contract tests against the CPU reference and each compatible backend |
| ISP | Separate projection, reconstruction and scoring operations | A projector never needs a scoring method or a dummy implementation |
| DIP | Define each replaceable operation beside its consuming use case | Test Application with a small deterministic substitute and no device runtime |

For the first slice a single geometry function supplied to the use case suffices. Introduce a named interface when a consumer needs a richer contract. Keep dispatch at the operation or batch boundary. Avoid one virtual call or allocation per voxel.

## Delivery sequence and checks

1. **Geometry CLI.** Deliver the slice above. Check the project reference allowlist and cycles in CI. Keep golden values in tests outside production code.
2. **Synthetic observation.** Create two distinct depth arrangements with equal projected columns under a declared optically thin model. Use a fixed seed for noise and record the model, settings and seed. Verify equal noiseless projections. Keep truth and observation in separate artifacts.
3. **Blind reconstruction and evaluation.** Give the reconstruction command only the observation and declared model assumptions. Run it in a directory without the truth artifact. A separate evaluation command reads truth and saved estimates. Require ambiguous depth to remain unresolved. Repeat with an independent distance constraint and measure the change in uncertainty.
4. **Evolution and matching.** Connect approved upstream methods through narrow adapters. Compare forecasts with persistence on withheld synthetic epochs. Rank comparable regions at matched scales and epochs. Withhold scores when the required covariance is missing. Keep the one-light-year fixture separate from SOL-500.
5. **Compute comparison.** Record CPU time, elapsed time, peak memory, allocations and result quality for repeatable workloads. Compare a GPU backend only after numerical agreement tests, including transfer costs in end-to-end timing. Follow the [compute plan](COMPUTE.md) for optional experiments.

Each step produces a testable software result. Passing a synthetic test establishes behavior for that scenario alone. Scientific validation and hardware decisions remain separate.
