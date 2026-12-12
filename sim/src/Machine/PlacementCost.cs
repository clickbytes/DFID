namespace DFID.Sim.Machine;

// Hypothetical per-tile working budget. No input data are silently skipped.
public sealed record PlacementProtocol(string Schema, int Banks, long BankWorkingBytes, long BlockBytes,
    long MetadataPerBlock, long ControlBytes, long CoherencePerBlock, long CommitBytes,
    long LinkBytesPerNs, long MessageNs, long BankBytesPerNs, long CpuOpsPerNs, long LocalOpsPerNs,
    long DispatchNs, long AdmissionNs, long SelectionNs, long CommitNs)
{
    internal void Validate()
    {
        if (Schema != "dfid-placement/1" || Banks is < 1 or > 1024 ||
            BankWorkingBytes <= 0 || BlockBytes <= 0 || MetadataPerBlock <= 0 || ControlBytes <= 0 ||
            CoherencePerBlock <= 0 || CommitBytes <= 0 || LinkBytesPerNs <= 0 || MessageNs <= 0 ||
            BankBytesPerNs <= 0 || CpuOpsPerNs <= 0 || LocalOpsPerNs <= 0 ||
            DispatchNs <= 0 || AdmissionNs <= 0 || SelectionNs <= 0 || CommitNs <= 0)
            throw new ArgumentException("Expected dfid-placement/1, 1..1024 banks and positive costs.");
    }
}

public sealed record PlacementCost(long PayloadBytes, long MetadataBytes, long CoherenceBytes,
    long ControlBytes, long CommitBytes, long InterbankBytes, long LinkNs, long MemoryNs,
    long ComputeNs, long CommitNs)
{
    public long LinkBytes => checked(PayloadBytes + CoherenceBytes + ControlBytes + CommitBytes + InterbankBytes);
    public long ServiceNs => checked(LinkNs + MemoryNs + ComputeNs + CommitNs);
}

internal sealed class PlacementModel(PlacementProtocol spec)
{
    private static long Units(long amount, long rate) => 1 + (amount - 1) / rate;

    public long Footprint(Tile t)
    {
        checked
        {
            long blocks = Units(t.ReadBytes + t.WriteBytes, spec.BlockBytes);
            return blocks * (spec.BlockBytes + spec.MetadataPerBlock);
        }
    }

    public PlacementCost Cost(Tile t, bool local, long remoteBytes, int remoteCount, bool rejected)
    {
        checked
        {
            long reads = local ? t.ReadBytes : t.ReadBytes - t.CachedReadBytes;
            long bankTraffic = reads + t.WriteBytes;
            long blocks = Units(bankTraffic, spec.BlockBytes);
            long payload = local ? 0 : bankTraffic;
            long metadata = local ? blocks * spec.MetadataPerBlock : rejected ? spec.MetadataPerBlock : 0;
            long coherence = blocks * spec.CoherencePerBlock;
            long control = spec.ControlBytes * (1L + t.DependsOn.Length + (rejected ? 1 : 0));
            long messages = 2L + (rejected ? 1 : 0) + t.DependsOn.Length + remoteCount + (local ? 0 : reads == 0 ? 1 : 2);
            long linkBytes = payload + control + coherence + spec.CommitBytes + remoteBytes;
            long link = messages * spec.MessageNs + Units(linkBytes, spec.LinkBytesPerNs);
            // Staging remote inputs charges both source and destination memory traffic.
            long memory = Units(bankTraffic + metadata + 2 * remoteBytes, spec.BankBytesPerNs);
            long compute = Units(t.Operations, local ? spec.LocalOpsPerNs : spec.CpuOpsPerNs);
            return new(payload, metadata, coherence, control, spec.CommitBytes, remoteBytes, link,
                memory, compute, spec.CommitNs);
        }
    }
}
