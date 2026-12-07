namespace Web.BLL;

/// <summary>The acting user a service call runs as: an admin, or an instructor with their id.</summary>
public sealed record ActorContext(bool IsAdmin, string? InstructorId);
