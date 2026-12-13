using HotelReservation.Web.Data;
using HotelReservation.Web.Helpers;
using HotelReservation.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class PaiementsController : Controller
{
    private readonly HotelDbContext _db;

    public PaiementsController(HotelDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? recherche = null, string? statut = null, string? mode = null, string? tri = null, int page = 1)
    {
        var requete = _db.Paiements
            .Include(p => p.Reservation).ThenInclude(r => r!.Client)
            .AsQueryable();
        if (!string.IsNullOrWhiteSpace(recherche))
        {
            var terme = recherche.Trim().ToLower();
            requete = requete.Where(p => p.Reservation!.CodeConfirmation.ToLower().Contains(terme)
                || p.Reservation.Client!.Nom.ToLower().Contains(terme));
        }
        if (!string.IsNullOrWhiteSpace(statut))
            requete = requete.Where(p => p.Statut == statut);
        if (!string.IsNullOrWhiteSpace(mode))
            requete = requete.Where(p => p.ModePaiement == mode);
        requete = tri switch
        {
            "montant_desc" => requete.OrderByDescending(p => (double)p.Montant),
            "montant" => requete.OrderBy(p => (double)p.Montant),
            "ancien" => requete.OrderBy(p => p.DatePaiement),
            _ => requete.OrderByDescending(p => p.DatePaiement)
        };
        var resultat = await PagedList<Paiement>.CreerAsync(requete, page);
        ViewBag.Recherche = recherche;
        ViewBag.Statut = statut;
        ViewBag.Mode = mode;
        ViewBag.Tri = tri;
        ViewBag.TotalPaye = await _db.Paiements.Where(p => p.Statut == "Paye" && p.Reservation!.Statut != "Annulee").SumAsync(p => (decimal?)p.Montant) ?? 0;
        ViewBag.Page = resultat.Page;
        ViewBag.TotalPages = resultat.TotalPages;
        return View(resultat);
    }

    public async Task<IActionResult> Create(int? reservationId = null)
    {
        ViewBag.Titre = "Nouveau paiement";
        await ChargerReservationsAsync(reservationId);
        return View("Formulaire", new Paiement
        {
            ReservationId = reservationId ?? 0,
            DatePaiement = DateTime.Now,
            Statut = "Paye"
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Paiement model)
    {
        ViewBag.Titre = "Nouveau paiement";
        await ValiderAsync(model);
        if (!ModelState.IsValid)
        {
            await ChargerReservationsAsync(model.ReservationId);
            return View("Formulaire", model);
        }
        model.Id = 0;
        _db.Paiements.Add(model);
        await _db.SaveChangesAsync();
        TempData["Succes"] = "Paiement enregistré.";
        return RedirectToAction("Index");
    }

    public async Task<IActionResult> Edit(int id)
    {
        var paiement = await _db.Paiements.FindAsync(id);
        if (paiement == null) return NotFound();
        ViewBag.Titre = "Modifier le paiement";
        await ChargerReservationsAsync(paiement.ReservationId);
        return View("Formulaire", paiement);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Paiement model)
    {
        ViewBag.Titre = "Modifier le paiement";
        var paiement = await _db.Paiements.FindAsync(id);
        if (paiement == null) return NotFound();
        await ValiderAsync(model);
        if (!ModelState.IsValid)
        {
            await ChargerReservationsAsync(model.ReservationId);
            return View("Formulaire", model);
        }
        paiement.ReservationId = model.ReservationId;
        paiement.Montant = model.Montant;
        paiement.ModePaiement = model.ModePaiement;
        paiement.DatePaiement = model.DatePaiement;
        paiement.Statut = model.Statut;
        await _db.SaveChangesAsync();
        TempData["Succes"] = "Paiement mis à jour.";
        return RedirectToAction("Index");
    }

    public async Task<IActionResult> Delete(int id)
    {
        var paiement = await _db.Paiements
            .Include(p => p.Reservation)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (paiement == null) return NotFound();
        return View(paiement);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var paiement = await _db.Paiements.FindAsync(id);
        if (paiement != null)
        {
            _db.Paiements.Remove(paiement);
            await _db.SaveChangesAsync();
            TempData["Succes"] = "Paiement supprimé.";
        }
        return RedirectToAction("Index");
    }

    private async Task ChargerReservationsAsync(int? selection = null)
    {
        var reservations = await _db.Reservations
            .Include(r => r.Client)
            .OrderByDescending(r => r.DateReservation)
            .Take(100)
            .ToListAsync();
        if (selection.HasValue && selection.Value > 0 && reservations.All(r => r.Id != selection.Value))
        {
            var courante = await _db.Reservations
                .Include(r => r.Client)
                .FirstOrDefaultAsync(r => r.Id == selection.Value);
            if (courante != null) reservations.Insert(0, courante);
        }
        var items = reservations.Select(r => new
        {
            r.Id,
            Libelle = r.CodeConfirmation + " - " + r.Client?.Prenom + " " + r.Client?.Nom + " (" + r.MontantTotal.ToString("0") + " MAD)"
        }).ToList();
        ViewBag.ReservationsSelect = new SelectList(items, "Id", "Libelle", selection);
    }

    private async Task ValiderAsync(Paiement model)
    {
        if (model.ReservationId <= 0)
            ModelState.AddModelError("ReservationId", "Choisissez une réservation.");
        else if (!await _db.Reservations.AnyAsync(r => r.Id == model.ReservationId))
            ModelState.AddModelError("ReservationId", "Cette réservation n'existe pas.");
        if (model.Montant <= 0) ModelState.AddModelError("Montant", "Le montant doit être positif.");
        if (model.ModePaiement != "Carte" && model.ModePaiement != "Especes" && model.ModePaiement != "Virement")
            ModelState.AddModelError("ModePaiement", "Mode de paiement invalide.");
        if (model.Statut != "Paye" && model.Statut != "EnAttente" && model.Statut != "Rembourse" && model.Statut != "Annule")
            ModelState.AddModelError("Statut", "Statut invalide.");
    }
}
