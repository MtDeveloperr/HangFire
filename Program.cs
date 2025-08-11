using Hangfire;
using Hangfire.MemoryStorage;
using JobScheduler.Api.Service;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddHttpClient();

// Hangfire: TEK KEZ ekle
builder.Services.AddHangfire(cfg => cfg.UseMemoryStorage());
builder.Services.AddHangfireServer();

builder.Services.AddTransient<HttpJobRunner>();

// Swagger (Swashbuckle)
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(); // http://localhost:{port}/swagger
    // app.MapOpenApi();  // KULLANMIYORSAN BUNU KALDIR
}

// ŞİMDİLİK KAPAT: https endpoint ayarlamadıysan sorun çıkarır
// app.UseHttpsRedirection();

app.UseHangfireDashboard("/hangfire"); // http://localhost:{port}/hangfire
app.MapControllers();
app.Run();