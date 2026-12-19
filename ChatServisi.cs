using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ymh219.Chatbot;

// Konuşma geçmişi ve Ollama ile iletişim formdan bağımsız tutulur.
internal sealed class ChatServisi
{
    private readonly HttpClient istemci;
    private readonly List<SohbetMesaji> gecmis = new();

    public const string VarsayilanModel = "qwen2.5:1.5b";
    private const string SistemTalimatı =
        "Yardımsever bir ders asistanısın. Kullanıcının dilinde açık ve anlaşılır yanıt ver.";

    public ChatServisi(HttpClient istemci)
    {
        this.istemci = istemci;
    }

    public IReadOnlyList<SohbetMesaji> Gecmis => gecmis.AsReadOnly();

    public void Temizle() => gecmis.Clear();

    public async Task<string> GonderAsync(string model, string metin, CancellationToken iptal)
    {
        if (string.IsNullOrWhiteSpace(metin))
            throw new ArgumentException("Lütfen bir mesaj yazın.");
        if (string.IsNullOrWhiteSpace(model))
            throw new ArgumentException("Lütfen bir model adı girin.");

        model = model.Trim();
        var yeniMesaj = new SohbetMesaji("user", metin.Trim());
        // Başarısız isteklerde koleksiyon değişmez, aynı mesaj güvenle yeniden gönderilebilir.
        var mesajlar = new List<SohbetMesaji> { new("system", SistemTalimatı) };
        mesajlar.AddRange(gecmis);
        mesajlar.Add(yeniMesaj);

        try
        {
            var istek = new OllamaIstegi(model, mesajlar, false);
            using var yanit = await istemci.PostAsJsonAsync("api/chat", istek, iptal);
            if (yanit.StatusCode == HttpStatusCode.NotFound)
            {
                throw new InvalidOperationException(
                    $"'{model}' modeli bulunamadı. Terminalde ollama pull {model} komutunu çalıştırın.");
            }
            if (!yanit.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(
                    $"Model servisi HTTP {(int)yanit.StatusCode} hatası verdi. Daha sonra tekrar deneyin.");
            }

            var sonuc = await yanit.Content.ReadFromJsonAsync<OllamaYaniti>(cancellationToken: iptal);
            var cevap = sonuc?.Mesaj?.Icerik?.Trim();
            if (string.IsNullOrWhiteSpace(cevap))
                throw new InvalidOperationException("Model boş bir yanıt döndürdü. Tekrar deneyin.");

            iptal.ThrowIfCancellationRequested();
            gecmis.Add(yeniMesaj);
            gecmis.Add(new SohbetMesaji("assistant", cevap));
            return cevap;
        }
        catch (HttpRequestException hata)
        {
            throw new InvalidOperationException(
                "Ollama servisine ulaşılamadı. Ollama'nın açık olduğunu kontrol edip tekrar deneyin.", hata);
        }
        catch (JsonException hata)
        {
            throw new InvalidOperationException("Model yanıtı okunamadı. Tekrar deneyin.", hata);
        }
        catch (OperationCanceledException hata) when (!iptal.IsCancellationRequested)
        {
            throw new InvalidOperationException("Yanıt zaman aşımına uğradı. Tekrar deneyin.", hata);
        }
    }

    private sealed record OllamaIstegi(
        [property: JsonPropertyName("model")] string Model,
        [property: JsonPropertyName("messages")] List<SohbetMesaji> Mesajlar,
        [property: JsonPropertyName("stream")] bool Akis);

    private sealed record OllamaYaniti(
        [property: JsonPropertyName("message")] SohbetMesaji? Mesaj);
}
