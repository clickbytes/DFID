using AdaptivePilot;

try
{
    switch (args)
    {
        case ["check"]: Checks.Run(); break;
        case ["trace", var cell, var session] when int.TryParse(cell, out var i) && int.TryParse(session, out var t):
            FeedbackTrace.Print(i, t);
            break;
        case ["transfer", var transfer]: Evidence.Run(transfer, TransferStudy.Run); break;
        case ["budget", var baseline, var planner, var study]:
            BudgetStudy.Run(baseline, planner, study);
            break;
        case ["feedback", var original, var fitted, var fresh]:
            FeedbackStudy.Run(original, fitted, fresh);
            break;
        case ["plan", var planning]: Evidence.Run(planning, Planning.Train); break;
        case ["assess", var frozen, var assessment]: Comparison.Assess(frozen, assessment); break;
        case ["select", var policy, var selection]: Comparison.Select(policy, selection); break;
        case ["train", var training]: Evidence.Run(training, Training.Run); break;
        case ["fixed", var output]: Evidence.Run(output, FixedStudy.Run); break;
        default: throw new ArgumentException("Expected check, trace CELL SESSION, plan|train|fixed|transfer NEW_DIRECTORY, select|assess POLICY_CSV NEW_DIRECTORY or feedback|budget POLICY_CSV PLANNING_CSV NEW_DIRECTORY");
    }
    return 0;
}
catch (Exception error) when (error is ArgumentException or IOException or InvalidDataException)
{
    Console.Error.WriteLine(error.Message);
    return 2;
}
