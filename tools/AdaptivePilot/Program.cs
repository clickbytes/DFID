using AdaptivePilot;

try
{
    switch (args)
    {
        case ["check"]: Checks.Run(); break;
        case ["select", var policy, var selection]: Comparison.Select(policy, selection); break;
        case ["train", var training]: Evidence.Run(training, Training.Run); break;
        case ["fixed", var output]: Evidence.Run(output, FixedStudy.Run); break;
        default: throw new ArgumentException("Expected check, train NEW_DIRECTORY, fixed NEW_DIRECTORY or select POLICY_CSV NEW_DIRECTORY");
    }
    return 0;
}
catch (Exception error) when (error is ArgumentException or IOException or InvalidDataException)
{
    Console.Error.WriteLine(error.Message);
    return 2;
}
