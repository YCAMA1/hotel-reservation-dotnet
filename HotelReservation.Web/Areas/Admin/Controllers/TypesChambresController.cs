using HotelReservation.Web.Data;
using HotelReservation.Web.Helpers;
using HotelReservation.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class TypesChambresController : Controller
{
    private readonly HotelDbContext _db;
    private readonly IWebHostEnvironment _env;

    public TypesChambresController(HotelDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    public async Task<IActionResult> Index(string? recherche = null, string? tri = null, int page = 1)
    {
        var requete = _db.TypesChambres.Include(t => t.Chambres).AsQueryable();
        if (!string.IsNullOrWhiteSpace(recherche))
        {
            var terme = recherche.Trim().ToLower();
            requete = requete.Where(t => t.Nom.ToLower().Contains(terme) || (t.Description != null && t.Description.ToLower().Contains(terme)));
        }
        requete = tri switch
        {
            "prix_desc" => requete.OrderByDescending(t => (double)t.PrixParNuit),
            "capacite" => requete.OrderByDescending(t => t.Capacite),
            "nom" => requete.OrderBy(t => t.Nom),
            _ => requete.OrderBy(t => (double)t.PrixParNuit)
        };
        var resultat = await PagedList<TypeChambre>.CreerAsync(requete, page);
        ViewBag.Recherche = recherche;
        ViewBag.Tri = tri;
        ViewBag.Page = resultat.Page;
        ViewBag.TotalPages = resultat.TotalPages;
        return View(resultat);
    }

    public IActionResult Create()
    {
        ViewBag.Titre = "Nouveau type de chambre";
        return View("Formulaire", new TypeChambre { Capacite = 2 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TypeChambre model, IFormFile? image)
    {
        ViewBag.Titre = "Nouveau type de chambre";
        Valider(model);
        if (!ModelState.IsValid) return View("Formulaire", model);
        var url = await EnregistrerImageAsync(image);
        if (url != null) model.ImageUrl = url;
        model.Id = 0;
        model.Nom = model.Nom.Trim();
        _db.TypesChambres.Add(model);
        await _db.SaveChangesAsync();
        TempData["Succes"] = "Type de chambre créé.";
        return RedirectToAction("Index");
    }

    public async Task<IActionResult> Edit(int id)
    {
        var type = await _db.TypesChambres.FindAsync(id);
        if (type == null) return NotFound();
        ViewBag.Titre = "Modifier le type de chambre";
        return View("Formulaire", type);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, TypeChambre model, IFormFile? image)
    {
        ViewBag.Titre = "Modifier le type de chambre";
        var type = await _db.TypesChambres.FindAsync(id);
        if (type == null) return NotFound();
        Valider(model);
        if (!ModelState.IsValid) return View("Formulaire", model);
        type.Nom = model.Nom.Trim();
        type.Description = model.Description;
        type.Capacite = model.Capacite;
        type.PrixParNuit = model.PrixParNuit;
        type.Equipements = model.Equipements;
        if (!string.IsNullOrWhiteSpace(model.ImageUrl)) type.ImageUrl = model.ImageUrl;
        var url = await EnregistrerImageAsync(image);
        if (url != null) type.ImageUrl = url;
        await _db.SaveChangesAsync();
        TempData["Succes"] = "Type de chambre mis à jour.";
        return RedirectToAction("Index");
    }

    public async Task<IActionResult> Delete(int id)
    {
        var type = await _db.TypesChambres.Include(t => t.Chambres).FirstOrDefaultAsync(t => t.Id == id);
        if (type == null) return NotFound();
        return View(type);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var type = await _db.TypesChambres.Include(t => t.Chambres).FirstOrDefaultAsync(t => t.Id == id);
        if (type != null)
        {
            if (type.Chambres.Any())
            {
                TempData["Erreur"] = "Supprimez d'abord les chambres de ce type.";
                return RedirectToAction("Index");
            }
            _db.TypesChambres.Remove(type);
            await _db.SaveChangesAsync();
            TempData["Succes"] = "Type de chambre supprimé.";
        }
        return RedirectToAction("Index");
    }

    private void Valider(TypeChambre model)
    {
        if (string.IsNullOrWhiteSpace(model.Nom)) ModelState.AddModelError("Nom", "Le nom est obligatoire.");
        if (model.Capacite < 1) ModelState.AddModelError("Capacite", "Capacité minimum : 1.");
        if (model.PrixParNuit <= 0) ModelState.AddModelError("PrixParNuit", "Le prix doit être positif.");
    }

    private async Task<string?> EnregistrerImageAsync(IFormFile? image)
    {
        if (image == null || image.Length == 0) return null;
        var extensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        var extension = Path.GetExtension(image.FileName).ToLowerInvariant();
        if (!extensions.Contains(extension)) return null;
        var dossier = Path.Combine(_env.WebRootPath, "images");
        Directory.CreateDirectory(dossier);
        var nomFichier = Guid.NewGuid().ToString("N") + extension;
        await using var flux = new FileStream(Path.Combine(dossier, nomFichier), FileMode.Create);
        await image.CopyToAsync(flux);
        return "/images/" + nomFichier;
    }
}
