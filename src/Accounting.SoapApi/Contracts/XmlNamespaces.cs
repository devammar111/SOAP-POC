namespace Accounting.SoapApi.Contracts;

internal static class XmlNamespaces
{
    public const string Data = "urn:accounting:types:v1";
    public const string Fault = "urn:accounting:faults:v1";
    public const string FaultAction = Fault + "/AccountingFault";
}
