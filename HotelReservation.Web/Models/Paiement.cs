using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace HotelReservation.Web.Models;

public class Paiement
{
    public int Id { get; set; }
    public int ReservationId { get; set; }
    [ValidateNever]
    public Reservation? Reservation { get; set; }
    public decimal Montant { get; set; }
    public string ModePaiement { get; set; } = "Carte";
    public DateTime DatePaiement { get; set; } = DateTime.Now;
    public string Statut { get; set; } = "Paye";
}
