using System.Net;
using System.Security.Claims;
using HotelReservation.Web.Data;
using HotelReservation.Web.Helpers;
using HotelReservation.Web.Models;
using HotelReservation.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Web.Controllers;

public class CompteController : Controller
{
    private readonly HotelDbContext _db;
    private readonly EmailService _email;

    public CompteController(HotelDbContext db, EmailService email)
    {
        _db = db;
        _email = email;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var email = model.Email.Trim().ToLowerInvariant();
        var utilisateur = await _db.Utilisateurs.FirstOrDefaultAsync(u => u.Email.ToLower() == email);
        if (utilisateur == null || !utilisateur.Actif || !PasswordHelper.Verifier(model.MotDePasse, utilisateur.MotDePasseHash))
        {
            ModelState.AddModelError("", "Email ou mot de passe incorrect, ou compte désactivé.");
            return View(model);
        }
        await ConnecterAsync(utilisateur);
        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return Redirect(model.ReturnUrl);
        }
        return utilisateur.Role == "Admin"
            ? RedirectToAction("Index", "Dashboard", new { area = "Admin" })
            : RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Register()
    {
        return View(new RegisterViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var email = model.Email.Trim().ToLowerInvariant();
        if (await _db.Utilisateurs.AnyAsync(u => u.Email == email))
        {
            ModelState.AddModelError("Email", "Un compte existe déjà avec cet email.");
            return View(model);
        }
        var utilisateur = new Utilisateur
        {
            Nom = model.Nom.Trim(),
            Prenom = model.Prenom.Trim(),
            Email = email,
            Telephone = model.Telephone,
            MotDePasseHash = PasswordHelper.Hash(model.MotDePasse),
            Role = "Client",
            Actif = true
        };
        utilisateur.Client = new Client
        {
            Nom = utilisateur.Nom,
            Prenom = utilisateur.Prenom,
            Email = email,
            Telephone = model.Telephone
        };
        _db.Utilisateurs.Add(utilisateur);
        _db.Alertes.Add(new Alerte
        {
            Titre = "Nouveau client",
            Message = $"Inscription de {utilisateur.Prenom} {utilisateur.Nom} ({email}).",
            Type = "Client"
        });
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("Email", "Un compte existe déjà avec cet email.");
            return View(model);
        }
        _email.EnvoyerEnArrierePlan(email, "Bienvenue à l'Hôtel Atlas",
            $"<p>Bonjour {WebUtility.HtmlEncode(utilisateur.Prenom)},</p><p>Votre compte a été créé avec succès. Bonne réservation !</p>");
        await ConnecterAsync(utilisateur);
        TempData["Succes"] = "Compte créé, bienvenue " + utilisateur.Prenom + " !";
        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Profil()
    {
        var utilisateur = await UtilisateurCourantAsync();
        if (utilisateur == null) return RedirectToAction("Login");
        var client = await _db.Clients.FirstOrDefaultAsync(c => c.UtilisateurId == utilisateur.Id);
        return View(new ProfilViewModel
        {
            Nom = utilisateur.Nom,
            Prenom = utilisateur.Prenom,
            Email = utilisateur.Email,
            Telephone = utilisateur.Telephone,
            Adresse = client?.Adresse,
            Cin = client?.Cin
        });
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profil(ProfilViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var utilisateur = await UtilisateurCourantAsync();
        if (utilisateur == null) return RedirectToAction("Login");
        utilisateur.Nom = model.Nom.Trim();
        utilisateur.Prenom = model.Prenom.Trim();
        utilisateur.Telephone = model.Telephone;
        var client = await _db.Clients.FirstOrDefaultAsync(c => c.UtilisateurId == utilisateur.Id);
        if (client == null)
        {
            client = new Client { Email = utilisateur.Email, UtilisateurId = utilisateur.Id };
            _db.Clients.Add(client);
        }
        client.Nom = utilisateur.Nom;
        client.Prenom = utilisateur.Prenom;
        client.Telephone = model.Telephone;
        client.Adresse = model.Adresse;
        client.Cin = model.Cin;
        await _db.SaveChangesAsync();
        TempData["Succes"] = "Profil mis à jour.";
        return RedirectToAction("Profil");
    }

    private async Task ConnecterAsync(Utilisateur utilisateur)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, utilisateur.Id.ToString()),
            new(ClaimTypes.Name, utilisateur.Prenom + " " + utilisateur.Nom),
            new(ClaimTypes.Email, utilisateur.Email),
            new(ClaimTypes.Role, utilisateur.Role)
        };
        var identite = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identite),
            new AuthenticationProperties { IsPersistent = true });
    }

    private async Task<Utilisateur?> UtilisateurCourantAsync()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(id, out var utilisateurId)) return null;
        return await _db.Utilisateurs.FindAsync(utilisateurId);
    }
}
