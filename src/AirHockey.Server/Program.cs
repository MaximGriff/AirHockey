using AirHockey.Server.Data;
using AirHockey.Server.Hubs;
using AirHockey.Server.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);


builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite("Data Source=airhockey.db"));

builder.Services.AddScoped<MatchService>();
builder.Services.AddHostedService<UdpDiscoveryService>();

builder.WebHost.UseUrls("http://0.0.0.0:5050");

// Настройки
builder.WebHost.UseUrls("http://0.0.0.0:5050"); // слушаем на всех интерфейсах

builder.Services.AddSignalR();
builder.Services.AddSingleton<RoomManager>();
builder.Services.AddHostedService<GameLoopService>();

// === Добавляем CORS ===
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials()
              .SetIsOriginAllowed(_ => true); // для разработки разрешаем всё
    });
});

var app = builder.Build();

// Создаём базу при запуске 
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

app.UseCors();

app.MapGet("/", () => "AirHockey server is running");
app.MapHub<GameHub>("/gamehub");


app.Run();


