using System.Net.Sockets;
using System.Text;

namespace AirHockey.Client.Mobile.Services;

public class UdpServerDiscoveryService
{
    private const int DiscoveryPort = 5051;
    private const string ExpectedMessage = "AIRHOCKEY_SERVER";

    public async Task<string?> DiscoverServerUrlAsync(int timeoutMs = 2500)
    {
        try
        {
            using var udpClient = new UdpClient(DiscoveryPort);
            var receiveTask = udpClient.ReceiveAsync();
            var completedTask = await Task.WhenAny(receiveTask, Task.Delay(timeoutMs));

            if (completedTask == receiveTask)
            {
                var result = await receiveTask;
                string message = Encoding.UTF8.GetString(result.Buffer);
                if (message == ExpectedMessage)
                    return $"http://{result.RemoteEndPoint.Address}:5050/gamehub";
            }
        }
        catch { }
        return null;
    }
}
