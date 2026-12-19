# YMH219-Chatbot

Ollama üzerinden yerel bir büyük dil modeliyle sohbet etmeyi sağlayan C# Windows Forms uygulaması. Kullanıcı mesajını gönderir, modelin yanıtını aynı pencerede görür ve konuşmaya önceki mesajların bağlamıyla devam eder.

## Kullanılan teknolojiler

- C#, .NET 8 ve Windows Forms
- HTTP POST istekleri için `HttpClient`, JSON gövde ve yanıt için `System.Net.Http.Json` ve `System.Text.Json`
- Asenkron işlemler için `async/await`
- Konuşma geçmişi için `List<SohbetMesaji>`
- Yerel LLM servisi için [Ollama](https://docs.ollama.com/quickstart), varsayılan model `qwen2.5:1.5b`

Ek NuGet paketi ve API anahtarı gerekmez.

## Kurulum ve çalıştırma

1. Windows'ta Visual Studio 2022 (17.8 veya üzeri) ve **.NET masaüstü geliştirme** iş yükünü kurun. .NET 8 SDK bileşenini seçin.
2. [Ollama'yı](https://ollama.com/download) kurup açın.
3. PowerShell ya da Komut İstemi'nde modeli indirin.

   ~~~powershell
   ollama pull qwen2.5:1.5b
   ~~~

4. Depoyu klonlayıp `YMH219-Chatbot.sln` dosyasını açın. YMH219-Chatbot projesini başlangıç projesi olarak seçip F5 ile çalıştırın.

   ~~~powershell
   git clone https://github.com/umitcancinar/YMH219-Chatbot.git
   cd YMH219-Chatbot
   dotnet run --project YMH219-Chatbot.csproj
   ~~~

5. Model alanında indirdiğiniz modeli seçin veya adını yazın. Örneğin “Adım Deniz. C# nedir?” mesajını gönderin. Ardından “Adım neydi?” diyerek önceki mesajın bağlamını kullanmasını deneyin.

Ollama arka planda çalışır ve varsayılan HTTP adresi `http://localhost:11434` olur. Gerekirse `ollama serve` ile sunucuyu başlatın.

## Temel özellikler

- Mesaj gönderme ve model yanıtını görüntüleme
- Tüm başarılı konuşma turlarını saklayıp sonraki istekte modele birlikte gönderme
- Yerel model seçme veya kurulu model adını yazma
- Ders asistanı sistem talimatı
- Yeni sohbet düğmesiyle geçmişi temizleme
- Yanıt beklenirken arayüzün açık kalması ve ikinci isteğin engellenmesi
- Boş mesaj, bağlantı kesintisi, model bulunamaması, HTTP hatası, boş yanıt, zaman aşımı ve bozuk JSON için geri bildirim
- Başarısız işlemden sonra mesajı yeniden gönderme

## Ekran görüntüleri

Görüntüler GitHub Actions Windows doğrulamasında çalışan uygulamadan alınmıştır. Başarılı sohbet ve bağlantı kesintisi, HTTP katmanında kontrollü örnek yanıtlarla oluşturulmuştur.

**İki turlu sohbet ve konuşma bağlamı**

![Önceki mesajı hatırlayan asistan ve konuşma geçmişi](docs/screenshots/01-sohbet.png)

**Bağlantı hatası**

![Ollama bağlantı hatasında geçmiş ve girilen mesajın korunması](docs/screenshots/02-baglanti-hatasi.png)

## Kodun yapısı

| Dosya | Görevi |
|---|---|
| `Program.cs` | Ortak HttpClient oluşturur ve formu başlatır. |
| `SohbetMesaji.cs` | Mesajın rolünü ve içeriğini temsil eder. |
| `ChatServisi.cs` | Geçmişi kapsüller, Ollama isteğini oluşturur, yanıtı çözümler ve hata yönetir. |
| `MainForm.cs` | Kullanıcı arayüzünü ve asenkron gönderme işlemlerini yönetir. |

Ollama'nın [sohbet API'sine](https://docs.ollama.com/api/chat) model adı, sistem talimatı ve sıralı konuşma mesajları gönderilir. Başarılı yanıttan sonra kullanıcı mesajı ve asistan yanıtı birlikte geçmişe eklenir. Böylece aynı konuşma bağlamı korunur ve başarısız bir istekte geçmiş bozulmaz.

## Doğrulama

GitHub Actions Windows üzerinde projeyi derler ve kullanıcı arayüzü ile servis mantığını kontrollü HTTP yanıtları kullanarak çalıştırır. Windows üzerinde aynı doğrulama aşağıdaki komutla çalıştırılabilir. Gerçek modelle sohbet etmek için Ollama'nın çalışması ve seçilen modelin indirilmesi gerekir.

~~~powershell
dotnet run --project tests/YMH219.Chatbot.Smoke -c Release -- TestResults
~~~

## Bilinen sınırlamalar

- Windows Forms arayüzü Windows gerektirir. Model ayrıca Ollama ile indirilmelidir.
- Konuşma geçmişi bellek içinde tutulur. Pencere kapandığında silinir.
- Modelin kalitesi ve yanıt süresi seçilen modele, donanıma ve konuşma uzunluğuna bağlıdır. Model yanıtları hatalı olabilir.
- Çok uzun sohbetlerde modelin bağlam sınırına ulaşılabilir. Yeni sohbet ile geçmiş sıfırlanabilir.

## Öğrenci

Ümitcan Çınar · 250541009
