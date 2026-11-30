namespace Web.BLL.ServicesInterfaces
{
    public interface IIdentitySeedService
    {
        Task SeedAsync(string? email, string? password, string? fullName);
    }
}