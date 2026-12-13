using System.Security.Claims;
using HotelReservation.Web.Data;
using HotelReservation.Web.Helpers;
using HotelReservation.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class UtilisateursController : Controller
{
    private readonly HotelDbContext _db;

    public UtilisateursController(HotelDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? recherche = null, string? role = null, string? tri = null, int page = 1)
    {
        var requete = _db.Utilisateurs.AsQueryable();
        if (!string.IsNullOrWhiteSpace(recherche))
        {
            var terme = recherche.Trim().ToLower();
            requete = requete.Where(u => u.Nom.ToLower().Contains(terme) || u.Prenom.ToLower().Contains(terme) || u.Email.ToLower().Contains(terme));
        }
        if (!string.IsNullOrWhiteSpace(role))
            requete = requete.Where(u => u.Role == role);
        requete = tri switch
        {
            "nom" => requete.OrderBy(u => u.Nom),
            "ancien" => requete.OrderBy(u => u.DateCreation),
            _ => requete.OrderByDescending(u => u.DateCreation)
        };
        var resultat = await PagedList<Utilisateur>.CreerAsync(requete, page);
        ViewBag.Recherche = recherche;
        ViewBag.Role = role;
        ViewBag.Tri = tri;
        ViewBag.Page = resultat.Page;
        ViewBag.TotalPages = resultat.TotalPages;
        return View(resultat);
    }

    public IActionResult Create()
    {
        ViewBag.Titre = "Nouvel utilisateur";
        return View("Formulaire", new Utilisateur { Actif = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Utilisateur model, string? motDePasse)
    {
        ViewBag.Titre = "Nouvel utilisateur";
        await ValiderAsync(model, motDePasse, true);
        if (!ModelState.IsValid) return View("Formulaire", model);
        model.Id = 0;
        model.Nom = model.Nom.Trim();
        model.Prenom = model.Prenom.Trim();
        model.Email = model.Email.Trim().ToLowerInvariant();
        model.MotDePasseHash = PasswordHelper.Hash(motDePasse!);
        model.DateCreation = DateTime.Now;
        if (model.Role == "Client")
        {
            model.Client = new Client
            {
                Nom = model.Nom,
                Prenom = model.Prenom,
                Email = model.Email,
                Telephone = model.Telephone
            };
        }
        _db.Utilisateurs.Add(model);
        await _db.SaveChangesAsync();
        TempData["Succes"] = "Utilisateur créé.";
        return RedirectToAction("Index");
    }

    public async Task<IActionResult> Edit(int id)
    {
        var utilisateur = await _db.Utilisateurs.FindAsync(id);
        if (utilisateur == null) return NotFound();
        ViewBag.Titre = "Modifier l'utilisateur";
        return View("Formulaire", utilisateur);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Utilisateur model, string? motDePasse)
    {
        ViewBag.Titre = "Modifier l'utilisateur";
        var utilisateur = await _db.Utilisateurs.FindAsync(id);
        if (utilisateur == null) return NotFound();
        await ValiderAsync(model, motDePasse, false, id);
        if (id == IdCourant() && model.Role != "Admin")
            ModelState.AddModelError("Role", "Vous ne pouvez pas retirer votre propre rôle d'administrateur.");
        if (id == IdCourant() && !model.Actif)
            ModelState.AddModelError("Actif", "Vous ne pouvez pas désactiver votre propre compte.");
        if (utilisateur.Role == "Admin" && utilisateur.Actif && (model.Role != "Admin" || !model.Actif)
            && !await _db.Utilisateurs.AnyAsync(u => u.Id != id && u.Role == "Admin" && u.Actif))
            ModelState.AddModelError("Role", "Impossible : c'est le dernier administrateur actif.");
        if (!ModelState.IsValid) return View("Formulaire", model);
        utilisateur.Nom = model.Nom.Trim();
        utilisateur.Prenom = model.Prenom.Trim();
        utilisateur.Email = model.Email.Trim().ToLowerInvariant();
        utilisateur.Telephone = model.Telephone;
        utilisateur.Role = model.Role;
        utilisateur.Actif = model.Actif;
        if (!string.IsNullOrWhiteSpace(motDePasse))
            utilisateur.MotDePasseHash = PasswordHelper.Hash(motDePasse);
        await _db.SaveChangesAsync();
        TempData["Succes"] = "Utilisateur mis à jour.";
        return RedirectToAction("Index");
    }

    public async Task<IActionResult> Delete(int id)
    {
        var utilisateur = await _db.Utilisateurs.FindAsync(id);
        if (utilisateur == null) return NotFound();
        return View(utilisateur);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var utilisateur = await _db.Utilisateurs.FindAsync(id);
        if (utilisateur != null && id == IdCourant())
        {
            TempData["Erreur"] = "Vous ne pouvez pas supprimer votre propre compte.";
            return RedirectToAction("Index");
        }
        if (utilisateur != null && utilisateur.Role == "Admin" && utilisateur.Actif
            && !await _db.Utilisateurs.AnyAsync(u => u.Id != id && u.Role == "Admin" && u.Actif))
        {
            TempData["Erreur"] = "Impossible de supprimer le dernier administrateur actif.";
            return RedirectToAction("Index");
        }
        if (utilisateur != null)
        {
            _db.Utilisateurs.Remove(utilisateur);
            await _db.SaveChangesAsync();
            TempData["Succes"] = "Utilisateur supprimé.";
        }
        return RedirectToAction("Index");
    }

    private async Task ValiderAsync(Utilisateur model, string? motDePasse, bool creation, int? idExclu = null)
    {
        model.Nom = (model.Nom ?? string.Empty).Trim();
        model.Prenom = (model.Prenom ?? string.Empty).Trim();
        model.Email = (model.Email ?? string.Empty).Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(model.Nom)) ModelState.AddModelError("Nom", "Le nom est obligatoire.");
        if (string.IsNullOrWhiteSpace(model.Prenom)) ModelState.AddModelError("Prenom", "Le prénom est obligatoire.");
        if (model.Role != "Admin" && model.Role != "Client")
            ModelState.AddModelError("Role", "Rôle invalide.");
        if (string.IsNullOrWhiteSpace(model.Email) || !model.Email.Contains("@"))
            ModelState.AddModelError("Email", "Email invalide.");
        else if (await _db.Utilisateurs.AnyAsync(u => u.Email.ToLower() == model.Email && u.Id != idExclu))
            ModelState.AddModelError("Email", "Cet email est déjà utilisé.");
        if (creation && (string.IsNullOrWhiteSpace(motDePasse) || motDePasse.Length < 6))
            ModelState.AddModelError("motDePasse", "Mot de passe de 6 caractères minimum obligatoire.");
        if (!creation && !string.IsNullOrWhiteSpace(motDePasse) && motDePasse.Length < 6)
            ModelState.AddModelError("motDePasse", "Mot de passe de 6 caractères minimum.");
    }

    private int IdCourant()
    {
        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    }
}
