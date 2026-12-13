using HotelReservation.Web.Helpers;
using HotelReservation.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Web.Data;

public static class SeedData
{
    public static async Task InitialiserAsync(HotelDbContext db)
    {
        await db.Database.EnsureCreatedAsync();
        if (await db.Utilisateurs.AnyAsync()) return;

        var admin = new Utilisateur
        {
            Nom = "Admin",
            Prenom = "Hotel",
            Email = "admin@hotel.ma",
            MotDePasseHash = PasswordHelper.Hash("Admin123!"),
            Role = "Admin",
            Telephone = "0600000000",
            Actif = true
        };
        var demoUser = new Utilisateur
        {
            Nom = "El Anzi",
            Prenom = "Oussama",
            Email = "client@hotel.ma",
            MotDePasseHash = PasswordHelper.Hash("Client123!"),
            Role = "Client",
            Telephone = "0612345678",
            Actif = true
        };
        db.Utilisateurs.AddRange(admin, demoUser);
        await db.SaveChangesAsync();

        var demoClient = new Client
        {
            Nom = "El Anzi",
            Prenom = "Oussama",
            Email = "client@hotel.ma",
            Telephone = "0612345678",
            Adresse = "Casablanca",
            Cin = "BK123456",
            UtilisateurId = demoUser.Id
        };
        db.Clients.Add(demoClient);

        var types = new List<TypeChambre>
        {
            new() { Nom = "Chambre Simple", Description = "Chambre confortable pour une personne, ideale pour les voyages d'affaires.", Capacite = 1, PrixParNuit = 450, Equipements = "Wifi, TV, Climatisation, Bureau", ImageUrl = "/images/simple.jpg" },
            new() { Nom = "Chambre Double", Description = "Grand lit double, vue sur la ville et salle de bain moderne.", Capacite = 2, PrixParNuit = 750, Equipements = "Wifi, TV 43 pouces, Climatisation, Mini-bar, Coffre-fort", ImageUrl = "/images/double.jpg" },
            new() { Nom = "Suite Familiale", Description = "Deux espaces de vie pour toute la famille, salon et kitchenette.", Capacite = 4, PrixParNuit = 1400, Equipements = "Wifi, 2 TV, Salon, Kitchenette, Balcon", ImageUrl = "/images/familiale.jpg" },
            new() { Nom = "Suite Royale", Description = "Le luxe absolu : jacuzzi, terrasse privee et service personnalise.", Capacite = 3, PrixParNuit = 2800, Equipements = "Jacuzzi, Terrasse, Butler, Petit-dejeuner inclus", ImageUrl = "/images/royale.jpg" }
        };
        db.TypesChambres.AddRange(types);
        await db.SaveChangesAsync();

        var chambres = new List<Chambre>();
        var numero = 101;
        foreach (var type in types)
        {
            for (var i = 0; i < 3; i++)
            {
                chambres.Add(new Chambre
                {
                    Numero = numero.ToString(),
                    Etage = numero / 100,
                    TypeChambreId = type.Id,
                    Disponible = true,
                    Etat = "Libre"
                });
                numero++;
            }
            numero += 97;
        }
        db.Chambres.AddRange(chambres);
        await db.SaveChangesAsync();

        var reservation = new Reservation
        {
            ClientId = demoClient.Id,
            ChambreId = chambres[3].Id,
            DateArrivee = DateTime.Today.AddDays(2),
            DateDepart = DateTime.Today.AddDays(5),
            NombrePersonnes = 2,
            MontantTotal = types[1].PrixParNuit * 3,
            Statut = "Confirmee",
            CodeConfirmation = "HTL-DEMO01"
        };
        var reservationAttente1 = new Reservation
        {
            ClientId = demoClient.Id,
            ChambreId = chambres[0].Id,
            DateArrivee = DateTime.Today.AddDays(1),
            DateDepart = DateTime.Today.AddDays(3),
            NombrePersonnes = 1,
            MontantTotal = types[0].PrixParNuit * 2,
            Statut = "EnAttente",
            CodeConfirmation = "HTL-ATT001"
        };
        var reservationAttente2 = new Reservation
        {
            ClientId = demoClient.Id,
            ChambreId = chambres[7].Id,
            DateArrivee = DateTime.Today.AddDays(4),
            DateDepart = DateTime.Today.AddDays(7),
            NombrePersonnes = 3,
            MontantTotal = types[2].PrixParNuit * 3,
            Statut = "EnAttente",
            CodeConfirmation = "HTL-ATT002"
        };
        db.Reservations.AddRange(reservation, reservationAttente1, reservationAttente2);
        await db.SaveChangesAsync();

        db.Paiements.AddRange(
            new Paiement
            {
                ReservationId = reservation.Id,
                Montant = reservation.MontantTotal,
                ModePaiement = "Carte",
                Statut = "Paye"
            },
            new Paiement
            {
                ReservationId = reservationAttente1.Id,
                Montant = reservationAttente1.MontantTotal,
                ModePaiement = "Especes",
                Statut = "EnAttente"
            },
            new Paiement
            {
                ReservationId = reservationAttente2.Id,
                Montant = reservationAttente2.MontantTotal,
                ModePaiement = "Especes",
                Statut = "EnAttente"
            });
        db.Alertes.AddRange(
            new Alerte { Titre = "Bienvenue", Message = "Le systeme de reservation est pret a etre utilise.", Type = "Info" },
            new Alerte { Titre = "Nouvelle reservation", Message = "Reservation HTL-DEMO01 confirmee pour le client demo.", Type = "Reservation" },
            new Alerte { Titre = "Reservations en attente", Message = "Deux reservations en attente de confirmation : HTL-ATT001 et HTL-ATT002.", Type = "Reservation" }
        );
        await db.SaveChangesAsync();
    }
}
