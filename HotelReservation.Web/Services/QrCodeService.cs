using QRCoder;

namespace HotelReservation.Web.Services;

public class QrCodeService
{
    public byte[] GenererPng(string contenu)
    {
        using var generateur = new QRCodeGenerator();
        using var donnees = generateur.CreateQrCode(contenu, QRCodeGenerator.ECCLevel.Q);
        var code = new PngByteQRCode(donnees);
        return code.GetGraphic(12);
    }

    public string GenererBase64(string contenu)
    {
        return Convert.ToBase64String(GenererPng(contenu));
    }

    public bool[,] GenererMatrice(string contenu)
    {
        using var generateur = new QRCodeGenerator();
        using var donnees = generateur.CreateQrCode(contenu, QRCodeGenerator.ECCLevel.Q);
        var modules = donnees.ModuleMatrix;
        var taille = modules.Count;
        var matrice = new bool[taille, taille];
        for (var y = 0; y < taille; y++)
        {
            for (var x = 0; x < taille; x++)
            {
                matrice[y, x] = modules[y][x];
            }
        }
        return matrice;
    }
}
