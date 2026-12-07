using Web.BLL.DTOs;

namespace Web.BLL.ServicesInterfaces;

public interface IPlatformSettingService
{
    Task<PlatformSettingDto?> GetAsync(CancellationToken cancellationToken = default);
    Task<OperationResult> UpdateAsync(string adminId, PlatformSettingUpdateDto dto, CancellationToken cancellationToken = default);
}