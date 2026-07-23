namespace Amag.Symmetry.Client.Internal;

/// <summary>SOAP operations plus the lifecycle members the runner needs to close/abort the channel.</summary>
internal interface ISymmetryChannel : Generated.ISMSXMLWebService
{
    Task CloseAsync();

    void Abort();
}

internal interface ISymmetryChannelFactory
{
    ISymmetryChannel Create();
}
