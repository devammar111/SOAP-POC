using CoreWCF;
using Accounting.SoapApi.Contracts;
using App = Accounting.Application;

namespace Accounting.SoapApi.Services;

[ServiceContract(Name = "IUserManagementSoapService", Namespace = "urn:accounting:users:v1")]
public interface IUserManagementSoapService
{
    [OperationContract(Action = "urn:accounting:users:v1/CreateUser", ReplyAction = "urn:accounting:users:v1/CreateUserResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<UserView> CreateUser(UserInput request);

    [OperationContract(Action = "urn:accounting:users:v1/GetUserById", ReplyAction = "urn:accounting:users:v1/GetUserByIdResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<UserView> GetUserById(EntityKey request);

    [OperationContract(Action = "urn:accounting:users:v1/GetUsers", ReplyAction = "urn:accounting:users:v1/GetUsersResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<PagedUserView> GetUsers(PageInput request);

    [OperationContract(Action = "urn:accounting:users:v1/SetUserRoles", ReplyAction = "urn:accounting:users:v1/SetUserRolesResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<UserView> SetUserRoles(UserRolesInput request);

    [OperationContract(Action = "urn:accounting:users:v1/RemoveUser", ReplyAction = "urn:accounting:users:v1/RemoveUserResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<Acknowledgement> RemoveUser(EntityKey request);
}

public sealed class UserManagementSoapService(SoapDispatcher dispatcher) : IUserManagementSoapService
{
    public Task<UserView> CreateUser(UserInput request) =>
        dispatcher.Send(() => new App.CreateUser(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<UserView> GetUserById(EntityKey request) =>
        dispatcher.Send(() => new App.GetUserById(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<PagedUserView> GetUsers(PageInput request) =>
        dispatcher.Send(() => new App.GetUsers(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<UserView> SetUserRoles(UserRolesInput request) =>
        dispatcher.Send(() => new App.SetUserRoles(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<Acknowledgement> RemoveUser(EntityKey request) =>
        dispatcher.Send(() => new App.RemoveUser(SoapMapping.ToApp(request)), SoapMapping.ToWire);
}
