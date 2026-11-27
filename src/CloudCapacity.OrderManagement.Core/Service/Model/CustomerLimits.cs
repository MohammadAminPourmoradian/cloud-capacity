using CloudCapacity.OrderManagement.Core.Enum;

namespace CloudCapacity.OrderManagement.Core.Service.Model;

public sealed record CustomerLimits(long Cpu, long RamMiB, long StorageGiB, long PublicIp)
{
    public long For(ResourceType resource) => resource switch
    {
        ResourceType.Cpu => Cpu,
        ResourceType.RamMiB => RamMiB,
        ResourceType.StorageGiB => StorageGiB,
        ResourceType.PublicIp => PublicIp,
        _ => throw new ArgumentOutOfRangeException(nameof(resource))
    };
}
