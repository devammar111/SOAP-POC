using MediatR;

namespace Accounting.SoapApi.Services;

public sealed class SoapDispatcher(IHttpContextAccessor context)
{
    public Task<T> Send<T>(Func<IRequest<T>> request)
    {
        var http = context.HttpContext ?? throw new InvalidOperationException("The SOAP request has no HTTP context.");
        // CoreWCF creates a service instance scope. Use the HTTP scope that authenticated the request.
        var mediator = http.RequestServices.GetRequiredService<ISender>();
        return mediator.Send(request(), http.RequestAborted);
    }

    public async Task<TWire> Send<T, TWire>(Func<IRequest<T>> request, Func<T, TWire> map) =>
        map(await Send(request));
}
