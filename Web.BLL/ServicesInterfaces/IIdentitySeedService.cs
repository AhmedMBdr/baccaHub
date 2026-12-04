namespace Web.BLL.ServicesInterfaces
{
    public interface IIdentitySeedService
    {
        Task SeedAsync(
            string? email,
            string? password,
            string? fullName,
            string? instructorEmail = null,
            string? instructorPassword = null,
            string? instructorFullName = null);
    }
}