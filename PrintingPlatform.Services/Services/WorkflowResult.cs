namespace PrintingPlatform.Web.Services;

public enum WorkflowOutcome
{
    Succeeded,
    NotFound,
    Invalid,
    Conflict,
    InvalidModelFile
}

public sealed record WorkflowResult(WorkflowOutcome Outcome, int? Id = null, string? Error = null)
{
    public static WorkflowResult Success(int id) => new(WorkflowOutcome.Succeeded, id);
    public static WorkflowResult Missing() => new(WorkflowOutcome.NotFound);
    public static WorkflowResult Invalid(string message) => new(WorkflowOutcome.Invalid, Error: message);
    public static WorkflowResult InvalidModelFile(string message) => new(WorkflowOutcome.InvalidModelFile, Error: message);
    public static WorkflowResult Conflict(string message) => new(WorkflowOutcome.Conflict, Error: message);
}
