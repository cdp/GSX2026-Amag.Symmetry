using Amag.Symmetry.Client.Internal;

namespace Amag.Symmetry.Client.Generated;

// Hand-written extension of the dotnet-svcutil-generated partial class (lives outside
// Generated/ServiceReference/ so it survives regeneration). Declares that the generated
// client already satisfies ISymmetryChannel - it has matching CloseAsync()/Abort() members
// via ClientBase<T> and already implements ISMSXMLWebService, so no adapter object is needed.
public partial class SMSXMLWebServiceClient : ISymmetryChannel
{
}
