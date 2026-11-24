using OtoNabiz.Contracts;

namespace OtoNabiz.Desktop;

/// <summary>
/// Ekle / listele / düzenle / sil (CRUD) ekranlarının soyut temel sınıfı.
/// Ortak akış (silme onayı, sürüm kontrolü, yenileme, bildirim) burada bir kez yazılır;
/// her alt sınıf yalnızca kendi düzenleme formunu (<see cref="Edit"/>) tanımlar.
/// </summary>
public abstract class CrudPage<T> : ListPage<T> where T : class, IVersionedDto
{
    protected CrudPage(IApiClient api, string caption, string resource) : base(caption)
    {
        Api = api;
        Resource = resource;
    }

    protected IApiClient Api { get; }

    /// <summary>Sunucudaki kaynak yolu, ör. "customers".</summary>
    protected string Resource { get; }

    protected override Task<List<T>> LoadRows() => Api.Get<List<T>>(Resource);

    /// <summary>Yeni kayıt (item == null) veya mevcut kayıt için düzenleme formunu açar; kaydedildiyse true döner.</summary>
    protected abstract Task<bool> Edit(T? item);

    protected virtual string DeleteQuestion(T item) => "Seçili kayıt silinsin mi?";

    protected void AddCrudActions(string newText, bool canDelete = true)
    {
        Action(newText, Icons.Add, () => EditAndReload(null));
        Action("Düzenle", Icons.Edit, () => EditAndReload(Selected()));
        if (canDelete) Action("Sil", Icons.Delete, DeleteSelected);
        OnRowDoubleClick(() => EditAndReload(Selected()));
    }

    protected async Task EditAndReload(T? item)
    {
        if (!await Edit(item)) return;
        Ui.Notify(item == null ? "Kayıt eklendi." : "Kayıt güncellendi.");
        await Reload();
    }

    private async Task DeleteSelected()
    {
        var item = Selected();
        if (!Ui.Confirm(DeleteQuestion(item))) return;
        await Api.Delete($"{Resource}/{item.Id}", item.Version);
        Ui.Notify("Kayıt silindi.");
        await Reload();
    }
}
