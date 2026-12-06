using System.Net;
using System.Net.Sockets;
using System.Text;

namespace AirHockey.Server.Services;

public class UdpDiscoveryService : BackgroundService
{
    private readonly ILogger<UdpDiscoveryService> _logger;
    private const int DiscoveryPort = 5051;
    private const string DiscoveryMessage = "AIRHOCKEY_SERVER";

    public UdpDiscoveryService(ILogger<UdpDiscoveryService> logger)
    {
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var udpClient = new UdpClient();
        udpClient.EnableBroadcast = true;

        var endpoint = new IPEndPoint(IPAddress.Broadcast, DiscoveryPort);
        var data = Encoding.UTF8.GetBytes(DiscoveryMessage);

        _logger.LogInformation("UDP Discovery service started on port {Port}", DiscoveryPort);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await udpClient.SendAsync(data, data.Length, endpoint);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to send UDP discovery packet");
            }

            await Task.Delay(2000, stoppingToken); // каждые 2 секунды
        }
    }
}