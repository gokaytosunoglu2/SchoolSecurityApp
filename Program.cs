namespace SchoolSecurityApp;

internal static class Program
{
    public static SignalRService SignalRService { get; private set; }
    /// <summary>
    ///  The main entry point for the application.
    /// </summary>
    [STAThread]
    static void Main()
    {
        // To customize application configuration such as set high DPI settings or default font,
        // see https://aka.ms/applicationconfiguration.
        SignalRService = new SignalRService();
        
        ApplicationConfiguration.Initialize();
        Application.Run(new LoginForm());
    }    
}