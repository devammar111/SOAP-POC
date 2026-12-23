using CoreWCF;
using Accounting.SoapApi.Contracts;
using App = Accounting.Application;

namespace Accounting.SoapApi.Services;

[ServiceContract(Name = "IOrganizationSoapService", Namespace = "urn:accounting:organizations:v1")]
public interface IOrganizationSoapService
{
    [OperationContract(Action = "urn:accounting:organizations:v1/CreateOrganization", ReplyAction = "urn:accounting:organizations:v1/CreateOrganizationResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<OrganizationView> CreateOrganization(OrganizationInput request);

    [OperationContract(Action = "urn:accounting:organizations:v1/GetOrganizationById", ReplyAction = "urn:accounting:organizations:v1/GetOrganizationByIdResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<OrganizationView> GetOrganizationById(EntityKey request);

    [OperationContract(Action = "urn:accounting:organizations:v1/GetOrganizations", ReplyAction = "urn:accounting:organizations:v1/GetOrganizationsResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<PagedOrganizationView> GetOrganizations(PageInput request);

    [OperationContract(Action = "urn:accounting:organizations:v1/UpdateOrganization", ReplyAction = "urn:accounting:organizations:v1/UpdateOrganizationResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<OrganizationView> UpdateOrganization(OrganizationChange request);

    [OperationContract(Action = "urn:accounting:organizations:v1/DeleteOrganization", ReplyAction = "urn:accounting:organizations:v1/DeleteOrganizationResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<Acknowledgement> DeleteOrganization(EntityKey request);

    [OperationContract(Action = "urn:accounting:organizations:v1/CreateAccountingSettings", ReplyAction = "urn:accounting:organizations:v1/CreateAccountingSettingsResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<SettingsView> CreateAccountingSettings(SettingsInput request);

    [OperationContract(Action = "urn:accounting:organizations:v1/GetAccountingSettings", ReplyAction = "urn:accounting:organizations:v1/GetAccountingSettingsResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<SettingsView> GetAccountingSettings(EmptyInput request);

    [OperationContract(Action = "urn:accounting:organizations:v1/UpdateAccountingSettings", ReplyAction = "urn:accounting:organizations:v1/UpdateAccountingSettingsResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<SettingsView> UpdateAccountingSettings(SettingsInput request);

    [OperationContract(Action = "urn:accounting:organizations:v1/DeleteAccountingSettings", ReplyAction = "urn:accounting:organizations:v1/DeleteAccountingSettingsResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<Acknowledgement> DeleteAccountingSettings(EmptyInput request);

    [OperationContract(Action = "urn:accounting:organizations:v1/CreateAccountMapping", ReplyAction = "urn:accounting:organizations:v1/CreateAccountMappingResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<MappingView> CreateAccountMapping(MappingInput request);

    [OperationContract(Action = "urn:accounting:organizations:v1/GetAccountMapping", ReplyAction = "urn:accounting:organizations:v1/GetAccountMappingResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<MappingView> GetAccountMapping(MappingKey request);

    [OperationContract(Action = "urn:accounting:organizations:v1/GetAccountMappings", ReplyAction = "urn:accounting:organizations:v1/GetAccountMappingsResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<MappingView[]> GetAccountMappings(EmptyInput request);

    [OperationContract(Action = "urn:accounting:organizations:v1/UpdateAccountMapping", ReplyAction = "urn:accounting:organizations:v1/UpdateAccountMappingResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<MappingView> UpdateAccountMapping(MappingInput request);

    [OperationContract(Action = "urn:accounting:organizations:v1/DeleteAccountMapping", ReplyAction = "urn:accounting:organizations:v1/DeleteAccountMappingResponse")]
    [FaultContract(typeof(AccountingFault), Name = "AccountingFault", Namespace = XmlNamespaces.Fault, Action = XmlNamespaces.FaultAction)]
    Task<Acknowledgement> DeleteAccountMapping(MappingKey request);
}

public sealed class OrganizationSoapService(SoapDispatcher dispatcher) : IOrganizationSoapService
{
    public Task<OrganizationView> CreateOrganization(OrganizationInput request) =>
        dispatcher.Send(() => new App.CreateOrganization(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<OrganizationView> GetOrganizationById(EntityKey request) =>
        dispatcher.Send(() => new App.GetOrganizationById(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<PagedOrganizationView> GetOrganizations(PageInput request) =>
        dispatcher.Send(() => new App.GetOrganizations(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<OrganizationView> UpdateOrganization(OrganizationChange request) =>
        dispatcher.Send(() => new App.UpdateOrganization(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<Acknowledgement> DeleteOrganization(EntityKey request) =>
        dispatcher.Send(() => new App.DeleteOrganization(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<SettingsView> CreateAccountingSettings(SettingsInput request) =>
        dispatcher.Send(() => new App.CreateAccountingSettings(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<SettingsView> GetAccountingSettings(EmptyInput request) =>
        dispatcher.Send(() => new App.GetAccountingSettings(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<SettingsView> UpdateAccountingSettings(SettingsInput request) =>
        dispatcher.Send(() => new App.UpdateAccountingSettings(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<Acknowledgement> DeleteAccountingSettings(EmptyInput request) =>
        dispatcher.Send(() => new App.DeleteAccountingSettings(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<MappingView> CreateAccountMapping(MappingInput request) =>
        dispatcher.Send(() => new App.CreateAccountMapping(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<MappingView> GetAccountMapping(MappingKey request) =>
        dispatcher.Send(() => new App.GetAccountMapping(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public async Task<MappingView[]> GetAccountMappings(EmptyInput request) =>
        (await dispatcher.Send(() => new App.GetAccountMappings(SoapMapping.ToApp(request)))).Select(SoapMapping.ToWire).ToArray();

    public Task<MappingView> UpdateAccountMapping(MappingInput request) =>
        dispatcher.Send(() => new App.UpdateAccountMapping(SoapMapping.ToApp(request)), SoapMapping.ToWire);

    public Task<Acknowledgement> DeleteAccountMapping(MappingKey request) =>
        dispatcher.Send(() => new App.DeleteAccountMapping(SoapMapping.ToApp(request)), SoapMapping.ToWire);
}
