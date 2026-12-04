namespace Web.BLL.DTOs;

public sealed class CertificateSummaryDto
{
    public string CertificateCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public string InstructorName { get; set; } = string.Empty;
    public DateTime IssuedAt { get; set; }
}

public sealed class CertificateViewDto
{
    public string CertificateCode { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public string InstructorName { get; set; } = string.Empty;
    public DateTime IssuedAt { get; set; }
}
