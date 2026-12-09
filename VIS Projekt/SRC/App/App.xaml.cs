using System.Windows;
using ServisniEvidence.Connections;
using ServisniEvidence.Models;
using ServisniEvidence.Windows;

namespace ServisniEvidence
{
    public partial class App : Application
    {
        public static User? CurrentUser { get; set; }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            try
            {
                LoginWindow login = new LoginWindow(GlobalConnection.Config.Type);
                bool? result = login.ShowDialog();
                User? user = login.AuthenticatedUser;
                if (result != true || user == null)
                {
                    Shutdown();
                    return;
                }

                CurrentUser = user;
                MainWindow window = new MainWindow();
                MainWindow = window;
                ShutdownMode = ShutdownMode.OnMainWindowClose;
                window.Show();
            }
            catch (Exception exception)
            {
                string message = exception.Message;
                if (exception.InnerException != null)
                {
                    message = exception.InnerException.Message;
                }

                MessageBox.Show(message, "Spuštění aplikace", MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown(-1);
            }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            CurrentUser = null;
            base.OnExit(e);
        }
    }
}
