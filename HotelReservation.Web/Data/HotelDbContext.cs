using HotelReservation.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Web.Data;

public class HotelDbContext : DbContext
{
    public HotelDbContext(DbContextOptions<HotelDbContext> options) : base(options)
    {
    }

    public DbSet<Utilisateur> Utilisateurs => Set<Utilisateur>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<TypeChambre> TypesChambres => Set<TypeChambre>();
    public DbSet<Chambre> Chambres => Set<Chambre>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<Paiement> Paiements => Set<Paiement>();
    public DbSet<Alerte> Alertes => Set<Alerte>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Utilisateur>().HasIndex(u => u.Email).IsUnique();
        modelBuilder.Entity<Client>()
            .HasOne(c => c.Utilisateur)
            .WithOne(u => u.Client)
            .HasForeignKey<Client>(c => c.UtilisateurId)
            .OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Reservation>()
            .HasOne(r => r.Client)
            .WithMany(c => c.Reservations)
            .HasForeignKey(r => r.ClientId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Reservation>()
            .HasOne(r => r.Chambre)
            .WithMany(c => c.Reservations)
            .HasForeignKey(r => r.ChambreId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Paiement>()
            .HasOne(p => p.Reservation)
            .WithMany(r => r.Paiements)
            .HasForeignKey(p => p.ReservationId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<TypeChambre>().Property(t => t.PrixParNuit).HasColumnType("decimal(10,2)");
        modelBuilder.Entity<Reservation>().Property(r => r.MontantTotal).HasColumnType("decimal(10,2)");
        modelBuilder.Entity<Paiement>().Property(p => p.Montant).HasColumnType("decimal(10,2)");
    }
}
