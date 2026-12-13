using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace HotelReservation.Web.Models;

public class Reservation
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    [ValidateNever]
    public Client? Client { get; set; }
    public int ChambreId { get; set; }
    [ValidateNever]
    public Chambre? Chambre { get; set; }
    public DateTime DateArrivee { get; set; }
    public DateTime DateDepart { get; set; }
    public int NombrePersonnes { get; set; } = 1;
    public decimal MontantTotal { get; set; }
    public string Statut { get; set; } = "EnAttente";
    public DateTime DateReservation { get; set; } = DateTime.Now;
    public string CodeConfirmation { get; set; } = string.Empty;
    [ValidateNever]
    public ICollection<Paiement> Paiements { get; set; } = new List<Paiement>();
}
