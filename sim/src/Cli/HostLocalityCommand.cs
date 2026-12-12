using DFID.Sim.Machine;

namespace DFID.Sim.Cli;

internal static class HostLocalityCommand
{
    private const string Digest = "09a935dea9e6a3c17c7d2087cc9acf956d5d93773e4ab31b0d7bf5f850f4306d";

    public static void Check() => Console.WriteLine(Files.Json(HostLocalityStudy.Controls()));

    public static void Run(string path) =>
        HostCapture.Run<HostLocalityProtocol, LocalityResults>(path, Digest, "B7", HostLocalityStudy.Run);
}
