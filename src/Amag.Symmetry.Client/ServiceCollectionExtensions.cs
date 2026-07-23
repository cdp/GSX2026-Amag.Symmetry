using Amag.Symmetry.Client.Internal;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Amag.Symmetry.Client;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the read-only Symmetry SOAP facade. Configure endpoint/credentials via <paramref name="configure"/>.
    /// If the host wants per-caller credentials (e.g. a web app with its own login), register a custom
    /// <see cref="ISymmetryCredentialsProvider"/> BEFORE calling this method - it wins over the default
    /// options-based provider registered here via TryAdd.
    /// </summary>
    public static IServiceCollection AddAmagSymmetryClient(
        this IServiceCollection services,
        Action<SymmetryClientOptions> configure)
    {
        services.Configure(configure);
        services.TryAddScoped<ISymmetryCredentialsProvider, OptionsSymmetryCredentialsProvider>();
        services.AddScoped<ISymmetryChannelFactory, SymmetryClientFactory>();
        services.AddScoped<SymmetryOperationRunner>();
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
