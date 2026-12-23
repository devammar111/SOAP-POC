using MediatR;

namespace Accounting.Application;

public sealed record CreateAccountingPeriod(PeriodInput Input) : ICommand<PeriodView>
{
    public string Permission => "AccountingPeriods.Manage";
    object IOperation.Input => Input;
}

public sealed record GetAccountingPeriodById(EntityKey Input) : IQuery<PeriodView>
{
    public string Permission => "AccountingPeriods.Read";
    object IOperation.Input => Input;
}

public sealed record GetAccountingPeriods(PageInput Input) : IQuery<PagedPeriodView>
{
    public string Permission => "AccountingPeriods.Read";
    object IOperation.Input => Input;
}

public sealed record UpdateAccountingPeriod(PeriodChange Input) : ICommand<PeriodView>
{
    public string Permission => "AccountingPeriods.Manage";
    object IOperation.Input => Input;
}

public sealed record DeleteAccountingPeriod(EntityKey Input) : ICommand<Acknowledgement>
{
    public string Permission => "AccountingPeriods.Manage";
    object IOperation.Input => Input;
}

internal sealed class PeriodsHandlers(PeriodsOperations operations) :
    IRequestHandler<CreateAccountingPeriod, PeriodView>,
    IRequestHandler<GetAccountingPeriodById, PeriodView>,
    IRequestHandler<GetAccountingPeriods, PagedPeriodView>,
    IRequestHandler<UpdateAccountingPeriod, PeriodView>,
    IRequestHandler<DeleteAccountingPeriod, Acknowledgement>
{
    public Task<PeriodView> Handle(CreateAccountingPeriod request, CancellationToken cancellationToken) =>
        operations.CreateAccountingPeriod(request.Input, cancellationToken);

    public Task<PeriodView> Handle(GetAccountingPeriodById request, CancellationToken cancellationToken) =>
        operations.GetAccountingPeriodById(request.Input, cancellationToken);

    public Task<PagedPeriodView> Handle(GetAccountingPeriods request, CancellationToken cancellationToken) =>
        operations.GetAccountingPeriods(request.Input, cancellationToken);

    public Task<PeriodView> Handle(UpdateAccountingPeriod request, CancellationToken cancellationToken) =>
        operations.UpdateAccountingPeriod(request.Input, cancellationToken);

    public Task<Acknowledgement> Handle(DeleteAccountingPeriod request, CancellationToken cancellationToken) =>
        operations.DeleteAccountingPeriod(request.Input, cancellationToken);
}
