using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace HotelReservation.Web.Models;

public class Chambre
{
    public int Id { get; set; }
    public string Numero { get; set; } = string.Empty;
    public int Etage { get; set; }
    public int TypeChambreId { get; set; }
    [ValidateNever]
    public TypeChambre? TypeChambre { get; set; }
    public bool Disponible { get; set; } = true;
    public string Etat { get; set; } = "Libre";
    [ValidateNever]
    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}
