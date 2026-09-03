using ERP.Modules.WarehouseManagement.Application.Waves.Dtos;
using ERP.Modules.WarehouseManagement.Domain.Waves;

namespace ERP.Modules.WarehouseManagement.Application.Waves.Mapping;

public static class WaveMapping
{
    public static WaveLineDto ToDto(this WaveLine line) => new(line.Id, line.PickListId, line.ShipmentId);

    public static WaveDto ToDto(this Wave wave) => new(
        wave.Id, wave.WarehouseId, wave.Priority.ToString(), wave.Status.ToString(), wave.Remark,
        wave.Lines.Select(l => l.ToDto()).ToList());
}
