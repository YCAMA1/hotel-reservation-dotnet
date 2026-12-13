using System.Net;
using System.Net.Mail;

namespace HotelReservation.Web.Services;

public class EmailService
{
    private readonly IConfiguration _config;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration config, IWebHostEnvironment env, ILogger<EmailService> logger)
    {
        _config = config;
        _env = env;
        _logger = logger;
    }

    public void EnvoyerEnArrierePlan(string destinataire, string sujet, string corps)
    {
        Task.Run(async () =>
        {
            try
            {
                await EnvoyerAsync(destinataire, sujet, corps);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur envoi email vers {Destinataire}", destinataire);
            }
        });
    }

    public async Task EnvoyerAsync(string destinataire, string sujet, string corps)
    {
        var host = _config["Smtp:Host"];
        if (string.IsNullOrWhiteSpace(host))
        {
            var dossier = Path.Combine(_env.ContentRootPath, "Logs");
            Directory.CreateDirectory(dossier);
            var ligne = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] A: {destinataire} | Sujet: {sujet}{Environment.NewLine}{corps}{Environment.NewLine}---{Environment.NewLine}";
            await File.AppendAllTextAsync(Path.Combine(dossier, "emails.log"), ligne);
            _logger.LogInformation("Email simule vers {Destinataire} : {Sujet}", destinataire, sujet);
            return;
        }

        var port = int.TryParse(_config["Smtp:Port"], out var p) ? p : 587;
        var from = _config["Smtp:From"] ?? "contact@hotel.ma";
        using var message = new MailMessage(from, destinataire, sujet, corps);
        message.IsBodyHtml = true;
        using var client = new SmtpClient(host, port);
        client.EnableSsl = bool.TryParse(_config["Smtp:EnableSsl"], out var ssl) && ssl;
        var username = _config["Smtp:Username"];
        var password = _config["Smtp:Password"];
        if (!string.IsNullOrWhiteSpace(username))
        {
            client.Credentials = new NetworkCredential(username, password);
        }
        await client.SendMailAsync(message);
    }
}
