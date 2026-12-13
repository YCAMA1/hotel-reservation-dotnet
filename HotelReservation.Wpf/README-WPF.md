# Back-office desktop WPF — Hôtel Atlas

## Situation honnête

Le cahier des charges demande un back-office desktop en WPF. Le back-office **livré et fonctionnel** de ce projet est la zone **Admin** sécurisée de l'application ASP.NET Core MVC (`HotelReservation.Web/Areas/Admin`), qui couvre toutes les fonctionnalités demandées : tableau de bord avec statistiques, CRUD utilisateurs/clients/types de chambres/chambres/réservations/paiements, alertes, export/import CSV, le tout protégé par le rôle Admin.

Ce dossier contient le squelette du projet WPF équivalent (connexion + tableau de bord) pour montrer l'architecture desktop prévue. Il n'est **pas inclus dans la solution web** car WPF ne compile que sous Windows (`net8.0-windows`), alors que l'application web doit rester compilable partout.

## Architecture prévue du desktop

- `HotelReservation.Wpf.csproj` : projet WPF .NET 8 (`UseWPF`), Windows uniquement
- `App.xaml` / `App.xaml.cs` : point d'entrée, fenêtre de démarrage
- `MainWindow.xaml` / `MainWindow.xaml.cs` : écran de connexion administrateur puis tableau de bord (statistiques + menu latéral reprenant les mêmes modules que la zone Admin web)
- Évolution prévue : une fenêtre par module (Utilisateurs, Clients, Chambres, Réservations, Paiements, Alertes, CSV), en MVVM léger (ViewModels + `INotifyPropertyChanged`), en réutilisant les mêmes entités et le même `HotelDbContext` EF Core SQLite que le web — soit par un projet partagé `HotelReservation.Core`, soit en pointant sur le même fichier `hotel.db`.

## Correspondance web / desktop

| Module | Zone Admin web (livrée) | Fenêtre WPF prévue |
|---|---|---|
| Tableau de bord | `DashboardController` | `MainWindow` (vue statistiques) |
| Utilisateurs | `UtilisateursController` | `UtilisateursWindow` |
| Clients | `ClientsController` | `ClientsWindow` |
| Types de chambres | `TypesChambresController` | `TypesChambresWindow` |
| Chambres | `ChambresController` | `ChambresWindow` |
| Réservations | `ReservationsController` | `ReservationsWindow` |
| Paiements | `PaiementsController` | `PaiementsWindow` |
| Alertes | `AlertesController` | `AlertesWindow` |
| Export / Import CSV | `DonneesController` | `DonneesWindow` |

## Compiler sous Windows

```bash
dotnet run --project HotelReservation.Wpf
```

Connexion de démonstration du squelette : `admin@hotel.ma` / `Admin123!` (vérification locale simplifiée dans le code-behind ; en version complète, vérification contre la table `Utilisateurs` avec le même hachage SHA256 + sel que le web).
