namespace DFID.Sim.Application;

// Resolution, selection and basis IDs refer to the caller's frozen feature contract.
public sealed record Scope(string Mode, string Frame, double[] EpochYears, string Shape, double ScaleLy,
    string ResolutionId, string SelectionId, string CompletenessId);
public sealed record Feature(string DefinitionId, string Unit);
public sealed record ProfileVector(string Id, string SourceId, string MethodId, Scope? Support, Feature[]? Basis,
    double?[]? Values, double[][]? Covariance);
public sealed record Comparison(ProfileVector Region, double[][]? CrossCovariance);
public sealed record RankScenario(string Id, ProfileVector Reference, Comparison[] Candidates);
public sealed record RankingInput(string Schema, bool Synthetic, int TopK, int ShuffleSeed,
    string[]? PlantedIds, RankScenario[] Scenarios);
public sealed record RegionScore(string Id, string Reason, double? DistanceSquared);
public sealed record LabelAudit(double RecallAtK, int FalseMatches, double MeanShuffledRecallAtK,
    double MeanShuffledFalseMatches, int Permutations);
public sealed record RankResult(string Scenario, string Status, string[]? Order,
    RegionScore[] Scores, LabelAudit? Control);
public sealed record StabilityResult(bool Synthetic, string Status, int TopK, string[]? StableOrder,
    RankResult[] Scenarios);

public static class RankAudit
{
    public static StabilityResult Run(RankingInput input)
    {
        if (input.Schema != "dfid-rank-audit/1" || input.Scenarios is not { Length: > 0 } ||
            input.Scenarios.Any(s => s is null || string.IsNullOrWhiteSpace(s.Id)) ||
            input.Scenarios.Select(s => s.Id).Distinct().Count() != input.Scenarios.Length)
            throw new ArgumentException("Expected versioned ranking input and unique scenario IDs.");

        var results = new List<RankResult>();
        HashSet<string>? ids = null;
        var original = input.Scenarios[0].Reference;
        foreach (var scenario in input.Scenarios)
        {
            var reference = scenario.Reference;
            if (reference is null || string.IsNullOrWhiteSpace(reference.Id) || reference.Id != original.Id ||
                scenario.Candidates is not { Length: > 0 } || input.TopK < 1 ||
                input.TopK >= scenario.Candidates.Length ||
                scenario.Candidates.Any(c => c?.Region is null || string.IsNullOrWhiteSpace(c.Region.Id)))
                throw new ArgumentException("Expected a fixed reference, two or more candidates and K below sample size.");
            var names = scenario.Candidates.Select(c => c.Region.Id).ToHashSet();
            ids ??= names;
            if (names.Count != scenario.Candidates.Length || names.Contains(reference.Id) || !names.SetEquals(ids))
                throw new ArgumentException("Supply the same unique candidate IDs in each scenario.");
            if (input.PlantedIds is { } labels && (labels.Length == 0 || labels.Length >= names.Count ||
                !names.IsSupersetOf(labels) || labels.Distinct().Count() != labels.Length))
                throw new ArgumentException("Expected unique planted IDs and at least one decoy.");

            var scores = scenario.Candidates.Select(c => Compare(reference, c)).ToArray();
            if (scores.Any(s => s.DistanceSquared is null) || !SameDomain(original.Support, reference.Support))
            {
                results.Add(new(scenario.Id, "UNKNOWN", null, scores, null));
                continue;
            }

            var sorted = scores.OrderBy(s => s.DistanceSquared).ToArray();
            if (sorted.Zip(sorted.Skip(1)).Any(pair => Ambiguous(
                    pair.First.DistanceSquared!.Value, pair.Second.DistanceSquared!.Value)))
            {
                results.Add(new(scenario.Id, "AMBIGUOUS", null, scores, null));
                continue;
            }
            var order = sorted.Select(s => s.Id).ToArray();
            var control = input.PlantedIds is null ? null :
                ScoreLabels(order, input.PlantedIds, input.TopK, input.ShuffleSeed);
            results.Add(new(scenario.Id, "RANKED", order, scores, control));
        }

        string status = results.Any(r => r.Order is null) ? "UNKNOWN" :
            results.Count == 1 ? "UNTESTED" :
            results.All(r => r.Order!.SequenceEqual(results[0].Order!)) ? "STABLE" : "UNSTABLE";
        return new(input.Synthetic, status, input.TopK, status == "STABLE" ? results[0].Order : null,
            results.ToArray());
    }

    private static bool Ambiguous(double x, double y) => y - x <= 1e-12 * Math.Max(1, y);

    private static bool SameDomain(Scope? a, Scope? b) =>
        a != null && b != null && a.Mode == b.Mode && a.Frame == b.Frame && a.Shape == b.Shape &&
        a.ScaleLy == b.ScaleLy && a.EpochYears is { Length: > 0 } && b.EpochYears is not null &&
        a.EpochYears.SequenceEqual(b.EpochYears);

    private static bool Matched(Scope? a, Scope? b)
    {
        if (a is null || b is null || !SameDomain(a, b) || !(a.ScaleLy > 0) || !double.IsFinite(a.ScaleLy) ||
            new[] { a.Frame, a.Shape, a.ResolutionId, a.SelectionId, a.CompletenessId }
                .Any(string.IsNullOrWhiteSpace) || a.ResolutionId != b.ResolutionId ||
            a.SelectionId != b.SelectionId || a.CompletenessId != b.CompletenessId ||
            !a.EpochYears.All(double.IsFinite)) return false;
        return a.Mode switch
        {
            "OBS" or "REF" => a.EpochYears.Length == 1,
            "TRAJ" => a.EpochYears.Length > 1 && a.EpochYears.Zip(a.EpochYears.Skip(1)).All(p => p.First < p.Second),
            _ => false
        };
    }

    private static RegionScore Compare(ProfileVector a, Comparison candidate)
    {
        var b = candidate.Region;
        RegionScore Missing(string reason) => new(b.Id, reason, null);
        if (!Matched(a.Support, b.Support)) return Missing("support");
        if (new[] { a.MethodId, a.SourceId, b.MethodId, b.SourceId }.Any(string.IsNullOrWhiteSpace))
            return Missing("provenance");
        if (a.Basis is not { Length: > 0 } || b.Basis is null || !a.Basis.SequenceEqual(b.Basis) ||
            a.Basis.Any(f => f is null || string.IsNullOrWhiteSpace(f.Unit) || string.IsNullOrWhiteSpace(f.DefinitionId)) ||
            a.Basis.Select(f => f.DefinitionId).Distinct().Count() != a.Basis.Length)
            return Missing("basis");

        long n = (long)a.Basis.Length * a.Support!.EpochYears.Length;
        if (n > 128) return Missing("dimension-limit");
        if (a.Values is null || b.Values is null || a.Values.Length != n || b.Values.Length != n ||
            a.Values.Concat(b.Values).Any(v => v is null || !double.IsFinite(v.Value)))
            return Missing("values");
        bool Matrix(double[][]? x) => x is not null && x.Length == n && x.All(row => row?.Length == n);
        if (!Matrix(a.Covariance) || !Matrix(b.Covariance) || !Matrix(candidate.CrossCovariance))
            return Missing("covariance");
        var delta = a.Values.Zip(b.Values, (x, y) => x!.Value - y!.Value).ToArray();
        var d = CovarianceDistance.Squared(delta, a.Covariance!, b.Covariance!, candidate.CrossCovariance!);
        return d.HasValue ? new(b.Id, "scored", d) : Missing("unsupported-covariance");
    }

    private static LabelAudit ScoreLabels(string[] order, string[] planted, int k, int seed)
    {
        const int permutations = 200;
        var labels = planted.ToHashSet();
        int hits = order.Take(k).Count(labels.Contains);
        var random = new Random(seed);
        var shuffled = order.Order(StringComparer.Ordinal).ToArray();
        double total = 0;
        for (int i = 0; i < permutations; i++)
        {
            random.Shuffle(shuffled);
            total += shuffled.Take(k).Count(labels.Contains);
        }
        double mean = total / permutations;
        return new((double)hits / planted.Length, k - hits, mean / planted.Length, k - mean, permutations);
    }
}
