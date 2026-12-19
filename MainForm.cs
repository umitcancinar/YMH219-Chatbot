using System.Drawing;

namespace Ymh219.Chatbot;

internal sealed class MainForm : Form
{
    private static readonly Color ArkaPlan = Color.FromArgb(241, 245, 249);
    private static readonly Color Koyu = Color.FromArgb(28, 45, 65);
    private static readonly Color Mavi = Color.FromArgb(34, 94, 161);
    private static readonly Color HataRengi = Color.FromArgb(167, 38, 38);

    private readonly ChatServisi servis;
    private readonly CancellationTokenSource kapanis = new();
    private readonly TextBox sohbet = new()
    {
        Name = "Sohbet", Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
        Dock = DockStyle.Fill, BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle,
        Font = new Font("Segoe UI", 12), ForeColor = Koyu
    };
    private readonly TextBox girdi = new()
    {
        Name = "Mesaj", Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill,
        PlaceholderText = "Mesajınızı yazın...", Font = new Font("Segoe UI", 11)
    };
    private readonly ComboBox model = new()
    {
        Name = "Model", Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDown,
        Font = new Font("Segoe UI", 10)
    };
    private readonly Button gonder = new() { Name = "Gonder", Text = "Gönder", Dock = DockStyle.Fill };
    private readonly Button temizle = new() { Name = "Temizle", Text = "Yeni sohbet", Dock = DockStyle.Fill };
    private readonly Label durum = new()
    {
        Name = "Durum", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
        AutoEllipsis = true, Font = new Font("Segoe UI", 10)
    };

    public MainForm(ChatServisi servis)
    {
        this.servis = servis;
        Text = "YMH219 · Chatbot";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(850, 630);
        MinimumSize = new Size(660, 520);
        Font = new Font("Segoe UI", 10);
        BackColor = ArkaPlan;
        ForeColor = Koyu;
        AutoScaleMode = AutoScaleMode.Dpi;

        var yerlesim = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, Padding = new Padding(22, 14, 22, 12),
            ColumnCount = 1, RowCount = 5
        };
        yerlesim.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        yerlesim.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
        yerlesim.RowStyles.Add(new RowStyle(SizeType.Absolute, 47));
        yerlesim.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        yerlesim.RowStyles.Add(new RowStyle(SizeType.Absolute, 96));
        yerlesim.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        Controls.Add(yerlesim);

        var baslik = new Label
        {
            Text = "Sohbet asistanı", Dock = DockStyle.Top, Height = 39,
            Font = new Font("Segoe UI", 24, FontStyle.Bold), ForeColor = Koyu
        };
        var altBaslik = new Label
        {
            Text = "Ollama  •  Yerel dil modeli", Dock = DockStyle.Bottom, Height = 26,
            Font = new Font("Segoe UI", 11), ForeColor = Color.FromArgb(83, 99, 119)
        };
        var ust = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        ust.Controls.Add(altBaslik);
        ust.Controls.Add(baslik);
        yerlesim.Controls.Add(ust, 0, 0);

        var ayarlar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 12), ColumnCount = 4,
            RowCount = 1
        };
        ayarlar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 68));
        ayarlar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 235));
        ayarlar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        ayarlar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        ayarlar.Controls.Add(new Label
        {
            Text = "Model", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft
        }, 0, 0);
        model.Items.AddRange(new object[] { ChatServisi.VarsayilanModel, "qwen2.5:0.5b", "llama3.2:1b" });
        model.Text = ChatServisi.VarsayilanModel;
        model.Margin = new Padding(0, 2, 8, 0);
        ayarlar.Controls.Add(model, 1, 0);
        DugmeStili(temizle, Color.White, Koyu);
        ayarlar.Controls.Add(temizle, 3, 0);
        yerlesim.Controls.Add(ayarlar, 0, 1);

        sohbet.Margin = new Padding(0, 0, 0, 10);
        sohbet.AccessibleName = "Konuşma geçmişi";
        yerlesim.Controls.Add(sohbet, 0, 2);

        var mesajAlani = new TableLayoutPanel
        {
            ColumnCount = 2, RowCount = 2, Dock = DockStyle.Fill, Margin = Padding.Empty
        };
        mesajAlani.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        mesajAlani.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        mesajAlani.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        mesajAlani.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        girdi.Margin = new Padding(0, 0, 10, 0);
        girdi.AccessibleName = "Mesaj";
        DugmeStili(gonder, Mavi, Color.White);
        mesajAlani.Controls.Add(girdi, 0, 0);
        mesajAlani.Controls.Add(gonder, 1, 0);
        mesajAlani.Controls.Add(new Label
        {
            Text = "Enter ile gönder  •  Shift + Enter ile yeni satır",
            Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.FromArgb(83, 99, 119), Font = new Font("Segoe UI", 9)
        }, 0, 1);
        yerlesim.Controls.Add(mesajAlani, 0, 3);
        yerlesim.Controls.Add(durum, 0, 4);

        gonder.Click += async (_, _) => await MesajiGonderAsync();
        girdi.KeyDown += async (_, olay) =>
        {
            if (olay.KeyCode != Keys.Enter || olay.Shift)
                return;
            olay.SuppressKeyPress = true;
            await MesajiGonderAsync();
        };
        temizle.Click += (_, _) =>
        {
            servis.Temizle();
            GecmisiGoster();
            girdi.Clear();
            DurumYaz("Yeni sohbet başladı.");
            girdi.Focus();
        };
        GecmisiGoster();
        DurumYaz("Hazır. Modelin bilgisayarınızda çalıştığından emin olun.");
        Shown += (_, _) => girdi.Focus();
    }

    private static void DugmeStili(Button dugme, Color zemin, Color yazi)
    {
        dugme.Margin = Padding.Empty;
        dugme.BackColor = zemin;
        dugme.ForeColor = yazi;
        dugme.FlatStyle = FlatStyle.Flat;
        dugme.FlatAppearance.BorderColor = Color.FromArgb(177, 196, 216);
        dugme.Font = new Font("Segoe UI", 10, FontStyle.Bold);
        dugme.Cursor = Cursors.Hand;
    }

    private void DurumYaz(string metin, bool hata = false)
    {
        durum.Text = metin;
        durum.ForeColor = hata ? HataRengi : Color.FromArgb(54, 82, 107);
    }

    private void GecmisiGoster(SohbetMesaji? bekleyen = null)
    {
        var mesajlar = servis.Gecmis.ToList();
        if (bekleyen is not null)
            mesajlar.Add(bekleyen);

        sohbet.Text = mesajlar.Count == 0
            ? "Merhaba! Bir soru yazarak sohbete başlayabilirsiniz."
            : string.Join(Environment.NewLine + Environment.NewLine, mesajlar.Select(mesaj =>
                (mesaj.Rol == "user" ? "Siz" : "Asistan") + Environment.NewLine + mesaj.Icerik));
        sohbet.SelectionStart = sohbet.TextLength;
        sohbet.ScrollToCaret();
    }

    private void BeklemeDurumu(bool bekliyor)
    {
        girdi.ReadOnly = bekliyor;
        gonder.Enabled = !bekliyor;
        temizle.Enabled = !bekliyor;
        model.Enabled = !bekliyor;
        gonder.Text = bekliyor ? "Bekleniyor…" : "Gönder";
    }

    private async Task MesajiGonderAsync()
    {
        if (!gonder.Enabled)
            return;
        string metin = girdi.Text.Trim();
        string modelAdi = model.Text.Trim();
        if (metin.Length == 0 || modelAdi.Length == 0)
        {
            DurumYaz(metin.Length == 0 ? "Lütfen bir mesaj yazın." : "Lütfen bir model adı girin.", true);
            return;
        }

        BeklemeDurumu(true);
        GecmisiGoster(new SohbetMesaji("user", metin));
        DurumYaz("Model yanıtı bekleniyor…");
        try
        {
            await servis.GonderAsync(modelAdi, metin, kapanis.Token);
            if (IsDisposed || Disposing)
                return;
            girdi.Clear();
            GecmisiGoster();
            DurumYaz("Yanıt alındı.");
        }
        catch (InvalidOperationException hata)
        {
            if (!IsDisposed && !Disposing)
            {
                GecmisiGoster();
                DurumYaz(hata.Message, true);
            }
        }
        catch (OperationCanceledException) when (kapanis.IsCancellationRequested)
        {
            // Pencere kapatılırken bekleyen isteği iptal et.
        }
        finally
        {
            if (!IsDisposed && !Disposing)
            {
                BeklemeDurumu(false);
                girdi.Focus();
            }
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        kapanis.Cancel();
        base.OnFormClosed(e);
    }
}
