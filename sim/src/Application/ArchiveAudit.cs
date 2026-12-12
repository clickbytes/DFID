namespace DFID.Sim.Application;

public sealed record ArchiveManifest(string Schema, string Kind, string Dataset, string Source, string Version,
    string SourceSha256, string? DataLicense, string? LicenseEvidence, string? CalibrationId,
    string? CalibrationSha256, string? Unit, string? InputTracer, string? HeldOutTracer, string[] FitLineage,
    string[] HeldOutLineage, string? PairsSha256, string[] Evidence);

public sealed record ArchiveReview(string ManifestSha256, string ReviewId, string Reviewer, string Scope,
    bool PermissionVerified, bool CalibrationVerified, bool LineageVerified);
public sealed record ApprovalCatalog(string Schema, ArchiveReview[] Reviews);

public sealed record ArchiveDecision(string Decision, string Dataset, string Kind, string ManifestSha256,
    string CatalogSha256, string? ReviewId, List<string> Blockers, string[] Evidence);

public static class ArchiveAudit
{
    internal static bool Named(string? item) =>
        !string.IsNullOrWhiteSpace(item) && item == item.Trim() &&
        item.ToUpperInvariant() is not ("UNKNOWN" or "N/A" or "TBD" or "NONE");

    private static bool Digest(string? value) =>
        value?.Length == 64 && value.All(char.IsAsciiHexDigitLower) && value.Any(ch => ch != '0');

    private static bool DistinctNames(string[]? items) =>
        items is { Length: > 0 } && items.All(Named) &&
        items.Distinct(StringComparer.OrdinalIgnoreCase).Count() == items.Length;

    public static ArchiveDecision Inspect(ArchiveManifest m, string digest, ApprovalCatalog catalog, string catalogDigest)
    {
        if (m.Schema != "dfid-s07/1" || m.Kind is not ("synthetic" or "archive") ||
            catalog.Schema != "dfid-s07-approvals/1" || catalog.Reviews is null ||
            catalog.Reviews.Any(r => r is null || !Digest(r.ManifestSha256) || !Named(r.ReviewId) ||
                !Named(r.Reviewer) || r.Scope is not ("synthetic-residual-replay" or "archive-residual-replay")) ||
            catalog.Reviews.GroupBy(r => r.ManifestSha256).Any(g => g.Count() > 1))
            throw new ArgumentException("Invalid S07 manifest schema, kind or approval catalog.");

        var failures = new List<string>();
        var review = catalog.Reviews.SingleOrDefault(r => r.ManifestSha256 == digest);
        if (!Named(m.Dataset) || !Named(m.Version) || !Digest(m.SourceSha256) ||
            !Uri.TryCreate(m.Source, UriKind.Absolute, out var source) || source.Host.Length == 0 ||
            source.Scheme != (m.Kind == "archive" ? "https" : "synthetic") || !DistinctNames(m.Evidence))
            failures.Add("UNVERIFIED_PROVENANCE");
        if (!Named(m.DataLicense) || !Named(m.LicenseEvidence) ||
            (m.Kind == "archive" && (m.DataLicense == "fixture" ||
             !Uri.TryCreate(m.LicenseEvidence, UriKind.Absolute, out var license) || license.Scheme != "https")))
            failures.Add("UNVERIFIED_DATA_LICENSE");
        if (!Named(m.CalibrationId) || !Digest(m.CalibrationSha256) || !Named(m.Unit))
            failures.Add("MISSING_CALIBRATION");
        if (!Named(m.InputTracer) || !Named(m.HeldOutTracer) ||
            string.Equals(m.InputTracer, m.HeldOutTracer, StringComparison.OrdinalIgnoreCase))
            failures.Add("TRACERS_NOT_DISTINCT");
        if (!DistinctNames(m.FitLineage) || !DistinctNames(m.HeldOutLineage) ||
            m.HeldOutLineage.Length < 2 ||
            m.FitLineage.Intersect(m.HeldOutLineage, StringComparer.OrdinalIgnoreCase).Any())
            failures.Add("UNVERIFIED_HOLDOUT_LINEAGE");
        if (!Digest(m.PairsSha256)) failures.Add("MISSING_RESIDUAL_INPUT_DIGEST");
        if (review is null || review.Scope != m.Kind + "-residual-replay" ||
            !review.PermissionVerified || !review.CalibrationVerified || !review.LineageVerified)
            failures.Add("MISSING_APPROVAL");
        return new(failures.Count == 0 ? "ELIGIBLE" : "NO_GO", m.Dataset, m.Kind, digest,
            catalogDigest, review?.ReviewId, failures, m.Evidence ?? []);
    }
}
