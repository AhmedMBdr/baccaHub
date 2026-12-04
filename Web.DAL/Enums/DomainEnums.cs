namespace Web.DAL.Enums;

public enum AccountStatus
{
    Active = 1,
    PendingApproval = 2,
    Rejected = 3,
    Deactivated = 4
}

public enum ContentApprovalStatus
{
    Draft = 0,
    PendingApproval = 1,
    Approved = 2,
    Rejected = 3
}

public enum PayoutStatus
{
    Pending = 1,
    Transferred = 2,
    Rejected = 3
}

public enum TicketStatus
{
    Open = 1,
    InProgress = 2,
    Resolved = 3,
    Closed = 4
}
