namespace AdaptivePilot;

static class AmbiguityControl
{
    // Coupling the three hidden assignments checks that an unchanged
    // observation transcript leads to unchanged actions and estimates.
    public static void Run(string root, Values policy)
    {
        using var raw = new BinaryWriter(File.Create(Path.Combine(root, "ambiguous.bin")));
        using var summary = File.CreateText(Path.Combine(root, "ambiguous.csv"));
        summary.WriteLine("order,readout,a,b,unknown");
        var sensors = new[] { Instrument.Ambiguous(), Instrument.Ambiguous(), Instrument.Ambiguous() };
        Tally[] valid = new Tally[3], misuse = new Tally[3];
        for (int session = 0; session < 8192; session++)
        {
            int? common = null;
            for (int i = 0; i < sensors.Length; i++)
            {
                Instrument sensor = sensors[i];
                sensor.Start(session);
                if (i == 0) FixedStudy.WriteInputs(raw, sensor);
                else if (!sensors[0].PotentialReadings.SequenceEqual(sensor.PotentialReadings))
                    throw new InvalidDataException("Mismatched coupled exposures");
                var start = sensor.FirstPair;
                var first = policy.Next(start, null);
                var next = sensor.Extend(start, first);
                var second = policy.Next(next, first);
                int plan = 4 * (int)first + (int)second;
                if (common is int expected && expected != plan)
                    throw new InvalidDataException("The schedule depended on hidden assignment");
                common = plan;
                var final = sensor.Extend(next, second);
                Choice guard = Ranking.Decide(final);
                Choice lost = Ranking.Decide(final with { Readout = Readout.FoldedBands });
                if (guard != Choice.Unknown || final.Live + 30 != 3600)
                    throw new InvalidDataException("Ambiguous input accepted or budget violated");
                valid[i].Add(guard);
                misuse[i].Add(lost);
                raw.Write((byte)plan);
                raw.Write((byte)guard);
                raw.Write((byte)lost);
            }
        }
        foreach (var order in Enum.GetValues<Order>())
        {
            summary.WriteLine($"{order},declared,{valid[(int)order]}");
            summary.WriteLine($"{order},mislabelled,{misuse[(int)order]}");
        }
    }
}
