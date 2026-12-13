using System.Security.Cryptography;
using System.Text;

namespace HotelReservation.Web.Helpers;

public static class PasswordHelper
{
    public static string Hash(string motDePasse)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Calculer(motDePasse, salt);
        return Convert.ToBase64String(salt) + ":" + Convert.ToBase64String(hash);
    }

    public static bool Verifier(string motDePasse, string hashStocke)
    {
        var parties = hashStocke.Split(':');
        if (parties.Length != 2) return false;
        try
        {
            var salt = Convert.FromBase64String(parties[0]);
            var attendu = Convert.FromBase64String(parties[1]);
            var calcule = Calculer(motDePasse, salt);
            return CryptographicOperations.FixedTimeEquals(calcule, attendu);
        }
        catch
        {
            return false;
        }
    }

    private static byte[] Calculer(string motDePasse, byte[] salt)
    {
        using var sha = SHA256.Create();
        var donnees = salt.Concat(Encoding.UTF8.GetBytes(motDePasse)).ToArray();
        return sha.ComputeHash(donnees);
    }
}
