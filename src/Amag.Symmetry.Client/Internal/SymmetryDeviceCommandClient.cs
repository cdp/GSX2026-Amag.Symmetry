using Amag.Symmetry.Client.Generated;

namespace Amag.Symmetry.Client.Internal;

internal sealed class SymmetryDeviceCommandClient : ISymmetryDeviceCommandClient
{
    private readonly SymmetryOperationRunner _runner;

    public SymmetryDeviceCommandClient(SymmetryOperationRunner runner)
    {
        _runner = runner;
    }

    public Task SendDeviceCommandAsync(XML_SendDeviceCommandRequest[] requests) =>
        _runner.RunAsync(c => c.G4TSendDeviceCommandAsync(requests));

    public Task SendPCDoorControlAccessCommandAsync(XML_PCDoorControlRequest request) =>
        _runner.RunAsync(c => c.G4TSendPCDoorControlAccessCommandAsync(request));
}
