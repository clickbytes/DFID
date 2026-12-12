namespace DFID.Sim.Cli;

internal sealed class RunDirectory(string path)
{
    public void Save<T>(string name, T value) => SaveText(name, Files.Json(value));
    public void SaveText(string name, string text) => File.WriteAllText(Path.Combine(path, name + ".json"), text);

    public static void Create(string dir, Action<RunDirectory> write)
    {
        if (Directory.Exists(dir) || File.Exists(dir)) throw new ArgumentException("Choose a new output directory.");
        string target = Path.TrimEndingDirectorySeparator(Path.GetFullPath(dir));
        string temp = target + "." + Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(temp);
        try
        {
            write(new RunDirectory(temp));
            Directory.Move(temp, target);
        }
        finally { if (Directory.Exists(temp)) Directory.Delete(temp, true); }
    }
}
