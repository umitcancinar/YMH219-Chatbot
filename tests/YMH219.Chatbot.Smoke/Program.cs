using System.Drawing.Imaging;
using System.Net;
using System.Text;
using System.Text.Json;
using Ymh219.Chatbot;

namespace Ymh219.Chatbot.Smoke;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        using var sunucu = new DenemeSunucusu();
        using var istemci = new HttpClient(sunucu)
        {
            BaseAddress = new Uri("http://localhost:11434/"),
            Timeout = TimeSpan.FromSeconds(10)
        };
        var servis = new ChatServisi(istemci);
        using var form = new MainForm(servis);
        int cikis = 1;

        form.Shown += async (_, _) =>
        {
            try
            {
                await FormuDeneAsync(form, servis, sunucu, args.FirstOrDefault() ?? "TestResults");
                cikis = 0;
            }
            catch (Exception hata)
            {
                Console.Error.WriteLine(hata);
            }
            finally
            {
                form.Close();
            }
        };
        Application.Run(form);
        return cikis;
    }

    private static async Task FormuDeneAsync(MainForm form, ChatServisi servis, DenemeSunucusu sunucu, string dizin)
    {
        var girdi = Kontrol<TextBox>(form, "Mesaj");
        var sohbet = Kontrol<TextBox>(form, "Sohbet");
        var durum = Kontrol<Label>(form, "Durum");
        var model = Kontrol<ComboBox>(form, "Model");
        var gonder = Kontrol<Button>(form, "Gonder");
        var temizle = Kontrol<Button>(form, "Temizle");

        gonder.PerformClick();
        Dogrula(durum.Text.Contains("mesaj yazın") && sunucu.Istekler.Count == 0, "Boş mesaj kontrolü");

        girdi.Text = "Adım Deniz. Nesne tabanlı programlamada kapsülleme nedir?";
        var bekleyen = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        sunucu.Yanit = () => bekleyen.Task;
        gonder.PerformClick();
        await Task.Yield();
        Dogrula(!gonder.Enabled && girdi.ReadOnly && !temizle.Enabled && durum.Text.Contains("bekleniyor"),
            "Arayüz asenkron yanıt beklerken etkin kalıyor");
        using (var belge = JsonDocument.Parse(sunucu.Istekler.Single()))
        {
            var kok = belge.RootElement;
            Dogrula(kok.GetProperty("model").GetString() == ChatServisi.VarsayilanModel
                    && !kok.GetProperty("stream").GetBoolean()
                    && kok.GetProperty("messages").GetArrayLength() == 2
                    && kok.GetProperty("messages")[0].GetProperty("role").GetString() == "system",
                "Ollama POST ve JSON isteği");
        }
        const string ilkYanit = "Kapsülleme, bir nesnenin verilerini ve davranışlarını tek bir sınıfta toplar. Deniz, örneğin private bir alanı yalnızca sınıfın metotları değiştirebilir.";
        bekleyen.SetResult(Yanit(ilkYanit));
        await BekleAsync(gonder);
        Dogrula(sohbet.Text.Contains(ilkYanit) && servis.Gecmis.Count == 2 && girdi.TextLength == 0,
            "Yanıt arayüzde ve iki mesaj geçmişte");

        girdi.Text = "Peki adım neydi?";
        const string ikinciYanit = "Adın Deniz. Önceki mesajında kendini tanıtmıştın.";
        sunucu.Yanit = () => Task.FromResult(Yanit(ikinciYanit));
        gonder.PerformClick();
        await BekleAsync(gonder);
        using (var belge = JsonDocument.Parse(sunucu.Istekler[1]))
        {
            var mesajlar = belge.RootElement.GetProperty("messages");
            Dogrula(mesajlar.GetArrayLength() == 4
                    && mesajlar[1].GetProperty("content").GetString()!.Contains("Deniz")
                    && mesajlar[2].GetProperty("role").GetString() == "assistant"
                    && mesajlar[2].GetProperty("content").GetString() == ilkYanit,
                "Sonraki istekte önceki kullanıcı ve asistan mesajları");
        }
        Dogrula(sohbet.Text.Contains(ilkYanit) && sohbet.Text.Contains(ikinciYanit) && servis.Gecmis.Count == 4,
            "İki turlu konuşma");
        Directory.CreateDirectory(dizin);
        GoruntuAl(form, Path.Combine(dizin, "01-sohbet.png"));

        model.Text = "qwen2.5:0.5b";
        girdi.Text = "Bir örnek verir misin?";
        sunucu.Yanit = () => Task.FromException<HttpResponseMessage>(new HttpRequestException("Bağlantı kesildi"));
        gonder.PerformClick();
        await BekleAsync(gonder);
        Dogrula(form.Visible && gonder.Enabled && !girdi.ReadOnly && girdi.Text.Contains("örnek")
                && servis.Gecmis.Count == 4 && durum.Text.Contains("Ollama servisine ulaşılamadı"),
            "Ağ hatası, geçmiş ve mesaj korunuyor");
        using (var belge = JsonDocument.Parse(sunucu.Istekler[2]))
            Dogrula(belge.RootElement.GetProperty("model").GetString() == "qwen2.5:0.5b", "Model seçimi");
        GoruntuAl(form, Path.Combine(dizin, "02-baglanti-hatasi.png"));

        sunucu.Yanit = () => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        gonder.PerformClick();
        await BekleAsync(gonder);
        Dogrula(durum.Text.Contains("ollama pull") && servis.Gecmis.Count == 4, "Kurulu olmayan model");

        sunucu.Yanit = () => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("bozuk-json", Encoding.UTF8, "application/json")
        });
        gonder.PerformClick();
        await BekleAsync(gonder);
        Dogrula(durum.Text.Contains("yanıtı okunamadı") && servis.Gecmis.Count == 4, "Geçersiz JSON");

        sunucu.Yanit = () => Task.FromResult(Yanit("   "));
        gonder.PerformClick();
        await BekleAsync(gonder);
        Dogrula(durum.Text.Contains("boş bir yanıt") && servis.Gecmis.Count == 4, "Boş model yanıtı");

        sunucu.Yanit = () => Task.FromResult(Yanit("Örneğin bir BankaHesabi sınıfı düşünelim."));
        gonder.PerformClick();
        await BekleAsync(gonder);
        Dogrula(servis.Gecmis.Count == 6, "Başarısız isteğin yinelenmesi");

        temizle.PerformClick();
        Dogrula(servis.Gecmis.Count == 0 && sohbet.Text.Contains("sohbete başlayabilirsiniz"), "Geçmişi temizleme");

        form.Size = form.MinimumSize;
        form.PerformLayout();
        Dogrula(form.ClientRectangle.Contains(form.RectangleToClient(gonder.RectangleToScreen(gonder.ClientRectangle))),
            "Minimum pencere boyutunda Gönder düğmesi görünür");
        Console.WriteLine("Windows Forms kontrolleri tamamlandı.");
    }

    private static async Task BekleAsync(Button dugme)
    {
        using var sure = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (!dugme.Enabled)
            await Task.Delay(20, sure.Token);
    }

    private static T Kontrol<T>(Form form, string ad) where T : Control =>
        (T)form.Controls.Find(ad, searchAllChildren: true).Single();

    private static void Dogrula(bool kosul, string mesaj)
    {
        if (!kosul)
            throw new InvalidOperationException(mesaj);
        Console.WriteLine($"Geçti — {mesaj}");
    }

    private static HttpResponseMessage Yanit(string metin) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(JsonSerializer.Serialize(new
        {
            message = new { role = "assistant", content = metin }
        }), Encoding.UTF8, "application/json")
    };

    private static void GoruntuAl(Form form, string yol)
    {
        form.Update();
        using var goruntu = new Bitmap(form.Width, form.Height);
        form.DrawToBitmap(goruntu, new Rectangle(Point.Empty, form.Size));
        goruntu.Save(yol, ImageFormat.Png);
    }

    private sealed class DenemeSunucusu : HttpMessageHandler
    {
        public List<string> Istekler { get; } = new();
        public Func<Task<HttpResponseMessage>>? Yanit { get; set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Dogrula(request.Method == HttpMethod.Post && request.RequestUri!.AbsolutePath == "/api/chat",
                "POST /api/chat");
            Istekler.Add(await request.Content!.ReadAsStringAsync(token));
            return await Yanit!().WaitAsync(token);
        }
    }
}
