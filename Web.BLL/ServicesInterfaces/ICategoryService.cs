using Web.BLL.DTOs;

namespace Web.BLL.ServicesInterfaces
{
    public interface ICategoryService
    {
        Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<CategoryDto?> GetForEditAsync(int id, CancellationToken cancellationToken = default);
        Task<OperationResult> CreateAsync(CategoryDto dto, CancellationToken cancellationToken = default);
        Task<OperationResult> UpdateAsync(int id, CategoryDto dto, CancellationToken cancellationToken = default);
        Task<OperationResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
    }
}
