using MediatR;
using System.Data;
using CloudCapacity.OrderManagement.Core.DAL.Repository.Ledger;
using CloudCapacity.OrderManagement.Core.DAL.Model;
using CloudCapacity.OrderManagement.Core.Enum;
using CloudCapacity.OrderManagement.Core.DAL.Model.Ledger;
using CloudCapacity.OrderManagement.Core.Enum.Ledger;
using CloudCapacity.OrderManagement.Core.Service.Model;

namespace CloudCapacity.OrderManagement.Service.CommandHandlers.Ledger;

public sealed record PostReservationLedgerCommand(Order Order, LedgerOperation Operation,
    List<ReservationDemand> Demand, DateTimeOffset Now, List<LedgerAccount> Stock, List<LedgerAccount> Balances)
    : IRequest;

public sealed class PostReservationLedgerCommandHandler(ILedgerAccountRepository accounts,
    ILedgerEntryRepository entries) : IRequestHandler<PostReservationLedgerCommand>
{
    public Task Handle(PostReservationLedgerCommand command, CancellationToken cancellationToken)
    {
        var (order, operation, demand, now, stockAccounts, balances) = command;
        var stock = new Dictionary<(string Region, ResourceType Resource), LedgerAccount>();
        foreach (var account in stockAccounts)
        {
            var key = (account.Region, account.Resource);
            stock.Add(key, account);
        }

        var customer = new Dictionary<(ResourceType Resource, LedgerPurpose Purpose), LedgerAccount>();
        foreach (var account in balances)
        {
            var key = (account.Resource, account.Purpose);
            customer.Add(key, account);
        }

        var entry = new LedgerEntry(order.Id, operation, now);
        foreach (var item in demand)
        {
            var reserved = GetCustomerAccount(customer, order.CustomerId, item.Resource, LedgerPurpose.Reserved);
            if (operation is LedgerOperation.Finalize or LedgerOperation.Release && reserved.Balance < item.Amount)
                throw new Exception("The reserved balance changed during the order transition.");

            switch (operation)
            {
                case LedgerOperation.Reserve:
                    entry.Transfer(stock[(item.Region, item.Resource)], reserved, item.Amount);
                    break;
                case LedgerOperation.Finalize:
                    var allocated = GetCustomerAccount(customer, order.CustomerId, item.Resource, LedgerPurpose.Allocated);
                    entry.Transfer(reserved, allocated, item.Amount);
                    break;
                case LedgerOperation.Release:
                    entry.Transfer(reserved, stock[(item.Region, item.Resource)], item.Amount);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(operation));
            }
        }

        entries.Add(entry);
        return Task.CompletedTask;
    }

    private LedgerAccount GetCustomerAccount(
        Dictionary<(ResourceType Resource, LedgerPurpose Purpose), LedgerAccount> customer,
        string customerId, ResourceType resource, LedgerPurpose purpose)
    {
        var key = (resource, purpose);
        if (customer.TryGetValue(key, out var account))
            return account;

        account = new LedgerAccount(customerId, LedgerAccount.GlobalRegion, resource, purpose);
        customer.Add(key, account);
        accounts.Add(account);
        return account;
    }
}
