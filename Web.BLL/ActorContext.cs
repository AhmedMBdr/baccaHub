namespace Web.BLL;

/// <summary>
/// The acting user a service call runs as: an admin, or an instructor with their id.
/// Built from the auth cookie's claims in the area base controllers - never from user input.
/// Services use it to scope queries, e.g. instructors only see their own courses.
/// </summary>
public sealed record ActorContext(bool IsAdmin, string? InstructorId);
