using Amag.Symmetry.Client.Generated;

namespace Amag.Symmetry.Client;

public interface ISymmetryDeviceClient
{
    Task<XML_Device[]> GetDevicesAsync(XML_DeviceRequest request);

    Task<XML_DeviceStatus[]> GetDeviceStatusAsync(XML_DeviceRequest[] requests);

    Task<XML_DeviceStatus[]> GetDoorStatusAsync(XML_DeviceRequest[] requests);
}
