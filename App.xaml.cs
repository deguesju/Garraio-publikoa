using System.Windows;

namespace Ariketa1
{
    public partial class App : Application
    {
        public App()
        {
            DispatcherUnhandledException += (s, e) =>
            {
                MessageBox.Show($"Akatsa: {e.Exception.Message}\n\n{e.Exception.StackTrace}", 
                    "Akatsa Programan", MessageBoxButton.OK, MessageBoxImage.Error);
                e.Handled = true;
            };
        }
    }
}