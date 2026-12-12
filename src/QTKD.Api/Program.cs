using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using QTKD.Api.Auth;
using QTKD.Api.Data;
using QTKD.Api.Errors;
using QTKD.Api.Repositories;
using QTKD.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddOpenApi(options => options.AddDocumentTransformer<SalesOpenApiTransformer>());
builder.Services.AddAuthentication(SalesTokenHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, SalesTokenHandler>(SalesTokenHandler.SchemeName, _ => { });
builder.Services.AddAuthorization();
builder.Services.AddDbContext<QtkdDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("QtkdDatabase"),
        postgres => postgres.MigrationsHistoryTable("__EFMigrationsHistory", QtkdDbContext.Schema)));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IQtkdRepository, QtkdRepository>();
builder.Services.AddScoped<CustomerService>();
builder.Services.AddScoped<ContractService>();
builder.Services.AddScoped<PricingService>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
        options.SwaggerEndpoint("/openapi/v1.json", "QTKD API v1"));
}

app.MapControllers();
app.Run();

public partial class Program { }
