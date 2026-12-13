namespace HotelReservation.Web.Models;

public class Alerte
{
    public int Id { get; set; }
    public string Titre { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Type { get; set; } = "Info";
    public DateTime DateCreation { get; set; } = DateTime.Now;
    public bool Lue { get; set; }
}
