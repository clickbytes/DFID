namespace DFID.Sim.Machine;

public sealed record PlacementDecision(int Id, int Bank, string Target, string LocalStatus,
    long LocalWorkingBytes, long ReadyNs, long ControllerNs, long StartNs, long EndNs,
    PlacementCost Cost);

public sealed record PlacementRun(string Policy, long ElapsedNs, long ControllerNs,
    long LinkBytes, long MetadataBytes, int LocalTiles, int Rejections, PlacementDecision[] Decisions);

public sealed record PlacementResult(string Model, string RankingStatus, PlacementProtocol Protocol,
    long Operations, PlacementRun[] Runs);

// Compare policy changes independently of numerical work. A bank has one hypothetical local engine.
public sealed class PlacementStudy(PlacementProtocol protocol)
{
    public PlacementResult Run(MachineTrace trace)
    {
        trace.Validate();
        protocol.Validate();
        var tiles = trace.Tiles.ToDictionary(t => t.Id);
        var successors = tiles.Keys.ToDictionary(id => id, _ => new List<int>());
        foreach (var t in trace.Tiles)
            foreach (int d in t.DependsOn) successors[d].Add(t.Id);
        return new("placement-uncalibrated-v1", "WITHHELD", protocol, trace.Tiles.Sum(t => t.Operations),
            new[] { "fixed-cpu", "fixed-local", "adaptive" }.Select(policy =>
                Schedule(policy, tiles, successors)).ToArray());
    }

    private PlacementRun Schedule(string policy, Dictionary<int, Tile> tiles, Dictionary<int, List<int>> successors)
    {
        var resources = new Reservations(protocol, policy);
        var pending = tiles.Values.ToDictionary(t => t.Id, t => t.DependsOn.Length);
        var ready = new PriorityQueue<Tile, (long Time, int Id)>();
        var decisions = new Dictionary<int, PlacementDecision>();

        foreach (var t in tiles.Values)
            if (pending[t.Id] == 0) ready.Enqueue(t, (t.ReleaseNs, t.Id));

        while (ready.TryDequeue(out var t, out var key))
        {
            var decision = resources.Assign(t, key.Time, tiles);
            decisions.Add(t.Id, decision);
            foreach (int id in successors[t.Id])
            {
                if (--pending[id] != 0) continue;
                var next = tiles[id];
                long parentsDone = next.DependsOn.Max(d => decisions[d].EndNs);
                ready.Enqueue(next, (Math.Max(next.ReleaseNs, parentsDone), id));
            }
        }
        if (decisions.Count != tiles.Count) throw new ArgumentException("Cyclic placement trace.");
        var rows = decisions.Values.ToArray();
        return new(policy, rows.Max(r => r.EndNs), rows.Sum(r => r.ControllerNs),
            rows.Sum(r => r.Cost.LinkBytes), rows.Sum(r => r.Cost.MetadataBytes),
            rows.Count(r => r.Target == "local"), rows.Count(r => r.LocalStatus == "capacity-rejected"), rows);
    }

    // One controller and a shared serialized link. Only the communication prefix uses the link.
    private sealed class Reservations(PlacementProtocol p, string policy)
    {
        private readonly PlacementModel model = new(p);
        private readonly long[] banks = new long[p.Banks];
        private long controller, cpu, link;

        public PlacementDecision Assign(Tile t, long ready, Dictionary<int, Tile> tiles)
        {
            checked
            {
                int bank = t.Id % p.Banks;
                long working = model.Footprint(t);
                bool consider = policy != "fixed-cpu";
                bool allowed = consider && working <= p.BankWorkingBytes;
                long decision = p.DispatchNs + (consider ? p.AdmissionNs : 0)
                    + (policy == "adaptive" ? p.SelectionNs : 0);
                controller = Math.Max(controller, ready) + decision;

                // Predecessors publish to their own banks. Stage each remote output once per edge.
                long remoteBytes = 0;
                int remoteCount = 0;
                long available = Math.Max(controller, Math.Max(banks[bank], link));
                foreach (int id in t.DependsOn)
                {
                    if (id % p.Banks == bank) continue;
                    remoteBytes += tiles[id].WriteBytes;
                    remoteCount++;
                    available = Math.Max(available, banks[id % p.Banks]);
                }
                var host = model.Cost(t, false, remoteBytes, remoteCount, consider && !allowed);
                var local = allowed ? model.Cost(t, true, remoteBytes, remoteCount, false) : null;
                long hostStart = Math.Max(cpu, available);
                bool selected = local != null && (policy == "fixed-local" ||
                    available + local.ServiceNs < hostStart + host.ServiceNs);
                var cost = selected ? local! : host;
                long start = selected ? available : hostStart;
                link = start + cost.LinkNs;
                long end = start + cost.ServiceNs;
                banks[bank] = end;
                foreach (int id in t.DependsOn)
                    if (id % p.Banks != bank) banks[id % p.Banks] = link + cost.MemoryNs;
                if (!selected) cpu = end;
                string status = !consider ? "not-requested" : !allowed ? "capacity-rejected" :
                    selected ? "selected" : "cpu-preferred";
                return new(t.Id, bank, selected ? "local" : "cpu", status, working, ready, decision, start, end, cost);
            }
        }
    }
}
