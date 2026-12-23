using System.Runtime.Serialization;

namespace Accounting.SoapApi.Contracts;

[DataContract(Name = "AccountingFault", Namespace = XmlNamespaces.Fault)]
public sealed class AccountingFault
{
    [DataMember(Order = 1)] public string ErrorCode { get; set; } = "";
    [DataMember(Order = 2)] public string Message { get; set; } = "";
    [DataMember(Order = 3)] public string CorrelationId { get; set; } = "";
    [DataMember(Order = 4)] public ValidationError[] ValidationErrors { get; set; } = [];
}

[DataContract(Namespace = XmlNamespaces.Fault)]
public sealed class ValidationError
{
    [DataMember(Order = 1)] public string Field { get; set; } = "";
    [DataMember(Order = 2)] public string[] Messages { get; set; } = [];
}
