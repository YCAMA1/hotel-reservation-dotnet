using HotelReservation.Web.Data;
using HotelReservation.Web.Helpers;
using HotelReservation.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class ClientsController : Controller
{
    private readonly HotelDbContext _db;

    public ClientsController(HotelDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? recherche = null, string? tri = null, int page = 1)
    {
        var requete = _db.Clients.Include(c => c.Reservations).AsQueryable();
        if (!string.IsNullOrWhiteSpace(recherche))
        {
            var terme = recherche.Trim().ToLower();
            requete = requete.Where(c => c.Nom.ToLower().Contains(terme) || c.Prenom.ToLower().Contains(terme)
                || c.Email.ToLower().Contains(terme) || (c.Cin != null && c.Cin.ToLower().Contains(terme)));
        }
        requete = tri switch
        {
            "nom_desc" => requete.OrderByDescending(c => c.Nom),
            "reservations" => requete.OrderByDescending(c => c.Reservations.Count),
            _ => requete.OrderBy(c => c.Nom)
        };
        var resultat = await PagedList<Client>.CreerAsync(requete, page);
        ViewBag.Recherche = recherche;
        ViewBag.Tri = tri;
        ViewBag.Page = resultat.Page;
        ViewBag.TotalPages = resultat.TotalPages;
        return View(resultat);
    }

    public async Task<IActionResult> Details(int id)
    {
        var client = await _db.Clients
            .Include(c => c.Reservations).ThenInclude(r => r.Chambre).ThenInclude(ch => ch!.TypeChambre)
            .FirstOrDefaultAsync(c => c.Id == id);
        if (client == null) return NotFound();
        return View(client);
    }

    public IActionResult Create()
    {
        ViewBag.Titre = "Nouveau client";
        return View("Formulaire", new Client());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Client model)
    {
        ViewBag.Titre = "Nouveau client";
        Valider(model);
        if (!ModelState.IsValid) return View("Formulaire", model);
        model.Id = 0;
        model.UtilisateurId = null;
        model.Nom = model.Nom.Trim();
        model.Prenom = model.Prenom.Trim();
        model.Email = model.Email.Trim().ToLowerInvariant();
        _db.Clients.Add(model);
        await _db.SaveChangesAsync();
        TempData["Succes"] = "Client créé.";
        return RedirectToAction("Index");
    }

    public async Task<IActionResult> Edit(int id)
    {
        var client = await _db.Clients.FindAsync(id);
        if (client == null) return NotFound();
        ViewBag.Titre = "Modifier le client";
        return View("Formulaire", client);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Client model)
    {
        ViewBag.Titre = "Modifier le client";
        var client = await _db.Clients.FindAsync(id);
        if (client == null) return NotFound();
        Valider(model);
        if (!ModelState.IsValid) return View("Formulaire", model);
        client.Nom = model.Nom.Trim();
        client.Prenom = model.Prenom.Trim();
        client.Email = model.Email.Trim().ToLowerInvariant();
        client.Telephone = model.Telephone;
        client.Adresse = model.Adresse;
        client.Cin = model.Cin;
        await _db.SaveChangesAsync();
        TempData["Succes"] = "Client mis à jour.";
        return RedirectToAction("Index");
    }

    public async Task<IActionResult> Delete(int id)
    {
        var client = await _db.Clients.FindAsync(id);
        if (client == null) return NotFound();
        return View(client);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var client = await _db.Clients.Include(c => c.Reservations).FirstOrDefaultAsync(c => c.Id == id);
        if (client != null)
        {
            if (client.Reservations.Any())
            {
                TempData["Erreur"] = "Impossible de supprimer un client qui a des réservations.";
                return RedirectToAction("Index");
            }
            _db.Clients.Remove(client);
            await _db.SaveChangesAsync();
            TempData["Succes"] = "Client supprimé.";
        }
        return RedirectToAction("Index");
    }

    private void Valider(Client model)
    {
        if (string.IsNullOrWhiteSpace(model.Nom)) ModelState.AddModelError("Nom", "Le nom est obligatoire.");
        if (string.IsNullOrWhiteSpace(model.Prenom)) ModelState.AddModelError("Prenom", "Le prénom est obligatoire.");
        if (string.IsNullOrWhiteSpace(model.Email) || !model.Email.Contains("@"))
            ModelState.AddModelError("Email", "Email invalide.");
    }
}
