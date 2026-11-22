namespace OtoNabiz.Desktop;

/// <summary>Ana penceredeki menüden açılabilen her ekranın ortak sözleşmesi.</summary>
public interface IPage
{
    string Caption { get; }

    /// <summary>Ekran açıldığında verisini sunucudan yükler.</summary>
    Task LoadAsync();
}
