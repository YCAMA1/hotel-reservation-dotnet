using System.Windows;

namespace HotelReservation.Wpf;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void BtnConnexion_Click(object sender, RoutedEventArgs e)
    {
        var email = TxtEmail.Text.Trim().ToLower();
        if (email == "admin@hotel.ma" && TxtMotDePasse.Password == "Admin123!")
        {
            TxtErreur.Visibility = Visibility.Collapsed;
            EcranConnexion.Visibility = Visibility.Collapsed;
            EcranDashboard.Visibility = Visibility.Visible;
            TxtBienvenue.Text = "Connecté en tant que " + email + " - " + DateTime.Now.ToString("dd/MM/yyyy HH:mm");
        }
        else
        {
            TxtErreur.Text = "Email ou mot de passe incorrect.";
            TxtErreur.Visibility = Visibility.Visible;
        }
    }

    private void BtnDeconnexion_Click(object sender, RoutedEventArgs e)
    {
        TxtMotDePasse.Clear();
        EcranDashboard.Visibility = Visibility.Collapsed;
        EcranConnexion.Visibility = Visibility.Visible;
    }
}
