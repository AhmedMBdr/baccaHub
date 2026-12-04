using Web.BLL.ServicesInterfaces;

namespace Web.Infrastructure;

public sealed class InstructorDocumentStorage : IInstructorDocumentStorage
{
    private readonly IWebHostEnvironment _environment;

    public InstructorDocumentStorage(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    public async Task<string> SaveAsync(Stream content, string fileName, string contentType, CancellationToken cancellationToken = default)
    {
        var extension = Path.GetExtension(fileName);
        var storedFileName = $"{Guid.NewGuid():N}{extension}";
        var directory = Path.Combine(_environment.ContentRootPath, "App_Data", "InstructorDocs");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, storedFileName);

        try
        {
            await using var destination = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            await content.CopyToAsync(destination, cancellationToken);
        }
        catch (IOException)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            throw;
        }

        return Path.Combine("App_Data", "InstructorDocs", storedFileName).Replace(Path.DirectorySeparatorChar, '/');
    }

    public string GetFullPath(string relativePath)
    {
        var instructorDocumentsPath = Path.GetFullPath(Path.Combine(_environment.ContentRootPath, "App_Data", "InstructorDocs"));
        var fullPath = Path.GetFullPath(Path.Combine(_environment.ContentRootPath, relativePath.Replace('/', Path.DirectorySeparatorChar)));
        var allowedPrefix = instructorDocumentsPath + Path.DirectorySeparatorChar;
        if (!fullPath.StartsWith(allowedPrefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("The credential path is outside the instructor document directory.");
        }

        return fullPath;
    }

    public Task DeleteAsync(string relativePath, CancellationToken cancellationToken = default)
    {
        var fullPath = GetFullPath(relativePath);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }

        return Task.CompletedTask;
    }
}
