using Avalonia;
using Avalonia.Animation;
using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using Zip.Common;
using Zip.Core;

namespace Zip;

sealed class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    //    [STAThread]
    //    public static void Main(string[] args) => BuildAvaloniaApp()
    //        .StartWithClassicDesktopLifetime(args);

    //    // Avalonia configuration, don't remove; also used by visual designer.
    //    public static AppBuilder BuildAvaloniaApp()
    //        => AppBuilder.Configure<App>()
    //            .UsePlatformDetect()
    //#if DEBUG
    //            .WithDeveloperTools()
    //#endif
    //            .WithInterFont()
    //            .LogToTrace();
    static void Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Console.InputEncoding = System.Text.Encoding.UTF8;
        SelfTests.Run();
    }
}
