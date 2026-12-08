using DevExpress.XtraEditors;
using OtoNabiz.Contracts;

namespace OtoNabiz.Desktop;

/// <summary>
/// Araç asistanı sekmesi: seçilen aracın kayıtları hakkında doğal dille soru sorulur. Yanıt sunucudaki
/// yapay zekâdan (Gemini) gelir; bağlantı yoksa sunucu kayıtlardan çevrimdışı özet üretir.
/// Ana penceredeki diğer ekranlar gibi menüden açılır, ayrı pencere değildir.
/// </summary>
public sealed class AssistantPage : GlassPage, IPage
{
    private const int HistoryToSend = 6;
    private const int MaxAnswerLength = 4000;
    private static readonly string[] SampleQuestions =
    [
        "Son bakımda ne yapıldı?",
        "Hangi parçalar değişti?",
        "Bakım zamanı gelen var mı?",
        "Toplam servis ücreti ne kadar?"
    ];

    private readonly IApiClient api;
    private readonly List<ChatMessage> history = [];
    private readonly MemoEdit transcript = new() { Dock = DockStyle.Fill };
    private readonly MemoEdit question = new() { Dock = DockStyle.Bottom, Height = 85 };
    private readonly LookUpEdit car = new() { Width = 320 };
    private readonly DateEdit from = new() { DateTime = DateTime.Today.AddYears(-1), Width = 140 };
    private readonly DateEdit to = new() { DateTime = DateTime.Today, Width = 140 };
    private readonly FlowLayoutPanel filters = Strip(DockStyle.Top, 50, new Padding(8, 8, 8, 4));
    private readonly FlowLayoutPanel buttons = Strip(DockStyle.Bottom, 52, new Padding(4, 8, 4, 4));

    public AssistantPage(IApiClient api)
    {
        this.api = api;
        transcript.Properties.ReadOnly = true;
        transcript.Properties.Appearance.Font = new Font("Segoe UI", 11);
        question.Properties.NullValuePrompt = "Sorunuzu yazın; Gönder'e basın ya da Ctrl+Enter kullanın…";
        question.KeyDown += OnQuestionKeyDown;

        ConfigureFilters();
        ConfigureButtons();
        Controls.Add(transcript);
        Controls.Add(question);
        Controls.Add(buttons);
        Controls.Add(CreateSamples());
        Controls.Add(filters);
        Controls.Add(Ui.Title(Caption));
        ResetConversation(Welcome);
    }

    private const string Welcome =
        "Araç seçin ve kayıtlar hakkında soru sorun. Yanıtlar seçili tarih aralığına dayanır; başka ekrana geçince sohbet silinir.";

    public string Caption => "Araç asistanı (AI)";

    /// <summary>Asistanın kullanabileceği aktif araçları sunucudan yükler.</summary>
    public async Task LoadAsync()
    {
        var cars = await api.Get<List<VehicleDto>>("vehicles");
        if (IsDisposed) return;
        var active = cars.Where(c => c.Active).ToList();
        car.Properties.DataSource = active.Select(v => new Choice(v.Id, $"{v.Plate} • {v.Brand} {v.Model}")).ToList();
        if (active.Count > 0) car.EditValue = active[0].Id;
        ResetConversation(Welcome); // İlk araç seçimi "yeni sohbet" mesajı yazmasın.
    }

    private static FlowLayoutPanel Strip(DockStyle dock, int height, Padding padding) => new()
    {
        Dock = dock,
        Height = height,
        Padding = padding,
        WrapContents = false,
        BackColor = Color.Transparent
    };

    private void ConfigureFilters()
    {
        car.Properties.ValueMember = nameof(Choice.Id);
        car.Properties.DisplayMember = nameof(Choice.Name);
        car.Properties.NullText = "Araç seçiniz";
        filters.Controls.Add(car);
        filters.Controls.Add(new LabelControl { Text = "Başlangıç", Padding = new Padding(8, 6, 4, 0) });
        filters.Controls.Add(from);
        filters.Controls.Add(new LabelControl { Text = "Bitiş", Padding = new Padding(8, 6, 4, 0) });
        filters.Controls.Add(to);
        void Reset() => ResetConversation("Yeni sohbet. Seçili araç ve tarih aralığı kullanılacak.");
        car.EditValueChanged += (_, _) => Reset();
        from.EditValueChanged += (_, _) => Reset();
        to.EditValueChanged += (_, _) => Reset();
    }

    private void ConfigureButtons()
    {
        buttons.Controls.Add(Ui.Button("Gönder", Icons.Send, () => Ask(question.Text)));
        buttons.Controls.Add(Ui.Button("Yeni sohbet", Icons.New, () =>
        {
            ResetConversation("Yeni sohbet başlatıldı.");
            return Task.CompletedTask;
        }));
    }

    /// <summary>Tek tıkla sorulabilecek örnek sorular.</summary>
    private FlowLayoutPanel CreateSamples()
    {
        var panel = Strip(DockStyle.Top, 48, new Padding(4, 2, 4, 2));
        foreach (var sample in SampleQuestions) panel.Controls.Add(Ui.Button(sample, null, () => Ask(sample)));
        return panel;
    }

    /// <summary>Ctrl+Enter soruyu gönderir; tek başına Enter yeni satır açar (uzun sorular için).</summary>
    private async void OnQuestionKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Enter || !e.Control) return;
        e.SuppressKeyPress = true;
        await Ui.Run(() => Ask(question.Text));
    }

    private void ResetConversation(string message)
    {
        history.Clear();
        transcript.Text = message + "\r\n";
    }

    private async Task Ask(string text)
    {
        if (car.EditValue == null) throw new InvalidOperationException("Önce bir araç seçin.");
        text = text.Trim();
        if (text.Length == 0) return;
        // Soru hemen görünür; yanıt gelene kadar altında bekleme satırı durur.
        var before = transcript.Text + $"\r\nSiz: {text}\r\n\r\n";
        ShowTranscript(before + Pending);
        SetBusy(true);
        var answered = false;
        try
        {
            var input = new ChatInput(from.DateTime, to.DateTime, text, history.TakeLast(HistoryToSend).ToList());
            var response = await api.Send<ChatResponse>(HttpMethod.Post, $"api/vehicles/{car.EditValue}/chat", input);
            if (IsDisposed) return;
            ShowTranscript(before + $"OtoNabız – {response.Source} ({response.From:dd.MM.yyyy} – {response.To:dd.MM.yyyy}, {response.RecordCount} kayıt):\r\n{response.Answer}\r\n");
            history.Add(new ChatMessage("user", text));
            history.Add(new ChatMessage("assistant", response.Answer.Length > MaxAnswerLength ? response.Answer[..MaxAnswerLength] : response.Answer));
            question.Text = "";
            answered = true;
        }
        finally
        {
            if (!IsDisposed)
            {
                // Hata olursa bekleme satırı kalmasın; soru kutusundaki metin yeniden denemek için durur.
                if (!answered) ShowTranscript(before + "(Yanıt alınamadı.)\r\n");
                SetBusy(false);
            }
        }
    }

    private const string Pending = "OtoNabız yanıt hazırlıyor…\r\n";

    private void ShowTranscript(string text)
    {
        transcript.Text = text;
        transcript.SelectionStart = transcript.Text.Length;
        transcript.ScrollToCaret();
    }

    private void SetBusy(bool busy)
    {
        filters.Enabled = question.Enabled = buttons.Enabled = !busy;
        UseWaitCursor = busy;
    }
}
