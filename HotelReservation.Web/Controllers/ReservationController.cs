using System.Net;
using System.Security.Claims;
using HotelReservation.Web.Data;
using HotelReservation.Web.Models;
using HotelReservation.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Web.Controllers;

[Authorize]
public class ReservationController : Controller
{
    private readonly HotelDbContext _db;
    private readonly EmailService _email;
    private readonly PdfService _pdf;
    private readonly QrCodeService _qr;

    public ReservationController(HotelDbContext db, EmailService email, PdfService pdf, QrCodeService qr)
    {
        _db = db;
        _email = email;
        _pdf = pdf;
        _qr = qr;
    }

    [HttpGet]
    public async Task<IActionResult> Creer(int chambreId, DateTime? dateArrivee, DateTime? dateDepart, int nombrePersonnes = 1)
    {
        if (User.IsInRole("Admin")) return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
        var chambre = await _db.Chambres.Include(c => c.TypeChambre).FirstOrDefaultAsync(c => c.Id == chambreId);
        if (chambre == null) return NotFound();
        if (!chambre.Disponible || chambre.Etat == "HorsService")
        {
            TempData["Erreur"] = "Cette chambre n'est pas disponible à la réservation.";
            return RedirectToAction("Chambres", "Home");
        }
        ViewBag.Chambre = chambre;
        return View(new ReservationViewModel
        {
            ChambreId = chambreId,
            DateArrivee = dateArrivee ?? DateTime.Today.AddDays(1),
            DateDepart = dateDepart ?? DateTime.Today.AddDays(3),
            NombrePersonnes = nombrePersonnes
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Creer(ReservationViewModel model)
    {
        if (User.IsInRole("Admin")) return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
        var chambre = await _db.Chambres.Include(c => c.TypeChambre).FirstOrDefaultAsync(c => c.Id == model.ChambreId);
        if (chambre == null) return NotFound();
        ViewBag.Chambre = chambre;

        if (!chambre.Disponible || chambre.Etat == "HorsService")
            ModelState.AddModelError("", "Cette chambre n'est pas disponible à la réservation.");
        if (model.ModePaiement != "Carte" && model.ModePaiement != "Especes" && model.ModePaiement != "Virement")
            ModelState.AddModelError("ModePaiement", "Mode de paiement invalide.");

        if (model.DateArrivee.Date < DateTime.Today)
            ModelState.AddModelError("DateArrivee", "La date d'arrivée ne peut pas être dans le passé.");
        if (model.DateDepart.Date <= model.DateArrivee.Date)
            ModelState.AddModelError("DateDepart", "La date de départ doit être après la date d'arrivée.");
        if (model.NombrePersonnes < 1 || model.NombrePersonnes > chambre.TypeChambre!.Capacite)
            ModelState.AddModelError("NombrePersonnes", $"Cette chambre accueille au maximum {chambre.TypeChambre!.Capacite} personne(s).");

        var occupee = await _db.Reservations.AnyAsync(r => r.ChambreId == chambre.Id
            && r.Statut != "Annulee"
            && r.DateArrivee < model.DateDepart.Date
            && r.DateDepart > model.DateArrivee.Date);
        if (occupee)
            ModelState.AddModelError("", "Cette chambre est déjà réservée sur ces dates. Choisissez d'autres dates.");

        if (!ModelState.IsValid) return View(model);

        var client = await ClientCourantAsync();
        if (client == null)
        {
            TempData["Erreur"] = "Profil client introuvable, reconnectez-vous.";
            return RedirectToAction("Login", "Compte");
        }

        var nuits = (model.DateDepart.Date - model.DateArrivee.Date).Days;
        var reservation = new Reservation
        {
            ClientId = client.Id,
            ChambreId = chambre.Id,
            DateArrivee = model.DateArrivee.Date,
            DateDepart = model.DateDepart.Date,
            NombrePersonnes = model.NombrePersonnes,
            MontantTotal = chambre.TypeChambre!.PrixParNuit * nuits,
            Statut = "EnAttente",
            CodeConfirmation = "HTL-" + Guid.NewGuid().ToString("N")[..8].ToUpper()
        };
        reservation.Paiements.Add(new Paiement
        {
            Montant = reservation.MontantTotal,
            ModePaiement = model.ModePaiement,
            Statut = model.ModePaiement == "Especes" ? "EnAttente" : "Paye"
        });
        _db.Reservations.Add(reservation);
        _db.Alertes.Add(new Alerte
        {
            Titre = "Nouvelle réservation",
            Message = $"Réservation {reservation.CodeConfirmation} de {client.Prenom} {client.Nom}, chambre {chambre.Numero}, {reservation.MontantTotal:0.00} MAD.",
            Type = "Reservation"
        });
        await _db.SaveChangesAsync();

        _email.EnvoyerEnArrierePlan(client.Email, "Confirmation de réservation " + reservation.CodeConfirmation,
            $"<p>Bonjour {WebUtility.HtmlEncode(client.Prenom)},</p><p>Votre réservation <b>{WebUtility.HtmlEncode(reservation.CodeConfirmation)}</b> est enregistrée : chambre {WebUtility.HtmlEncode(chambre.Numero)} du {reservation.DateArrivee:dd/MM/yyyy} au {reservation.DateDepart:dd/MM/yyyy}, total {reservation.MontantTotal:0.00} MAD.</p>");
        TempData["Succes"] = "Réservation enregistrée ! Code : " + reservation.CodeConfirmation;
        return RedirectToAction("Details", new { id = reservation.Id });
    }

    public async Task<IActionResult> MesReservations(string? recherche = null, string? statut = null, string? tri = null, int page = 1)
    {
        var client = await ClientCourantAsync();
        if (client == null)
        {
            return User.IsInRole("Admin")
                ? RedirectToAction("Index", "Dashboard", new { area = "Admin" })
                : RedirectToAction("Login", "Compte");
        }
        var requete = _db.Reservations
            .Include(r => r.Chambre).ThenInclude(c => c!.TypeChambre)
            .Where(r => r.ClientId == client.Id);
        if (!string.IsNullOrWhiteSpace(recherche))
        {
            var terme = recherche.Trim().ToLower();
            requete = requete.Where(r => r.CodeConfirmation.ToLower().Contains(terme) || r.Chambre!.Numero.ToLower().Contains(terme));
        }
        if (!string.IsNullOrWhiteSpace(statut))
            requete = requete.Where(r => r.Statut == statut);
        requete = tri switch
        {
            "arrivee" => requete.OrderBy(r => r.DateArrivee),
            "montant_desc" => requete.OrderByDescending(r => (double)r.MontantTotal),
            _ => requete.OrderByDescending(r => r.DateReservation)
        };
        var resultat = await Helpers.PagedList<Reservation>.CreerAsync(requete, page);
        ViewBag.Recherche = recherche;
        ViewBag.Statut = statut;
        ViewBag.Tri = tri;
        ViewBag.Page = resultat.Page;
        ViewBag.TotalPages = resultat.TotalPages;
        return View(resultat);
    }

    public async Task<IActionResult> Details(int id)
    {
        var reservation = await ReservationDuClientAsync(id);
        if (reservation == null) return NotFound();
        ViewBag.QrBase64 = _qr.GenererBase64(
            $"HOTEL RESERVATION {reservation.CodeConfirmation} Chambre:{reservation.Chambre?.Numero} Arrivee:{reservation.DateArrivee:yyyy-MM-dd} Depart:{reservation.DateDepart:yyyy-MM-dd} Montant:{reservation.MontantTotal:0.00} MAD");
        return View(reservation);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Annuler(int id)
    {
        var reservation = await ReservationDuClientAsync(id);
        if (reservation == null) return NotFound();
        if (reservation.Statut != "Annulee" && reservation.Statut != "Terminee")
        {
            reservation.Statut = "Annulee";
            foreach (var paiement in reservation.Paiements)
            {
                if (paiement.Statut == "EnAttente") paiement.Statut = "Annule";
                else if (paiement.Statut == "Paye") paiement.Statut = "Rembourse";
            }
            _db.Alertes.Add(new Alerte
            {
                Titre = "Réservation annulée",
                Message = $"Le client a annulé la réservation {reservation.CodeConfirmation}.",
                Type = "Reservation"
            });
            await _db.SaveChangesAsync();
            TempData["Succes"] = "Réservation annulée.";
        }
        return RedirectToAction("MesReservations");
    }

    public async Task<IActionResult> TelechargerBon(int id)
    {
        var reservation = await ReservationDuClientAsync(id);
        if (reservation == null) return NotFound();
        var pdf = _pdf.GenererBonReservation(reservation);
        return File(pdf, "application/pdf", "bon-reservation-" + reservation.CodeConfirmation + ".pdf");
    }

    private async Task<Client?> ClientCourantAsync()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(id, out var utilisateurId)) return null;
        return await _db.Clients.FirstOrDefaultAsync(c => c.UtilisateurId == utilisateurId);
    }

    private async Task<Reservation?> ReservationDuClientAsync(int id)
    {
        var estAdmin = User.IsInRole("Admin");
        var client = estAdmin ? null : await ClientCourantAsync();
        if (!estAdmin && client == null) return null;
        return await _db.Reservations
            .Include(r => r.Client)
            .Include(r => r.Chambre).ThenInclude(c => c!.TypeChambre)
            .Include(r => r.Paiements)
            .FirstOrDefaultAsync(r => r.Id == id && (estAdmin || r.ClientId == client!.Id));
    }
}
