using System.ServiceModel;
using Amag.Symmetry.Client.Generated;

var username = Environment.GetEnvironmentVariable("AMAG_USERNAME");
var password = Environment.GetEnvironmentVariable("AMAG_PASSWORD");

if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
{
    Console.Error.WriteLine("Set AMAG_USERNAME and AMAG_PASSWORD environment variables before running the spike.");
    return 1;
}

var client = new SMSXMLWebServiceClient();
client.ClientCredentials.UserName.UserName = username;
client.ClientCredentials.UserName.Password = password;

try
{
    Console.WriteLine("Calling G4TLogin...");
    var loginResult = await client.G4TLoginAsync();
    Console.WriteLine($"G4TLogin succeeded: {loginResult}");

    Console.WriteLine("Calling G4TGetDevices (READER_DEVICE)...");
    var deviceRequest = new XML_DeviceRequest { DeviceType = enDeviceTypes.READER_DEVICE };
    var devices = await client.G4TGetDevicesAsync(deviceRequest);

    Console.WriteLine($"Received {devices.Length} reader device(s):");
    foreach (var device in devices)
    {
        Console.WriteLine($"  {device.DeviceDescription} - {device.DeviceType} - {device.DeviceID}");
    }

    await client.CloseAsync();
    return 0;
}
catch (FaultException fe)
{
    Console.Error.WriteLine($"SOAP fault: {fe.Message}");
    client.Abort();
    return 2;
}
catch (CommunicationException ce)
{
    Console.Error.WriteLine($"Communication error: {ce}");
    client.Abort();
    return 3;
}
