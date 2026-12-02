using AirHockey.Server.Hubs;
using AirHockey.Server.Services;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);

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

app.UseCors();

app.MapGet("/", () => "AirHockey server is running");
app.MapHub<GameHub>("/gamehub");


app.Run();


