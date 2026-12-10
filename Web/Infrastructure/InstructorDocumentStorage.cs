using Web.BLL.ServicesInterfaces;

namespace Web.Infrastructure;

/// <summary>
/// Stores instructor proof files under App_Data/InstructorDocs, outside wwwroot.
/// Files get a GUID name (no collisions, no user-controlled names) and the returned
/// relative path is what User.CredentialFilePath stores.
/// </summary>
public sealed class InstructorDocumentStorage : IInstructorDocumentStorage
{
    private readonly IWebHostEnvironment _environment;

    public InstructorDocumentStorage(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    public async Task<string> SaveAsync(Stream content, string fileName, string contentType, CancellationToken cancellationToken = default)
    {
        // Keep only the extension; the rest of the name is replaced with a GUID.
        // NOTE: extension validation is the caller's job (AuthService), not this method's.
        var extension = Path.GetExtension(fileName);
        var storedFileName = $"{Guid.NewGuid():N}{extension}";
        var directory = Path.Combine(_environment.ContentRootPath, "App_Data", "InstructorDocs");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, storedFileName);

        try
        {
            // CreateNew: never overwrite an existing file.
            await using var destination = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            await content.CopyToAsync(destination, cancellationToken);
        }
        catch (IOException)
        {
            // Do not leave a partially written file behind.
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            throw;
        }

        return Path.Combine("App_Data", "InstructorDocs", storedFileName).Replace(Path.DirectorySeparatorChar, '/');
    }

    /// <summary>
    /// Turns a stored relative path into an absolute path, but only if it resolves inside
    /// the InstructorDocs folder. This is the path-traversal guard: a DB value like
    /// "../../web.config" throws instead of being served.
    /// </summary>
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

    // Deleting goes through GetFullPath, so it inherits the same traversal guard.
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
