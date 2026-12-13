# Hôtel Atlas — Application de réservation d'hôtel

Projet académique ASP.NET Core MVC — Groupe 9, 4ème année IIR (Ingénierie Informatique et Réseaux)

Équipe : Imane Aitseddik, Maria Elfanaoui, Imadeddin Jidani, Oussama El Anzi

## Présentation

Application web complète de réservation d'hôtel avec deux espaces séparés :

- **Front-office (clients)** : recherche de chambres par dates et capacité, inscription/connexion, réservation en ligne, mes réservations, annulation, bon de réservation PDF avec QR code.
- **Back-office (administration)** : tableau de bord avec statistiques (revenus, taux d'occupation, réservations du jour, alertes), gestion complète (CRUD) des utilisateurs, clients, types de chambres (avec upload d'image), chambres (avec bascule de disponibilité), réservations (confirmation/annulation avec email au client), paiements, alertes, export/import CSV.

Toutes les listes proposent recherche, filtres, tri et pagination.

## Technologies

- ASP.NET Core MVC (.NET 8)
- Entity Framework Core 8 + SQLite (base de données locale, aucun serveur à installer)
- Authentification par cookies avec rôles `Admin` / `Client`, mots de passe hachés en SHA256 avec sel
- QRCoder pour les QR codes de confirmation
- Génération du bon PDF en code C# pur (sans librairie externe), QR code dessiné dans le PDF
- Service email SMTP asynchrone (envoi en arrière-plan) ; si le SMTP n'est pas configuré, les emails sont écrits dans `Logs/emails.log`
- Journalisation dans un fichier `Logs/app.log`
- Bootstrap 5 (CDN), thème bleu nuit / doré

## Prérequis

- SDK .NET 8 : https://dotnet.microsoft.com/download/dotnet/8.0
- Un navigateur web moderne
- Optionnel : Visual Studio 2022 ou VS Code

## Lancer le projet

Depuis le dossier de la solution (`HotelReservation/`) :

```bash
dotnet restore
dotnet run --project HotelReservation.Web
```

Puis ouvrir l'adresse affichée dans la console, par exemple `http://localhost:5180`.

Aucune migration n'est nécessaire : au premier démarrage, la base SQLite `hotel.db` est créée automatiquement (`EnsureCreated`) et remplie avec les données de démonstration (types de chambres, 12 chambres, comptes de test, une réservation d'exemple).

Pour repartir de zéro, il suffit de supprimer le fichier `hotel.db` dans `HotelReservation.Web/` et de relancer.

## Comptes de démonstration

| Rôle | Email | Mot de passe |
|---|---|---|
| Administrateur | admin@hotel.ma | Admin123! |
| Client | client@hotel.ma | Client123! |

L'administrateur est redirigé vers le back-office (`/Admin`) après connexion.

## Fonctionnalités détaillées

### Front-office

- Page d'accueil avec recherche par date d'arrivée, date de départ et nombre de personnes
- Liste des chambres réellement disponibles sur la période (les réservations existantes sont prises en compte), recherche, tri par prix/capacité, pagination
- Inscription, connexion, déconnexion, profil modifiable
- Réservation avec contrôle des dates, de la capacité et des conflits de dates, calcul automatique du montant (prix par nuit × nombre de nuits), code de confirmation unique
- Email de confirmation envoyé en arrière-plan
- Page de détail avec QR code, téléchargement du bon PDF, annulation

### Back-office (zone Admin, réservée au rôle Admin)

- Tableau de bord : revenus totaux et du mois, taux d'occupation du jour, réservations et arrivées du jour, réservations en attente, alertes non lues, dernières réservations et alertes
- Utilisateurs : CRUD complet, rôles, activation/désactivation, réinitialisation du mot de passe
- Clients : CRUD, fiche détail avec historique des réservations
- Types de chambres : CRUD avec upload d'image vers `wwwroot/images`
- Chambres : CRUD, filtre par état/type, bouton bascule disponible/indisponible
- Réservations : filtres (statut, période), confirmation et annulation avec email au client, changement de statut, bon PDF
- Paiements : CRUD, total encaissé, filtres par statut et mode
- Alertes : générées automatiquement (nouvelle réservation, nouveau client, annulation), marquer lu/non lu, création manuelle
- Export CSV des clients et des réservations, import CSV de clients (les doublons d'email sont ignorés)

## Structure du projet

```text
HotelReservation/
├── HotelReservation.sln
├── HotelReservation.Web/
│   ├── Areas/Admin/          Back-office (contrôleurs + vues)
│   ├── Controllers/          Front-office : Home, Compte, Reservation
│   ├── Data/                 HotelDbContext + données initiales (SeedData)
│   ├── Helpers/              Hachage mot de passe, pagination
│   ├── Models/               Entités + ViewModels
│   ├── Services/             Email, QR code, PDF, journal fichier
│   ├── Views/                Vues Razor du front-office + layouts partagés
│   ├── wwwroot/              CSS et images uploadées
│   ├── appsettings.json      Chaîne de connexion + configuration SMTP
│   └── Program.cs            Démarrage, authentification, routage des zones
└── HotelReservation.Wpf/     Back-office desktop WPF (voir son README)
```

## Configuration email (optionnel)

Dans `HotelReservation.Web/appsettings.json`, section `Smtp` : renseigner `Host`, `Port`, `Username`, `Password` et `From` d'un serveur SMTP (par exemple Gmail avec un mot de passe d'application). Tant que `Host` est vide, les emails sont simplement journalisés dans `Logs/emails.log`, ce qui permet de démontrer la fonctionnalité sans serveur mail.

## À propos du back-office WPF

Le cahier des charges prévoit un back-office desktop WPF. Le back-office livré et fonctionnel est la zone **Admin** sécurisée de l'application web (mêmes fonctionnalités : tableau de bord, CRUD, statistiques, alertes, CSV), accessible depuis n'importe quel navigateur. Le dossier `HotelReservation.Wpf/` contient le squelette du projet desktop (fenêtre de connexion + tableau de bord) et un README qui explique l'architecture prévue et comment il se branche sur la même base de données. WPF ne compile que sous Windows, c'est pourquoi ce projet n'est pas inclus dans la solution web.

## Publier sur GitHub

```bash
git init
git add .
git commit -m "Application de reservation d'hotel - Groupe 9 IIR"
git branch -M main
git remote add origin https://github.com/VOTRE-COMPTE/hotel-reservation.git
git push -u origin main
```

Le fichier `.gitignore` exclut déjà `bin/`, `obj/`, la base `hotel.db` et les logs.
