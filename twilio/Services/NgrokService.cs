using System.Diagnostics;
using System.Text.Json;
using TwilioWhatsApp.Models;

namespace TwilioWhatsApp.Services
{
    public class NgrokService : IHostedService
    {
        private readonly ILogger<NgrokService> _logger;
        private readonly NgrokSettings _settings;
        private Process? _ngrokProcess;
        private string? _publicUrl;

        public NgrokService(
            ILogger<NgrokService> logger,
            IConfiguration configuration)
        {
            _logger = logger;
            _settings = configuration.GetSection("Ngrok").Get<NgrokSettings>()
                ?? new NgrokSettings();
        }

        public string? PublicUrl => _publicUrl;

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            if (!_settings.AutoStart)
            {
                _logger.LogInformation("Ngrok auto-start is disabled");
                return;
            }

            try
            {
                _logger.LogInformation("Starting ngrok tunnel on port {Port}...", _settings.Port);

                var startInfo = new ProcessStartInfo
                {
                    FileName = "ngrok",
                    Arguments = $"http {_settings.Port} --log=stdout",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };

                _ngrokProcess = Process.Start(startInfo);

                if (_ngrokProcess == null)
                {
                    _logger.LogError("Failed to start ngrok process");
                    return;
                }

                // Wait for ngrok to start
                await Task.Delay(2000, cancellationToken);

                // Get the public URL from ngrok API
                _publicUrl = await GetNgrokPublicUrlAsync(cancellationToken);

                if (!string.IsNullOrEmpty(_publicUrl))
                {
                    var webhookUrl = $"{_publicUrl}/api/whatsapp/webhook";

                    _logger.LogInformation("╔══════════════════════════════════════════════════════════╗");
                    _logger.LogInformation("║ NGROK TUNNEL ACTIVE                                      ║");
                    _logger.LogInformation("╠══════════════════════════════════════════════════════════╣");
                    _logger.LogInformation("║ Public URL: {Url,-40} ║", _publicUrl);
                    _logger.LogInformation("║ Webhook URL: {Url,-39} ║", webhookUrl);
                    _logger.LogInformation("╚══════════════════════════════════════════════════════════╝");

                    Console.WriteLine();
                    Console.WriteLine("COPY THIS URL FOR TWILIO WEBHOOK:");
                    Console.WriteLine(webhookUrl);
                    Console.WriteLine();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to start ngrok. Make sure ngrok is installed and in PATH");
            }
        }

        public async Task StopAsync(CancellationToken cancellationToken)
        {
            if (_ngrokProcess != null && !_ngrokProcess.HasExited)
            {
                _logger.LogInformation("Stopping ngrok tunnel...");
                _ngrokProcess.Kill();
                await _ngrokProcess.WaitForExitAsync(cancellationToken);
                _ngrokProcess.Dispose();
            }
        }

        private async Task<string?> GetNgrokPublicUrlAsync(CancellationToken cancellationToken)
        {
            try
            {
                using var httpClient = new HttpClient();
                var response = await httpClient.GetStringAsync(
                    "http://localhost:4040/api/tunnels",
                    cancellationToken
                );

                var json = JsonDocument.Parse(response);
                var tunnels = json.RootElement.GetProperty("tunnels");

                foreach (var tunnel in tunnels.EnumerateArray())
                {
                    var proto = tunnel.GetProperty("proto").GetString();
                    if (proto == "https")
                    {
                        return tunnel.GetProperty("public_url").GetString();
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to get ngrok public URL from API");
            }

            return null;
        }
    }
}
