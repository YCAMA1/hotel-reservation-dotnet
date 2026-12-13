using System.Globalization;
using System.Text;
using HotelReservation.Web.Models;

namespace HotelReservation.Web.Services;

public class PdfService
{
    private readonly QrCodeService _qr;

    public PdfService(QrCodeService qr)
    {
        _qr = qr;
    }

    public byte[] GenererBonReservation(Reservation reservation)
    {
        var client = reservation.Client;
        var chambre = reservation.Chambre;
        var type = chambre?.TypeChambre;
        var nuits = Math.Max(1, (reservation.DateDepart.Date - reservation.DateArrivee.Date).Days);
        var contenuQr = $"HOTEL RESERVATION {reservation.CodeConfirmation} Client:{client?.Nom} {client?.Prenom} Chambre:{chambre?.Numero} Arrivee:{reservation.DateArrivee:yyyy-MM-dd} Depart:{reservation.DateDepart:yyyy-MM-dd} Montant:{reservation.MontantTotal:0.00} MAD";
        var matrice = _qr.GenererMatrice(contenuQr);

        var lignes = new List<string>
        {
            "HOTEL ATLAS - BON DE RESERVATION",
            "",
            "Code de confirmation : " + reservation.CodeConfirmation,
            "Client : " + (client?.Prenom ?? "") + " " + (client?.Nom ?? ""),
            "Email : " + (client?.Email ?? ""),
            "Telephone : " + (client?.Telephone ?? "-"),
            "Chambre : " + (chambre?.Numero ?? "-") + " - " + (type?.Nom ?? ""),
            "Arrivee : " + reservation.DateArrivee.ToString("dd/MM/yyyy"),
            "Depart : " + reservation.DateDepart.ToString("dd/MM/yyyy"),
            "Nombre de nuits : " + nuits,
            "Nombre de personnes : " + reservation.NombrePersonnes,
            "Montant total : " + reservation.MontantTotal.ToString("0.00", CultureInfo.InvariantCulture) + " MAD",
            "Statut : " + reservation.Statut,
            "",
            "Presentez ce bon et le QR code a la reception."
        };

        var flux = new StringBuilder();
        flux.Append("0.05 0.13 0.28 rg 0 742 595 100 re f\n");
        flux.Append("0.83 0.66 0.25 rg 0 736 595 6 re f\n");
        flux.Append("1 1 1 rg BT /F1 20 Tf 50 782 Td (HOTEL ATLAS) Tj ET\n");
        flux.Append("1 1 1 rg BT /F1 11 Tf 50 762 Td (Reservation en ligne - Groupe 9 IIR) Tj ET\n");
        var y = 700;
        foreach (var ligne in lignes)
        {
            var taille = ligne.StartsWith("HOTEL ATLAS") ? 15 : 12;
            flux.Append($"0.1 0.1 0.1 rg BT /F1 {taille} Tf 50 {y} Td ({Echapper(ligne)}) Tj ET\n");
            y -= 24;
        }

        var tailleQr = matrice.GetLength(0);
        var cellule = 140.0 / tailleQr;
        var origineX = 400.0;
        var origineY = 120.0;
        flux.Append("1 1 1 rg 392 112 156 156 re f\n");
        flux.Append("0 0 0 rg\n");
        for (var ligneQr = 0; ligneQr < tailleQr; ligneQr++)
        {
            for (var colonne = 0; colonne < tailleQr; colonne++)
            {
                if (!matrice[ligneQr, colonne]) continue;
                var x = origineX + colonne * cellule;
                var yy = origineY + (tailleQr - 1 - ligneQr) * cellule;
                flux.Append(FormattableString.Invariant($"{x:0.00} {yy:0.00} {cellule + 0.4:0.00} {cellule + 0.4:0.00} re f\n"));
            }
        }
        flux.Append("0.1 0.1 0.1 rg BT /F1 10 Tf 400 95 Td (Scannez pour verifier) Tj ET\n");

        var contenu = flux.ToString();
        var objets = new List<string>
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>",
            "<< /Length " + Encoding.ASCII.GetByteCount(contenu) + " >>\nstream\n" + contenu + "endstream"
        };

        using var memoire = new MemoryStream();
        void Ecrire(string texte)
        {
            var octets = Encoding.ASCII.GetBytes(texte);
            memoire.Write(octets, 0, octets.Length);
        }

        Ecrire("%PDF-1.4\n");
        var positions = new List<long>();
        for (var i = 0; i < objets.Count; i++)
        {
            positions.Add(memoire.Position);
            Ecrire($"{i + 1} 0 obj\n{objets[i]}\nendobj\n");
        }
        var debutXref = memoire.Position;
        Ecrire($"xref\n0 {objets.Count + 1}\n");
        Ecrire("0000000000 65535 f \n");
        foreach (var position in positions)
        {
            Ecrire(position.ToString("D10") + " 00000 n \n");
        }
        Ecrire($"trailer\n<< /Size {objets.Count + 1} /Root 1 0 R >>\nstartxref\n{debutXref}\n%%EOF");
        return memoire.ToArray();
    }

    private static string Echapper(string texte)
    {
        var propre = texte
            .Replace("é", "e").Replace("è", "e").Replace("ê", "e")
            .Replace("à", "a").Replace("â", "a").Replace("î", "i")
            .Replace("ô", "o").Replace("û", "u").Replace("ç", "c")
            .Replace("É", "E").Replace("À", "A");
        return propre.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
    }
}
