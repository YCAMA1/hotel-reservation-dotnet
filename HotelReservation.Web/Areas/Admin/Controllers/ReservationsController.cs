using System.Net;
using HotelReservation.Web.Data;
using HotelReservation.Web.Helpers;
using HotelReservation.Web.Models;
using HotelReservation.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class ReservationsController : Controller
{
    private readonly HotelDbContext _db;
    private readonly EmailService _email;
    private readonly PdfService _pdf;

    public ReservationsController(HotelDbContext db, EmailService email, PdfService pdf)
    {
        _db = db;
        _email = email;
        _pdf = pdf;
    }

    public async Task<IActionResult> Index(string? recherche = null, string? statut = null, DateTime? dateDebut = null, DateTime? dateFin = null, string? tri = null, int page = 1)
    {
        var requete = _db.Reservations
            .Include(r => r.Client)
            .Include(r => r.Chambre).ThenInclude(c => c!.TypeChambre)
            .AsQueryable();
        if (!string.IsNullOrWhiteSpace(recherche))
        {
            var terme = recherche.Trim().ToLower();
            requete = requete.Where(r => r.CodeConfirmation.ToLower().Contains(terme)
                || r.Client!.Nom.ToLower().Contains(terme) || r.Client.Prenom.ToLower().Contains(terme)
                || r.Chambre!.Numero.ToLower().Contains(terme));
        }
        if (!string.IsNullOrWhiteSpace(statut))
            requete = requete.Where(r => r.Statut == statut);
        if (dateDebut.HasValue)
            requete = requete.Where(r => r.DateArrivee >= dateDebut.Value.Date);
        if (dateFin.HasValue)
            requete = requete.Where(r => r.DateArrivee <= dateFin.Value.Date);
        requete = tri switch
        {
            "arrivee" => requete.OrderBy(r => r.DateArrivee),
            "montant_desc" => requete.OrderByDescending(r => (double)r.MontantTotal),
            "montant" => requete.OrderBy(r => (double)r.MontantTotal),
            _ => requete.OrderByDescending(r => r.DateReservation)
        };
        var resultat = await PagedList<Reservation>.CreerAsync(requete, page);
        ViewBag.Recherche = recherche;
        ViewBag.Statut = statut;
        ViewBag.DateDebut = dateDebut?.ToString("yyyy-MM-dd");
        ViewBag.DateFin = dateFin?.ToString("yyyy-MM-dd");
        ViewBag.Tri = tri;
        ViewBag.Page = resultat.Page;
        ViewBag.TotalPages = resultat.TotalPages;
        return View(resultat);
    }

    public async Task<IActionResult> Details(int id)
    {
        var reservation = await ChargerAsync(id);
        if (reservation == null) return NotFound();
        return View(reservation);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirmer(int id)
    {
        var reservation = await ChargerAsync(id);
        if (reservation == null) return NotFound();
        var erreur = await AppliquerStatutAsync(reservation, "Confirmee");
        if (erreur != null) TempData["Erreur"] = erreur;
        else TempData["Succes"] = "Réservation confirmée et email envoyé au client.";
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Annuler(int id)
    {
        var reservation = await ChargerAsync(id);
        if (reservation == null) return NotFound();
        var erreur = await AppliquerStatutAsync(reservation, "Annulee");
        if (erreur != null) TempData["Erreur"] = erreur;
        else TempData["Succes"] = "Réservation annulée.";
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangerStatut(int id, string statut)
    {
        var reservation = await ChargerAsync(id);
        if (reservation == null) return NotFound();
        var erreur = await AppliquerStatutAsync(reservation, statut);
        if (erreur != null) TempData["Erreur"] = erreur;
        else TempData["Succes"] = "Statut mis à jour.";
        return RedirectToAction("Details", new { id });
    }

    private async Task<string?> AppliquerStatutAsync(Reservation reservation, string statut)
    {
        var transitionValide = (reservation.Statut == "EnAttente" && (statut == "Confirmee" || statut == "Annulee"))
            || (reservation.Statut == "Confirmee" && (statut == "Annulee" || statut == "Terminee"));
        if (!transitionValide)
            return $"Transition de statut invalide : {reservation.Statut} vers {statut}.";
        if (statut == "Confirmee")
        {
            var conflit = await _db.Reservations.AnyAsync(r => r.Id != reservation.Id
                && r.ChambreId == reservation.ChambreId
                && r.Statut == "Confirmee"
                && r.DateArrivee < reservation.DateDepart
                && r.DateDepart > reservation.DateArrivee);
            if (conflit)
                return "Impossible de confirmer : une autre réservation confirmée occupe cette chambre sur ces dates.";
        }
        reservation.Statut = statut;
        if (reservation.Chambre != null)
        {
            if (statut == "Confirmee") reservation.Chambre.Etat = "Reservee";
            else if (statut == "Annulee" || statut == "Terminee") reservation.Chambre.Etat = "Libre";
        }
        if (statut == "Annulee")
        {
            foreach (var paiement in reservation.Paiements)
            {
                if (paiement.Statut == "EnAttente") paiement.Statut = "Annule";
                else if (paiement.Statut == "Paye") paiement.Statut = "Rembourse";
            }
        }
        await _db.SaveChangesAsync();
        if (reservation.Client != null && statut == "Confirmee")
        {
            _email.EnvoyerEnArrierePlan(reservation.Client.Email,
                "Réservation confirmée " + reservation.CodeConfirmation,
                $"<p>Bonjour {WebUtility.HtmlEncode(reservation.Client.Prenom)},</p><p>Votre réservation {WebUtility.HtmlEncode(reservation.CodeConfirmation)} est confirmée. À très bientôt à l'Hôtel Atlas !</p>");
        }
        if (reservation.Client != null && statut == "Annulee")
        {
            _email.EnvoyerEnArrierePlan(reservation.Client.Email,
                "Réservation annulée " + reservation.CodeConfirmation,
                $"<p>Bonjour {WebUtility.HtmlEncode(reservation.Client.Prenom)},</p><p>Votre réservation {WebUtility.HtmlEncode(reservation.CodeConfirmation)} a été annulée. Contactez-nous pour toute question.</p>");
        }
        return null;
    }

    public async Task<IActionResult> TelechargerBon(int id)
    {
        var reservation = await ChargerAsync(id);
        if (reservation == null) return NotFound();
        return File(_pdf.GenererBonReservation(reservation), "application/pdf",
            "bon-reservation-" + reservation.CodeConfirmation + ".pdf");
    }

    private async Task<Reservation?> ChargerAsync(int id)
    {
        return await _db.Reservations
            .Include(r => r.Client)
            .Include(r => r.Chambre).ThenInclude(c => c!.TypeChambre)
            .Include(r => r.Paiements)
            .FirstOrDefaultAsync(r => r.Id == id);
    }
}
