namespace CloudCapacity.CustomerLimits.Api.Models;

public sealed record CustomerLimitsResponseDto(long Cpu, long RamMiB, long StorageGiB, long PublicIp);
