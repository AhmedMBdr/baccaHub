namespace Web.DAL.Entities;

public class Certificate
{
    public int CertificateId { get; set; }
    public int EnrollmentId { get; set; }
    public string CertificateCode { get; set; } = null!;
    public DateTime IssuedAt { get; set; }
}
