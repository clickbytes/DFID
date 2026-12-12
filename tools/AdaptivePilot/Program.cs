using AdaptivePilot;

try
{
    switch (args)
    {
        case ["check"]: Checks.Run(); break;
        case ["train", var training]: Evidence.Run(training, Training.Run); break;
        case ["fixed", var output]: Evidence.Run(output, FixedStudy.Run); break;
        default: throw new ArgumentException("Expected check, train NEW_DIRECTORY or fixed NEW_DIRECTORY");
    }
    return 0;
}
catch (Exception error) when (error is ArgumentException or IOException or InvalidDataException)
{
    Console.Error.WriteLine(error.Message);
    return 2;
}
