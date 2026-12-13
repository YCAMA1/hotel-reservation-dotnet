using HotelReservation.Web.Data;
using HotelReservation.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Web.Controllers;

public class HomeController : Controller
{
    private readonly HotelDbContext _db;

    public HomeController(HotelDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.Types = await _db.TypesChambres.OrderBy(t => (double)t.PrixParNuit).ToListAsync();
        return View(new RechercheChambreViewModel());
    }

    public async Task<IActionResult> Chambres(DateTime? dateArrivee, DateTime? dateDepart, int nombrePersonnes = 1, string? recherche = null, string? tri = null, int page = 1)
    {
        var arrivee = (dateArrivee ?? DateTime.Today.AddDays(1)).Date;
        var depart = (dateDepart ?? DateTime.Today.AddDays(3)).Date;
        if (depart <= arrivee) depart = arrivee.AddDays(1);

        var requete = _db.Chambres
            .Include(c => c.TypeChambre)
            .Where(c => c.Disponible && c.Etat != "HorsService" && c.TypeChambre!.Capacite >= nombrePersonnes)
            .Where(c => !_db.Reservations.Any(r => r.ChambreId == c.Id
                && r.Statut != "Annulee"
                && r.DateArrivee < depart
                && r.DateDepart > arrivee));

        if (!string.IsNullOrWhiteSpace(recherche))
        {
            var terme = recherche.Trim().ToLower();
            requete = requete.Where(c => c.TypeChambre!.Nom.ToLower().Contains(terme) || c.Numero.ToLower().Contains(terme));
        }

        requete = tri switch
        {
            "prix_desc" => requete.OrderByDescending(c => (double)c.TypeChambre!.PrixParNuit),
            "capacite" => requete.OrderByDescending(c => c.TypeChambre!.Capacite),
            _ => requete.OrderBy(c => (double)c.TypeChambre!.PrixParNuit)
        };

        var resultat = await Helpers.PagedList<Chambre>.CreerAsync(requete, page, 9);
        ViewBag.DateArrivee = arrivee;
        ViewBag.DateDepart = depart;
        ViewBag.NombrePersonnes = nombrePersonnes;
        ViewBag.Recherche = recherche;
        ViewBag.Tri = tri;
        ViewBag.Page = resultat.Page;
        ViewBag.TotalPages = resultat.TotalPages;
        return View(resultat);
    }

    public IActionResult Erreur()
    {
        return View();
    }
}
