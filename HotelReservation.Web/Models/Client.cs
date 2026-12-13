using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace HotelReservation.Web.Models;

public class Client
{
    public int Id { get; set; }
    public string Nom { get; set; } = string.Empty;
    public string Prenom { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Telephone { get; set; }
    public string? Adresse { get; set; }
    public string? Cin { get; set; }
    public int? UtilisateurId { get; set; }
    [ValidateNever]
    public Utilisateur? Utilisateur { get; set; }
    [ValidateNever]
    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}
