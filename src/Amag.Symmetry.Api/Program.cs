using System.Text.Json.Serialization;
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

builder.Services.AddAmagSymmetryClient(options =>
    builder.Configuration.GetSection(SymmetryClientOptions.SectionName).Bind(options));

builder.Services.AddExceptionHandler<SymmetryExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.MapSymmetryEndpoints();
app.MapSymmetryMutationEndpoints();

app.Run();
