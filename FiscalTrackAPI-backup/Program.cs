using System.Text.Json.Serialization;
using FiscalTrack.Infrastructure.Data;
using FiscalTrack.Infrastructure.Sefaz;
using FiscalTrackAPI.Workers;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();
builder.Services.AddDbContext<FiscalTrackDbContext>(o => o.UseSqlite("Data Source=fiscaltrack.db"));
builder.Services.AddSingleton<SefazSimulada>();
builder.Services.AddHostedService<ProcessadorDocumentos>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<FiscalTrackDbContext>().Database.EnsureCreated();
}

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.UseHttpsRedirection();
app.MapControllers();
app.Run();
