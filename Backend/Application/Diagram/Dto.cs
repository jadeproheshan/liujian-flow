namespace Flow;

public record Summary(int Id, string Title, string Creator, int OwnerId, string Owner, int? FolderId, int CurrentVersion, DateTime CreatedAt, DateTime UpdatedAt, DateTime? DeletedAt, long Size);
public record Draft(string Title, int? FolderId, string? Xml);
public record SaveRequest(string Xml, int BaseVersion);
public record Change(string? Title, int? FolderId);
