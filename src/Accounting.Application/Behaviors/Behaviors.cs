using System.Diagnostics;
using System.Diagnostics.Metrics;
using Accounting.Domain;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Accounting.Application;

public sealed class RequestValidationException(IDictionary<string, string[]> errors) : Exception("Request validation failed.")
{
    public IDictionary<string, string[]> Errors { get; } = errors;
}

public sealed class InputValidator : AbstractValidator<IOperation>
{
    public InputValidator()
    {
        RuleFor(operation => operation.Input).NotNull();

        When(operation => operation.Input is LoginInput, () =>
        {
            RuleFor(operation => ((LoginInput)operation.Input).UsernameOrEmail).NotEmpty().MaximumLength(254);
            RuleFor(operation => ((LoginInput)operation.Input).Password).NotEmpty().MaximumLength(512);
            RuleFor(operation => ((LoginInput)operation.Input).OrganizationId).NotEmpty();
        });

        When(operation => operation.Input is RefreshInput, () =>
            RuleFor(operation => ((RefreshInput)operation.Input).RefreshToken).NotEmpty().MaximumLength(256));

        When(operation => operation.Input is UserInput, () =>
        {
            RuleFor(operation => ((UserInput)operation.Input).Username).NotEmpty().MaximumLength(100);
            RuleFor(operation => ((UserInput)operation.Input).Email).NotEmpty().MaximumLength(254).EmailAddress();
            RuleFor(operation => ((UserInput)operation.Input).Password).NotEmpty().MaximumLength(512);
        });

        When(operation => operation.Input is ChangePasswordInput, () =>
        {
            RuleFor(operation => ((ChangePasswordInput)operation.Input).CurrentPassword).NotEmpty().MaximumLength(512);
            RuleFor(operation => ((ChangePasswordInput)operation.Input).NewPassword).NotEmpty().MaximumLength(512);
        });
    }
}

public sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<IOperation>> validators)
    : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        if (request is IOperation operation)
        {
            var results = await Task.WhenAll(validators.Select(validator => validator.ValidateAsync(operation, ct)));
            var errors = results.SelectMany(result => result.Errors).GroupBy(error => error.PropertyName)
                .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).ToArray());
            if (errors.Count > 0) throw new RequestValidationException(errors);
        }
        return await next(ct);
    }
}

public sealed class AuthorizationBehavior<TRequest, TResponse>(CallerSession caller, IOperationAuthorization authorization)
    : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        if (request is IOperation { Permission: not "Anonymous" } operation)
        {
            Rules.Require(caller.Identity is not null, "UNAUTHENTICATED", "A valid bearer token is required.");
            Rules.Require(await authorization.Allows(operation.Permission, ct), "FORBIDDEN",
                "The caller lacks permission to perform this operation.");
        }

        return await next(ct);
    }
}

public sealed class TransactionBehavior<TRequest, TResponse>(IAccountingStore store, CallerSession caller)
    : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    public Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct) =>
        request is ICommand<TResponse> and not Login
        ? store.Transact(caller.Identity?.OrganizationId, () => next(ct), ct)
        : request is IQuery<TResponse> { Permission: "Ledger.Read" or "Reports.Read" }
            ? store.Snapshot(() => next(ct), ct)
            : next(ct);
}

public static class AccountingTelemetry
{
    public const string Name = "Accounting.Application";
    public static readonly ActivitySource Activities = new(Name);
    private static readonly Meter Meter = new(Name);
    public static readonly Histogram<double> Duration = Meter.CreateHistogram<double>("accounting.operation.duration", "ms");
}

public sealed class OperationsBehavior<TRequest, TResponse>(ILogger<OperationsBehavior<TRequest, TResponse>> logger,
    CallerSession caller) : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        var name = typeof(TRequest).Name;
        using var activity = AccountingTelemetry.Activities.StartActivity(name);
        var start = Stopwatch.GetTimestamp();
        var outcome = "success";
        try
        {
            return await next(ct);
        }
        catch
        {
            outcome = "error";
            activity?.SetStatus(ActivityStatusCode.Error);
            throw;
        }
        finally
        {
            var elapsed = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            AccountingTelemetry.Duration.Record(elapsed, new KeyValuePair<string, object?>("operation", name),
                new KeyValuePair<string, object?>("outcome", outcome));
            logger.LogInformation("Accounting operation {Operation} {Outcome} in {ElapsedMs} ms for {UserId} in {OrganizationId} ({CorrelationId})",
                name, outcome, elapsed, caller.Identity?.UserId, caller.Identity?.OrganizationId, caller.CorrelationId);
        }
    }
}
