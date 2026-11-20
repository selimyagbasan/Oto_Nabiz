namespace OtoNabiz.Desktop;

/// <summary>OtoNabız masaüstü istemcisi — Selim Yağbasan (250541111).</summary>
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        AppAppearance.Configure();
        using var api = new ApiClient();
        using var login = new LoginForm(api);
        if (login.ShowDialog() == DialogResult.OK) Application.Run(new MainForm(api));
    }
}
