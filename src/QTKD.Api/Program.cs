using Microsoft.EntityFrameworkCore;
using QTKD.Api.Data;
using QTKD.Api.Repositories;
using QTKD.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddDbContext<QtkdDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("QtkdDatabase"),
        postgres => postgres.MigrationsHistoryTable("__EFMigrationsHistory", QtkdDbContext.Schema)));
builder.Services.AddScoped<IQtkdReadRepository, QtkdReadRepository>();
builder.Services.AddScoped<QtkdReadService>();

var app = builder.Build();

app.UseExceptionHandler();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
        options.SwaggerEndpoint("/openapi/v1.json", "QTKD API v1"));
}

app.MapControllers();
app.Run();
