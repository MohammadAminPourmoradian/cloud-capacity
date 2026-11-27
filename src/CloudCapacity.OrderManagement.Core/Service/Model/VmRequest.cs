namespace CloudCapacity.OrderManagement.Core.Service.Model;

public sealed record VmRequest(int Cpu, int RamMiB, int StorageGiB, int PublicIpCount);
