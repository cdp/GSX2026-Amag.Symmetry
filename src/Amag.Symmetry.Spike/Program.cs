using Amag.Symmetry.Client;
using Amag.Symmetry.Client.Generated;
using Microsoft.Extensions.DependencyInjection;
using System.ServiceModel;

var username = Environment.GetEnvironmentVariable("AMAG_USERNAME");
var password = Environment.GetEnvironmentVariable("AMAG_PASSWORD");
var endpointUrl = Environment.GetEnvironmentVariable("AMAG_ENDPOINT_URL");

if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password) || string.IsNullOrEmpty(endpointUrl))
{
    Console.Error.WriteLine("Set AMAG_USERNAME, AMAG_PASSWORD, and AMAG_ENDPOINT_URL environment variables before running the spike.");
    return 1;
}

var services = new ServiceCollection();
services.AddAmagSymmetryClient(options =>
{
    options.Username = username;
    options.Password = password;
    options.EndpointUrl = endpointUrl;
});
await using var provider = services.BuildServiceProvider();

var auth = provider.GetRequiredService<ISymmetryAuthClient>();
var devices = provider.GetRequiredService<ISymmetryDeviceClient>();
var systemInfo = provider.GetRequiredService<ISymmetrySystemInfoClient>();

try
{
    Console.WriteLine("Calling ISymmetryAuthClient.LoginAsync...");
    var loginResult = await auth.LoginAsync();
    Console.WriteLine($"Login succeeded: {loginResult}");

    Console.WriteLine("Calling ISymmetrySystemInfoClient.GetVersionInformationAsync...");
    var versions = await systemInfo.GetVersionInformationAsync();
    foreach (var v in versions)
    {
        Console.WriteLine($"  {v.What}: {v.MajorVersion}.{v.MinorVersion}.{v.ReleaseVersion} (build {v.BuildLevel})");
    }

    Console.WriteLine("Calling ISymmetryDeviceClient.GetDevicesAsync (READER_DEVICE)...");
    var deviceList = await devices.GetDevicesAsync(new XML_DeviceRequest { DeviceType = enDeviceTypes.READER_DEVICE });
    Console.WriteLine($"Received {deviceList.Length} reader device(s). First 5:");
    foreach (var device in deviceList.Take(5))
    {
        Console.WriteLine($"  {device.DeviceDescription} - {device.DeviceType} - {device.DeviceID}");
    }

    return 0;
}
catch (FaultException fe)
{
    Console.Error.WriteLine($"SOAP fault: {fe.Message}");
    return 2;
}
catch (CommunicationException ce)
{
    Console.Error.WriteLine($"Communication error: {ce}");
    return 3;
}
