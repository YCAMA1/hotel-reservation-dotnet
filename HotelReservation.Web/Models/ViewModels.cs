using System.ComponentModel.DataAnnotations;

namespace HotelReservation.Web.Models;

public class LoginViewModel
{
    [Required(ErrorMessage = "L'email est obligatoire")]
    [EmailAddress(ErrorMessage = "Email invalide")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le mot de passe est obligatoire")]
    [DataType(DataType.Password)]
    public string MotDePasse { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}

public class RegisterViewModel
{
    [Required(ErrorMessage = "Le nom est obligatoire")]
    public string Nom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le prénom est obligatoire")]
    public string Prenom { get; set; } = string.Empty;

    [Required(ErrorMessage = "L'email est obligatoire")]
    [EmailAddress(ErrorMessage = "Email invalide")]
    public string Email { get; set; } = string.Empty;

    public string? Telephone { get; set; }

    [Required(ErrorMessage = "Le mot de passe est obligatoire")]
    [MinLength(6, ErrorMessage = "6 caractères minimum")]
    [DataType(DataType.Password)]
    public string MotDePasse { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Compare("MotDePasse", ErrorMessage = "Les mots de passe ne correspondent pas")]
    public string Confirmation { get; set; } = string.Empty;
}

public class ProfilViewModel
{
    [Required]
    public string Nom { get; set; } = string.Empty;

    [Required]
    public string Prenom { get; set; } = string.Empty;

    public string? Telephone { get; set; }
    public string? Adresse { get; set; }
    public string? Cin { get; set; }
    public string Email { get; set; } = string.Empty;
}

public class RechercheChambreViewModel
{
    public DateTime DateArrivee { get; set; } = DateTime.Today.AddDays(1);
    public DateTime DateDepart { get; set; } = DateTime.Today.AddDays(3);
    public int NombrePersonnes { get; set; } = 2;
}

public class ReservationViewModel
{
    public int ChambreId { get; set; }
    public DateTime DateArrivee { get; set; } = DateTime.Today.AddDays(1);
    public DateTime DateDepart { get; set; } = DateTime.Today.AddDays(3);
    public int NombrePersonnes { get; set; } = 1;
    public string ModePaiement { get; set; } = "Carte";
}
