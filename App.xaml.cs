using System.IO;
using System.Windows;

namespace YukuePlayer;

public partial class App : System.Windows.Application
{
    public App()
    {
        DispatcherUnhandledException += (_, args) =>
        {
            File.WriteAllText("crash.log", $"Dispatcher: {args.Exception}");
            args.Handled = true;
        };

        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            File.WriteAllText("crash.log", $"Domain: {args.ExceptionObject}");
        };
    }
}
