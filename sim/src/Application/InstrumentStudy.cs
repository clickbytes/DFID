using DFID.Sim.Core;

namespace DFID.Sim.Application;

public sealed record InstrumentSettings(string Schema, int Side, int FirstSeed, int Pairs, long FrameIntervalNs,
    double PsfWingFraction, int Bin, double ElectronsPerUnit, double ReadSd, double MissingFraction, double EndGain)
{
    public void Validate()
    {
        if (Schema != "dfid-s04/2" || Side is < 4 or > 64 || Pairs is < 2 or > 32 ||
            FirstSeed < 0 || FirstSeed > 100 - Pairs || FrameIntervalNs <= 0 ||
            FrameIntervalNs > long.MaxValue / (Pairs * 2) ||
            !(PsfWingFraction is >= 0 and <= 1 && Bin is >= 1 and <= 4 && Side % Bin == 0 &&
              ElectronsPerUnit is >= 0.25 and <= 4 && ReadSd is >= 0.01 and <= 100 &&
              MissingFraction is >= 0 and <= 1 && EndGain is >= 0.5 and <= 2))
            throw new ArgumentException("Unsupported S04 settings. See docs/INSTRUMENT.md for limits.");
    }
}

public enum Response { Ideal, Psf, Sampling, Poisson, Read, Missing, Drift, Combined }

public sealed record DetectorImage(int Side, double Gain, double[] ExpectedElectrons,
    double?[] RawCounts, double?[] CalibratedElectrons);

public interface IInstrumentResponse
{
    DetectorImage Capture(Observation input, InstrumentSettings settings, int pair, Response effect);
}

public sealed record InstrumentFrame(string Depth, int Seed, Observation Scene, Workload Trace,
    Dictionary<Response, DetectorImage> Images);

public sealed record InstrumentStudyResult(InstrumentFrame[] Frames, bool EquivalentImages,
    bool ProbeCorrect, Dictionary<string, DetectorDiagnostics> Cases)
{
    public bool QualityPassed => EquivalentImages && ProbeCorrect && Cases.Values.All(x => x.Passed);
}

public sealed class InstrumentStudy(IProjector projector, IInstrumentResponse detector)
{
    public InstrumentStudyResult Run(InstrumentSettings settings)
    {
        settings.Validate();
        var effects = Enum.GetValues<Response>();
        var diagnostics = effects.ToDictionary(effect => effect, _ => new DetectorChecks());
        var frames = new List<InstrumentFrame>();
        bool equivalent = true, probeCorrect = true;
        for (int pair = 0; pair < settings.Pairs; pair++)
        {
            int seed = settings.FirstSeed + pair;
            InstrumentFrame Render(string depth)
            {
                var (data, trace) = projector.Project(settings.Side, seed, depth, true);
                probeCorrect &= BlindInference.Run(data).Depth == depth;
                var image = data with { NearColumnSum = null };
                equivalent &= BlindInference.Run(image).Status == "UNKNOWN";
                return new(depth, seed, data, trace, effects.ToDictionary(effect => effect,
                    effect => detector.Capture(image, settings, pair, effect)));
            }

            var near = Render("near");
            var far = Render("far");
            frames.Add(near);
            frames.Add(far);
            foreach (var effect in effects)
            {
                var a = near.Images[effect];
                var b = far.Images[effect];
                equivalent &= a.RawCounts.SequenceEqual(b.RawCounts) &&
                              a.CalibratedElectrons.SequenceEqual(b.CalibratedElectrons);
                // Common random numbers make the pair one realization of detector noise.
                diagnostics[effect].Accumulate(near.Scene, settings, effect, a);
            }
        }
        var shuffled = frames.ToArray();
        new Random(9000 + settings.FirstSeed).Shuffle(shuffled);
        return new(shuffled, equivalent, probeCorrect,
            diagnostics.ToDictionary(d => d.Key.ToString().ToLowerInvariant(), d => d.Value.Report()));
    }
}
