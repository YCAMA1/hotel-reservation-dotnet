using HotelReservation.Web.Data;
using HotelReservation.Web.Helpers;
using HotelReservation.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class AlertesController : Controller
{
    private readonly HotelDbContext _db;

    public AlertesController(HotelDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? recherche = null, string? type = null, string? etat = null, string? tri = null, int page = 1)
    {
        var requete = _db.Alertes.AsQueryable();
        if (!string.IsNullOrWhiteSpace(recherche))
        {
            var terme = recherche.Trim().ToLower();
            requete = requete.Where(a => a.Titre.ToLower().Contains(terme) || a.Message.ToLower().Contains(terme));
        }
        if (!string.IsNullOrWhiteSpace(type))
            requete = requete.Where(a => a.Type == type);
        if (etat == "nonlues")
            requete = requete.Where(a => !a.Lue);
        else if (etat == "lues")
            requete = requete.Where(a => a.Lue);
        requete = tri switch
        {
            "ancien" => requete.OrderBy(a => a.DateCreation),
            "type" => requete.OrderBy(a => a.Type),
            _ => requete.OrderByDescending(a => a.DateCreation)
        };
        var resultat = await PagedList<Alerte>.CreerAsync(requete, page);
        ViewBag.Recherche = recherche;
        ViewBag.Type = type;
        ViewBag.Etat = etat;
        ViewBag.Tri = tri;
        ViewBag.Page = resultat.Page;
        ViewBag.TotalPages = resultat.TotalPages;
        return View(resultat);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarquerLue(int id)
    {
        var alerte = await _db.Alertes.FindAsync(id);
        if (alerte != null)
        {
            alerte.Lue = !alerte.Lue;
            await _db.SaveChangesAsync();
        }
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToutMarquerLu()
    {
        var alertes = await _db.Alertes.Where(a => !a.Lue).ToListAsync();
        foreach (var alerte in alertes) alerte.Lue = true;
        await _db.SaveChangesAsync();
        TempData["Succes"] = "Toutes les alertes sont marquées comme lues.";
        return RedirectToAction("Index");
    }

    public IActionResult Create()
    {
        return View(new Alerte());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Alerte model)
    {
        if (string.IsNullOrWhiteSpace(model.Titre)) ModelState.AddModelError("Titre", "Le titre est obligatoire.");
        if (string.IsNullOrWhiteSpace(model.Message)) ModelState.AddModelError("Message", "Le message est obligatoire.");
        if (model.Type != "Info" && model.Type != "Reservation" && model.Type != "Client" && model.Type != "Paiement")
            ModelState.AddModelError("Type", "Type d'alerte invalide.");
        if (!ModelState.IsValid) return View(model);
        model.Id = 0;
        model.DateCreation = DateTime.Now;
        _db.Alertes.Add(model);
        await _db.SaveChangesAsync();
        TempData["Succes"] = "Alerte créée.";
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var alerte = await _db.Alertes.FindAsync(id);
        if (alerte != null)
        {
            _db.Alertes.Remove(alerte);
            await _db.SaveChangesAsync();
            TempData["Succes"] = "Alerte supprimée.";
        }
        return RedirectToAction("Index");
    }
}
