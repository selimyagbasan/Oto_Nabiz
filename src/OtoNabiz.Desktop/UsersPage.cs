using OtoNabiz.Contracts;

namespace OtoNabiz.Desktop;

/// <summary>Personel hesapları (yalnızca yönetici). Hesaplar silinmez, pasife alınır.</summary>
public sealed class UsersPage : ListPage<UserDto>
{
    private readonly IApiClient api;

    public UsersPage(IApiClient api) : base("Personel hesapları")
    {
        this.api = api;
        Action("Yeni hesap", Icons.Add, Create);
        Action("Aktif / pasif", Icons.Lock, ToggleActive);
    }

    protected override Task<List<UserDto>> LoadRows() => api.Get<List<UserDto>>("users");

    private async Task Create()
    {
        using var dialog = new EditDialog("Personel oluştur");
        dialog.TextField("name", "Kullanıcı adı", required: true)
            .TextField("password", "Parola (en az 10 karakter)", secret: true, required: true)
            .Select("role", "Yetki", [new(1, "Personel"), new(2, "Yönetici")], 1);
        dialog.OnSave = () => api.Send<UserDto>(HttpMethod.Post, "api/users",
            new UserInput(dialog.S("name"), dialog.S("password"), dialog.I("role") == 2 ? "Admin" : "Staff"));
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        Ui.Notify("Personel hesabı oluşturuldu.");
        await Reload();
    }

    private async Task ToggleActive()
    {
        var user = Selected();
        if (!Ui.Confirm($"{user.UserName} hesabı {(user.Active ? "pasife" : "aktife")} alınsın mı?")) return;
        await api.Send<object>(HttpMethod.Put, $"api/users/{user.Id}/state", new UserStateInput(!user.Active));
        Ui.Notify("Hesap durumu güncellendi.");
        await Reload();
    }
}
