namespace Flow;

public class OperationLog
{
    public int Id { get; set; }
    public int? OperatorId { get; set; }
    public string Action { get; set; } = "";
    public string? TargetType { get; set; }
    public int? TargetId { get; set; }
    public bool IsSuccess { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
