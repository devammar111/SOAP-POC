using CoreWCF;
using Accounting.SoapApi.Contracts;
using App = Accounting.Application;

namespace Accounting.SoapApi.Services;

[ServiceContract(Name = "IAuthSoapService", Namespace = "urn:accounting:auth:v1")]
public interface IAuthSoapService
{
    [OperationContract(Action = "urn:accounting:auth:v1/Login", ReplyAction = "urn:accounting:auth:v1/LoginResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<TokenView> Login(LoginInput request);

    [OperationContract(Action = "urn:accounting:auth:v1/RefreshToken", ReplyAction = "urn:accounting:auth:v1/RefreshTokenResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<TokenView> RefreshToken(RefreshInput request);

    [OperationContract(Action = "urn:accounting:auth:v1/RevokeToken", ReplyAction = "urn:accounting:auth:v1/RevokeTokenResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<Acknowledgement> RevokeToken(RefreshInput request);

    [OperationContract(Action = "urn:accounting:auth:v1/ChangePassword", ReplyAction = "urn:accounting:auth:v1/ChangePasswordResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<Acknowledgement> ChangePassword(ChangePasswordInput request);

    [OperationContract(Action = "urn:accounting:auth:v1/GetCurrentUser", ReplyAction = "urn:accounting:auth:v1/GetCurrentUserResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<UserView> GetCurrentUser(EmptyInput request);
}

public sealed class AuthSoapService(SoapDispatcher dispatcher) : IAuthSoapService
{
    public Task<TokenView> Login(LoginInput request) =>
        dispatcher.Send(() => new App.Login(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<TokenView> RefreshToken(RefreshInput request) =>
        dispatcher.Send(() => new App.RefreshToken(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<Acknowledgement> RevokeToken(RefreshInput request) =>
        dispatcher.Send(() => new App.RevokeToken(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<Acknowledgement> ChangePassword(ChangePasswordInput request) =>
        dispatcher.Send(() => new App.ChangePassword(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<UserView> GetCurrentUser(EmptyInput request) =>
        dispatcher.Send(() => new App.GetCurrentUser(SoapMapping.ToApp(request)), SoapMapping.ToWire);
}
