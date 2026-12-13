using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace HotelReservation.Web.Models;

public class TypeChambre
{
    public int Id { get; set; }
    public string Nom { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int Capacite { get; set; } = 2;
    public decimal PrixParNuit { get; set; }
    public string? ImageUrl { get; set; }
    public string? Equipements { get; set; }
    [ValidateNever]
    public ICollection<Chambre> Chambres { get; set; } = new List<Chambre>();
}
