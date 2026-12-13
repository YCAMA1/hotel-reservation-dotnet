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
public class ChambresController : Controller
{
    private readonly HotelDbContext _db;

    public ChambresController(HotelDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? recherche = null, string? etat = null, int? typeId = null, string? tri = null, int page = 1)
    {
        var requete = _db.Chambres.Include(c => c.TypeChambre).AsQueryable();
        if (!string.IsNullOrWhiteSpace(recherche))
        {
            var terme = recherche.Trim().ToLower();
            requete = requete.Where(c => c.Numero.ToLower().Contains(terme) || c.TypeChambre!.Nom.ToLower().Contains(terme));
        }
        if (!string.IsNullOrWhiteSpace(etat))
            requete = requete.Where(c => c.Etat == etat);
        if (typeId.HasValue)
            requete = requete.Where(c => c.TypeChambreId == typeId.Value);
        requete = tri switch
        {
            "etage" => requete.OrderBy(c => c.Etage).ThenBy(c => c.Numero),
            "prix_desc" => requete.OrderByDescending(c => (double)c.TypeChambre!.PrixParNuit),
            _ => requete.OrderBy(c => c.Numero)
        };
        var resultat = await PagedList<Chambre>.CreerAsync(requete, page);
        ViewBag.Recherche = recherche;
        ViewBag.Etat = etat;
        ViewBag.TypeId = typeId;
        ViewBag.Tri = tri;
        ViewBag.Types = await _db.TypesChambres.OrderBy(t => t.Nom).ToListAsync();
        ViewBag.Page = resultat.Page;
        ViewBag.TotalPages = resultat.TotalPages;
        return View(resultat);
    }

    public async Task<IActionResult> Create()
    {
        ViewBag.Titre = "Nouvelle chambre";
        await ChargerTypesAsync();
        return View("Formulaire", new Chambre { Disponible = true, Etat = "Libre" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Chambre model)
    {
        ViewBag.Titre = "Nouvelle chambre";
        await ValiderAsync(model);
        if (!ModelState.IsValid)
        {
            await ChargerTypesAsync(model.TypeChambreId);
            return View("Formulaire", model);
        }
        model.Id = 0;
        model.Numero = model.Numero.Trim();
        _db.Chambres.Add(model);
        await _db.SaveChangesAsync();
        TempData["Succes"] = "Chambre créée.";
        return RedirectToAction("Index");
    }

    public async Task<IActionResult> Edit(int id)
    {
        var chambre = await _db.Chambres.FindAsync(id);
        if (chambre == null) return NotFound();
        ViewBag.Titre = "Modifier la chambre";
        await ChargerTypesAsync(chambre.TypeChambreId);
        return View("Formulaire", chambre);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Chambre model)
    {
        ViewBag.Titre = "Modifier la chambre";
        var chambre = await _db.Chambres.FindAsync(id);
        if (chambre == null) return NotFound();
        await ValiderAsync(model, id);
        if (!ModelState.IsValid)
        {
            await ChargerTypesAsync(model.TypeChambreId);
            return View("Formulaire", model);
        }
        chambre.Numero = model.Numero.Trim();
        chambre.Etage = model.Etage;
        chambre.TypeChambreId = model.TypeChambreId;
        chambre.Disponible = model.Disponible;
        chambre.Etat = model.Etat;
        await _db.SaveChangesAsync();
        TempData["Succes"] = "Chambre mise à jour.";
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BasculerDisponibilite(int id)
    {
        var chambre = await _db.Chambres.FindAsync(id);
        if (chambre != null)
        {
            chambre.Disponible = !chambre.Disponible;
            chambre.Etat = chambre.Disponible ? "Libre" : "HorsService";
            await _db.SaveChangesAsync();
            TempData["Succes"] = $"Chambre {chambre.Numero} : {(chambre.Disponible ? "disponible" : "indisponible")}.";
        }
        return RedirectToAction("Index");
    }

    public async Task<IActionResult> Delete(int id)
    {
        var chambre = await _db.Chambres.Include(c => c.TypeChambre).FirstOrDefaultAsync(c => c.Id == id);
        if (chambre == null) return NotFound();
        return View(chambre);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var chambre = await _db.Chambres.Include(c => c.Reservations).FirstOrDefaultAsync(c => c.Id == id);
        if (chambre != null)
        {
            if (chambre.Reservations.Any())
            {
                TempData["Erreur"] = "Impossible de supprimer une chambre qui a des réservations.";
                return RedirectToAction("Index");
            }
            _db.Chambres.Remove(chambre);
            await _db.SaveChangesAsync();
            TempData["Succes"] = "Chambre supprimée.";
        }
        return RedirectToAction("Index");
    }

    private async Task ChargerTypesAsync(int? selection = null)
    {
        var types = await _db.TypesChambres.OrderBy(t => t.Nom).ToListAsync();
        ViewBag.TypesSelect = new SelectList(types, "Id", "Nom", selection);
    }

    private async Task ValiderAsync(Chambre model, int? idExclu = null)
    {
        if (string.IsNullOrWhiteSpace(model.Numero)) ModelState.AddModelError("Numero", "Le numéro est obligatoire.");
        else if (await _db.Chambres.AnyAsync(c => c.Numero == model.Numero.Trim() && c.Id != idExclu))
            ModelState.AddModelError("Numero", "Ce numéro de chambre existe déjà.");
        if (model.TypeChambreId <= 0)
            ModelState.AddModelError("TypeChambreId", "Choisissez un type de chambre.");
        else if (!await _db.TypesChambres.AnyAsync(t => t.Id == model.TypeChambreId))
            ModelState.AddModelError("TypeChambreId", "Ce type de chambre n'existe pas.");
        if (model.Etat != "Libre" && model.Etat != "Reservee" && model.Etat != "Occupee" && model.Etat != "HorsService")
            ModelState.AddModelError("Etat", "État invalide.");
    }
}
