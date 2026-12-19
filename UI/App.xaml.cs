using System;
using System.Windows;

namespace EmojiFolderIcon.UI
{
    public partial class App : System.Windows.Application
    {
        public App()
        {
            this.DispatcherUnhandledException += App_DispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            var window = new MainWindow();
            if (e.Args.Length == 2 && e.Args[0] == "--folder")
                window.SelectStartupFolder(e.Args[1]);
            window.Show();
        }

        private void App_DispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
        {
            System.Windows.Forms.MessageBox.Show($"UI Error: {e.Exception.Message}\n\n{e.Exception.StackTrace}");
            e.Handled = false;
        }

        private void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            if (e.ExceptionObject is Exception ex)
            {
                System.Windows.Forms.MessageBox.Show($"App Error: {ex.Message}\n\n{ex.StackTrace}");
            }
        }
    }
}