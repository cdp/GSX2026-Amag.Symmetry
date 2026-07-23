using Amag.Symmetry.Client.Internal;
using Microsoft.Extensions.DependencyInjection;

namespace Amag.Symmetry.Client;

public static class ServiceCollectionExtensions
{
    /// <summary>Registers the read-only Symmetry SOAP facade. Configure endpoint/credentials via <paramref name="configure"/>.</summary>
    public static IServiceCollection AddAmagSymmetryClient(
        this IServiceCollection services,
        Action<SymmetryClientOptions> configure)
    {
        services.Configure(configure);
        services.AddSingleton<ISymmetryChannelFactory, SymmetryClientFactory>();
        services.AddSingleton<SymmetryOperationRunner>();
        services.AddTransient<ISymmetryAuthClient, SymmetryAuthClient>();
        services.AddTransient<ISymmetryDeviceClient, SymmetryDeviceClient>();
        services.AddTransient<ISymmetryCardHolderClient, SymmetryCardHolderClient>();
        services.AddTransient<ISymmetryAlarmActivityClient, SymmetryAlarmActivityClient>();
        services.AddTransient<ISymmetrySystemInfoClient, SymmetrySystemInfoClient>();
        services.AddTransient<ISymmetryDeviceCommandClient, SymmetryDeviceCommandClient>();
        services.AddTransient<ISymmetryAlarmMutationClient, SymmetryAlarmMutationClient>();
        services.AddTransient<ISymmetryAccessManagementClient, SymmetryAccessManagementClient>();
        return services;
    }
}
