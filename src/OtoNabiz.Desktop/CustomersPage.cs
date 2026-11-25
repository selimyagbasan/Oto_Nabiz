using OtoNabiz.Contracts;

namespace OtoNabiz.Desktop;

public sealed class CustomersPage : CrudPage<CustomerDto>
{
    public CustomersPage(IApiClient api) : base(api, "Müşteriler", "customers")
    {
        AddCrudActions("Yeni müşteri");
        AddExportActions();
    }

    protected override string DeleteQuestion(CustomerDto item) => $"{item.Name} silinsin mi?";

    protected override Task<bool> Edit(CustomerDto? x)
    {
        using var dialog = new EditDialog(x == null ? "Yeni müşteri" : "Müşteri düzenle");
        dialog.TextField("name", "Ad soyad", x?.Name ?? "", required: true)
            .TextField("phone", "Telefon", x?.Phone ?? "", required: true)
            .TextField("notes", "Notlar", x?.Notes ?? "", multiline: true)
            .Check("active", "Aktif", x?.Active ?? true);
        dialog.OnSave = () => Api.Save(
            x == null ? Resource : $"{Resource}/{x.Id}",
            new CustomerInput(dialog.S("name"), dialog.S("phone"), dialog.S("notes"), dialog.B("active"), x?.Version ?? Guid.Empty),
            update: x != null);
        return Task.FromResult(dialog.ShowDialog(this) == DialogResult.OK);
    }
}
