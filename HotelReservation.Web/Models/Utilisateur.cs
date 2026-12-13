using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace HotelReservation.Web.Models;

public class Utilisateur
{
    public int Id { get; set; }
    public string Nom { get; set; } = string.Empty;
    public string Prenom { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    [ValidateNever]
    public string MotDePasseHash { get; set; } = string.Empty;
    public string Role { get; set; } = "Client";
    public string? Telephone { get; set; }
    public DateTime DateCreation { get; set; } = DateTime.Now;
    public bool Actif { get; set; } = true;
    [ValidateNever]
    public Client? Client { get; set; }
}
