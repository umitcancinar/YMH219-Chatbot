namespace Ymh219.Chatbot;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        using var istemci = new HttpClient
        {
            BaseAddress = new Uri("http://localhost:11434/"),
            Timeout = TimeSpan.FromMinutes(3)
        };
        Application.Run(new MainForm(new ChatServisi(istemci)));
    }
}
