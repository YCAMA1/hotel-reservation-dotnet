using System.Text;
using HotelReservation.Web.Data;
using HotelReservation.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class DonneesController : Controller
{
    private readonly HotelDbContext _db;

    public DonneesController(HotelDbContext db)
    {
        _db = db;
    }

    public IActionResult Index()
    {
        return View();
    }

    public async Task<IActionResult> ExportClients()
    {
        var clients = await _db.Clients.OrderBy(c => c.Nom).ToListAsync();
        var csv = new StringBuilder();
        csv.AppendLine("Nom;Prenom;Email;Telephone;Adresse;Cin");
        foreach (var c in clients)
        {
            csv.AppendLine(string.Join(";", Echapper(c.Nom), Echapper(c.Prenom), Echapper(c.Email),
                Echapper(c.Telephone), Echapper(c.Adresse), Echapper(c.Cin)));
        }
        return FichierCsv(csv.ToString(), "clients.csv");
    }

    public async Task<IActionResult> ExportReservations()
    {
        var reservations = await _db.Reservations
            .Include(r => r.Client)
            .Include(r => r.Chambre).ThenInclude(c => c!.TypeChambre)
            .OrderByDescending(r => r.DateReservation)
            .ToListAsync();
        var csv = new StringBuilder();
        csv.AppendLine("Code;Client;Email;Chambre;Type;Arrivee;Depart;Personnes;Montant;Statut;DateReservation");
        foreach (var r in reservations)
        {
            csv.AppendLine(string.Join(";",
                Echapper(r.CodeConfirmation),
                Echapper((r.Client?.Prenom ?? "") + " " + (r.Client?.Nom ?? "")),
                Echapper(r.Client?.Email),
                Echapper(r.Chambre?.Numero),
                Echapper(r.Chambre?.TypeChambre?.Nom),
                r.DateArrivee.ToString("yyyy-MM-dd"),
                r.DateDepart.ToString("yyyy-MM-dd"),
                r.NombrePersonnes.ToString(),
                r.MontantTotal.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                Echapper(r.Statut),
                r.DateReservation.ToString("yyyy-MM-dd HH:mm")));
        }
        return FichierCsv(csv.ToString(), "reservations.csv");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ImportClients(IFormFile? fichier)
    {
        if (fichier == null || fichier.Length == 0)
        {
            TempData["Erreur"] = "Choisissez un fichier CSV à importer.";
            return RedirectToAction("Index");
        }
        try
        {
            var emailsExistants = (await _db.Clients.Select(c => c.Email).ToListAsync())
                .Select(e => e.Trim().ToLowerInvariant())
                .ToHashSet();
            var ajoutes = 0;
            var ignores = 0;
            string contenu;
            using (var lecteur = new StreamReader(fichier.OpenReadStream(), Encoding.UTF8))
            {
                contenu = await lecteur.ReadToEndAsync();
            }
            var premiereLigne = contenu.Split('\n').FirstOrDefault(l => !string.IsNullOrWhiteSpace(l)) ?? string.Empty;
            var separateur = premiereLigne.Contains(';') ? ';' : ',';
            var enregistrements = AnalyserCsv(contenu, separateur);
            var premier = true;
            foreach (var brut in enregistrements)
            {
                var colonnes = brut.Select(c => c.Trim()).ToArray();
                if (colonnes.All(string.IsNullOrWhiteSpace)) continue;
                if (premier && colonnes.Length > 0 && colonnes[0].Equals("Nom", StringComparison.OrdinalIgnoreCase))
                {
                    premier = false;
                    continue;
                }
                premier = false;
                if (colonnes.Length < 3 || string.IsNullOrWhiteSpace(colonnes[0]) || string.IsNullOrWhiteSpace(colonnes[1]))
                {
                    ignores++;
                    continue;
                }
                var email = colonnes[2].Trim().ToLowerInvariant();
                var arobase = email.IndexOf('@');
                var point = email.LastIndexOf('.');
                if (arobase <= 0 || point <= arobase + 1 || point >= email.Length - 1 || emailsExistants.Contains(email))
                {
                    ignores++;
                    continue;
                }
                _db.Clients.Add(new Client
                {
                    Nom = colonnes[0],
                    Prenom = colonnes[1],
                    Email = email,
                    Telephone = colonnes.Length > 3 && !string.IsNullOrWhiteSpace(colonnes[3]) ? colonnes[3] : null,
                    Adresse = colonnes.Length > 4 && !string.IsNullOrWhiteSpace(colonnes[4]) ? colonnes[4] : null,
                    Cin = colonnes.Length > 5 && !string.IsNullOrWhiteSpace(colonnes[5]) ? colonnes[5] : null
                });
                emailsExistants.Add(email);
                ajoutes++;
            }
            await _db.SaveChangesAsync();
            TempData["Succes"] = $"Import terminé : {ajoutes} client(s) ajouté(s), {ignores} ligne(s) ignorée(s) (doublons ou invalides).";
        }
        catch (Exception)
        {
            TempData["Erreur"] = "Import impossible : le fichier CSV est invalide ou illisible.";
        }
        return RedirectToAction("Index");
    }

    private static List<List<string>> AnalyserCsv(string contenu, char separateur)
    {
        var enregistrements = new List<List<string>>();
        var enregistrement = new List<string>();
        var champ = new StringBuilder();
        var dansGuillemets = false;
        for (var i = 0; i < contenu.Length; i++)
        {
            var caractere = contenu[i];
            if (dansGuillemets)
            {
                if (caractere == '"')
                {
                    if (i + 1 < contenu.Length && contenu[i + 1] == '"')
                    {
                        champ.Append('"');
                        i++;
                    }
                    else
                    {
                        dansGuillemets = false;
                    }
                }
                else
                {
                    champ.Append(caractere);
                }
            }
            else if (caractere == '"' && champ.Length == 0)
            {
                dansGuillemets = true;
            }
            else if (caractere == separateur)
            {
                enregistrement.Add(champ.ToString());
                champ.Clear();
            }
            else if (caractere == '\r' || caractere == '\n')
            {
                if (caractere == '\r' && i + 1 < contenu.Length && contenu[i + 1] == '\n') i++;
                enregistrement.Add(champ.ToString());
                champ.Clear();
                enregistrements.Add(enregistrement);
                enregistrement = new List<string>();
            }
            else
            {
                champ.Append(caractere);
            }
        }
        if (champ.Length > 0 || enregistrement.Count > 0)
        {
            enregistrement.Add(champ.ToString());
            enregistrements.Add(enregistrement);
        }
        return enregistrements;
    }

    private FileContentResult FichierCsv(string contenu, string nomFichier)
    {
        var octets = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(contenu)).ToArray();
        return File(octets, "text/csv", nomFichier);
    }

    private static string Echapper(string? valeur)
    {
        if (string.IsNullOrEmpty(valeur)) return "";
        return valeur.Contains(';') || valeur.Contains('"') || valeur.Contains('\n')
            ? "\"" + valeur.Replace("\"", "\"\"") + "\""
            : valeur;
    }
}
