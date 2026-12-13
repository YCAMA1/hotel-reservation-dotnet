using HotelReservation.Web.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class DashboardController : Controller
{
    private readonly HotelDbContext _db;

    public DashboardController(HotelDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var aujourdhui = DateTime.Today;
        ViewBag.RevenusTotal = await _db.Paiements.Where(p => p.Statut == "Paye" && p.Reservation!.Statut != "Annulee").SumAsync(p => (decimal?)p.Montant) ?? 0;
        ViewBag.RevenusMois = await _db.Paiements
            .Where(p => p.Statut == "Paye" && p.Reservation!.Statut != "Annulee" && p.DatePaiement.Year == aujourdhui.Year && p.DatePaiement.Month == aujourdhui.Month)
            .SumAsync(p => (decimal?)p.Montant) ?? 0;
        ViewBag.TotalReservations = await _db.Reservations.CountAsync();
        ViewBag.ReservationsAujourdhui = await _db.Reservations.CountAsync(r => r.DateReservation.Date == aujourdhui);
        ViewBag.ArriveesAujourdhui = await _db.Reservations.CountAsync(r => r.DateArrivee.Date == aujourdhui && r.Statut != "Annulee");
        ViewBag.EnAttente = await _db.Reservations.CountAsync(r => r.Statut == "EnAttente");
        ViewBag.TotalClients = await _db.Clients.CountAsync();
        ViewBag.TotalChambres = await _db.Chambres.CountAsync();
        var occupees = await _db.Reservations
            .Where(r => r.Statut == "Confirmee" && r.DateArrivee <= aujourdhui && r.DateDepart > aujourdhui)
            .Select(r => r.ChambreId).Distinct().CountAsync();
        ViewBag.ChambresOccupees = occupees;
        ViewBag.TauxOccupation = ViewBag.TotalChambres > 0
            ? Math.Round(occupees * 100.0 / (int)ViewBag.TotalChambres, 1)
            : 0;
        ViewBag.AlertesNonLues = await _db.Alertes.CountAsync(a => !a.Lue);
        ViewBag.DernieresReservations = await _db.Reservations
            .Include(r => r.Client)
            .Include(r => r.Chambre).ThenInclude(c => c!.TypeChambre)
            .OrderByDescending(r => r.DateReservation)
            .Take(8).ToListAsync();
        ViewBag.DernieresAlertes = await _db.Alertes.OrderByDescending(a => a.DateCreation).Take(5).ToListAsync();
        return View();
    }
}
