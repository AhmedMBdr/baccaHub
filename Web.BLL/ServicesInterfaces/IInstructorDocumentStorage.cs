namespace Web.BLL.ServicesInterfaces;

public interface IInstructorDocumentStorage
{
    Task<string> SaveAsync(Stream content, string fileName, string contentType, CancellationToken cancellationToken = default);
    string GetFullPath(string relativePath);
    Task DeleteAsync(string relativePath, CancellationToken cancellationToken = default);
}
