using System.Collections.ObjectModel;
using System.Runtime.Serialization;
using System.Xml;
using Accounting.Application;
using Accounting.Domain;
using Accounting.SoapApi.Contracts;
using CoreWCF;
using CoreWCF.Channels;
using CoreWCF.Description;
using CoreWCF.Dispatcher;

namespace Accounting.SoapApi.Services;

internal sealed class SoapDispatchBehavior(IHttpContextAccessor http, ILogger<SoapDispatchBehavior> logger)
    : IServiceBehavior, IDispatchMessageInspector, IErrorHandler
{
    public void AddBindingParameters(ServiceDescription description, ServiceHostBase host,
        Collection<ServiceEndpoint> endpoints, BindingParameterCollection parameters) { }

    public void Validate(ServiceDescription description, ServiceHostBase host) { }

    public void ApplyDispatchBehavior(ServiceDescription description, ServiceHostBase host)
    {
        foreach (var dispatcher in host.ChannelDispatchers.OfType<ChannelDispatcher>())
        {
            dispatcher.ErrorHandlers.Add(this);
            foreach (var endpoint in dispatcher.Endpoints)
                endpoint.DispatchRuntime.MessageInspectors.Add(this);
        }
    }

    public object? AfterReceiveRequest(ref Message request, IClientChannel channel, InstanceContext instanceContext)
    {
        if (request.Headers.Action is not { } action || !ServiceRegistry.Permissions.TryGetValue(action, out var permission))
            return null;

        if (permission == "Anonymous") return null;
        var session = http.HttpContext?.RequestServices.GetService<CallerSession>();
        Rules.Require(session?.Identity is not null, "UNAUTHENTICATED", "A valid bearer token is required.");
        Rules.Require(permission == "Authenticated" || session!.Identity!.Permissions.Contains(permission),
            "FORBIDDEN", "The caller lacks permission to perform this operation.");
        return null;
    }

    public void BeforeSendReply(ref Message reply, object correlationState) { }

    public bool HandleError(Exception error) => true;

    public void ProvideFault(Exception error, MessageVersion version, ref Message fault)
    {
        var context = http.HttpContext;
        var correlation = context?.RequestServices.GetService<CallerSession>()?.CorrelationId
            ?? Guid.NewGuid().ToString("N");
        var known = error switch
        {
            AccountingException e => (e.Code, e.Message),
            RequestValidationException => ("VALIDATION_ERROR", "Request validation failed."),
            SerializationException or XmlException or ProtocolException => ("VALIDATION_ERROR", "The SOAP message is invalid."),
            OverflowException => ("VALIDATION_ERROR", "An amount exceeds the supported range."),
            OperationCanceledException => ("REQUEST_CANCELLED", "The request was cancelled or timed out."),
            _ => ("INTERNAL_SERVER_ERROR", "An internal error occurred.")
        };
        if (known.Item1 == "INTERNAL_SERVER_ERROR")
            logger.LogError("SOAP failure {ExceptionType} ({CorrelationId}) at {StackTrace}",
                error.GetType().FullName, correlation, error.StackTrace);
        var detail = new AccountingFault
        {
            ErrorCode = known.Item1,
            Message = known.Item2,
            CorrelationId = correlation,
            ValidationErrors = error is RequestValidationException validation
                ? validation.Errors.Select(pair => new ValidationError { Field = pair.Key, Messages = pair.Value }).ToArray()
                : []
        };
        var code = known.Item1 == "INTERNAL_SERVER_ERROR"
            ? FaultCode.CreateReceiverFaultCode(known.Item1, XmlNamespaces.Fault)
            : FaultCode.CreateSenderFaultCode(known.Item1, XmlNamespaces.Fault);
        var typed = new FaultException<AccountingFault>(detail, new FaultReason(detail.Message), code, XmlNamespaces.FaultAction);
        fault = Message.CreateMessage(version, typed.CreateMessageFault(), XmlNamespaces.FaultAction);
    }
}
