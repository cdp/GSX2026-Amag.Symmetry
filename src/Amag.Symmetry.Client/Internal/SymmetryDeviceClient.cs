using Amag.Symmetry.Client.Generated;

namespace Amag.Symmetry.Client.Internal;

internal sealed class SymmetryDeviceClient : ISymmetryDeviceClient
{
    private readonly SymmetryOperationRunner _runner;

    public SymmetryDeviceClient(SymmetryOperationRunner runner)
    {
        _runner = runner;
    }

    public Task<XML_Device[]> GetDevicesAsync(XML_DeviceRequest request) =>
        _runner.RunAsync(c => c.G4TGetDevicesAsync(request));

    public Task<XML_DeviceStatus[]> GetDeviceStatusAsync(XML_DeviceRequest[] requests) =>
        _runner.RunAsync(c => c.G4TGetDeviceStatusAsync(requests));

    public Task<XML_DeviceStatus[]> GetDoorStatusAsync(XML_DeviceRequest[] requests) =>
        _runner.RunAsync(c => c.G4TGetDoorStatusAsync(requests));
}
