using System.Text.Json.Serialization;
using Amag.Symmetry.Api.Auth;
using Amag.Symmetry.Api.DemoMode;
using Amag.Symmetry.Api.Endpoints;
using Amag.Symmetry.Api.ErrorHandling;
using Amag.Symmetry.Client;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

if (builder.Environment.IsDevelopment())
{
    builder.Configuration.AddUserSecrets<Program>();
}

// Registered before AddAmagSymmetryClient so it wins over the library's default
// options-only provider (TryAddScoped inside AddAmagSymmetryClient is then a no-op).
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ISymmetryCredentialsProvider, HttpHeaderSymmetryCredentialsProvider>();

builder.Services.AddAmagSymmetryClient(options =>
    builder.Configuration.GetSection(SymmetryClientOptions.SectionName).Bind(options));

builder.Services.Configure<DemoModeOptions>(builder.Configuration.GetSection(DemoModeOptions.SectionName));
builder.Services.AddSingleton<IDemoModeAnonymizer, DemoModeAnonymizer>();

// Demo mode is a startup-time-only flag (not runtime-changeable), so this decision is made once
// here rather than checked per-call - the real SOAP-calling mutation clients are structurally
// absent from the container in demo mode, not just blocked behind a filter. Read directly from
// IConfiguration (the DemoModeOptions binding above isn't resolvable yet, before builder.Build()).
var demoModeEnabled = builder.Configuration.GetValue<bool>($"{DemoModeOptions.SectionName}:Enabled");
if (demoModeEnabled)
{
    builder.Services.AddTransient<ISymmetryAlarmMutationClient, DemoModeBlockedAlarmMutationClient>();
    builder.Services.AddTransient<ISymmetryAccessManagementClient, DemoModeBlockedAccessManagementClient>();
    builder.Services.AddTransient<ISymmetryDeviceCommandClient, DemoModeBlockedDeviceCommandClient>();
}

builder.Services.AddExceptionHandler<SymmetryExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseExceptionHandler();
app.UseMiddleware<DemoModeAnonymizingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.MapSymmetryEndpoints();
app.MapSymmetryMutationEndpoints();

app.Run();
