# YMH219-ChatApp

Windows Forms ve C# ile geliştirilmiş, TCP/IP tabanlı **istemci-sunucu sohbet uygulaması**. Bir sunucu uygulaması ve birden fazla istemci uygulaması aynı bilgisayarda veya aynı yerel ağda mesajlaşabilir. Nesne Tabanlı Programlama (YMH219) dersi ek uygulama ödevi kapsamında hazırlanmıştır.

**Öğrenci:** Bilal Engin


## Kullanılan Teknolojiler

- C# / .NET 8 (Windows Forms)
- Visual Studio 2022
- `TcpListener` ve `TcpClient` (System.Net.Sockets)
- `StreamReader` / `StreamWriter` ile satır tabanlı metin iletişimi
- `async` / `await` ile asenkron ağ işlemleri
- Harici NuGet paketi kullanılmamıştır.

## Çözüm Yapısı

Depo tek bir çözüm (`YMH219-ChatApp.sln`) ve iki proje içerir:

| Proje | Açıklama |
|---|---|
| `ChatServer` | Bağlantıları kabul eden, mesajları tüm istemcilere dağıtan sunucu |
| `ChatClient` | Kullanıcı adıyla sunucuya bağlanan sohbet istemcisi |

### Sınıflar

| Dosya | Açıklama |
|---|---|
| `ChatServer/ClientConnection.cs` | Sunucudaki tek bir istemci bağlantısı (kullanıcı adı, adres, okuma/yazma) |
| `ChatServer/ChatHost.cs` | Dinleme, istemci kabulü, mesaj dağıtımı (broadcast) ve istemci listesi |
| `ChatServer/Form1.cs` | Sunucu arayüzü: başlat/durdur, bağlı istemci listesi, günlük |
| `ChatClient/ChatSession.cs` | İstemci tarafı bağlantı: bağlanma, gönderme, sürekli dinleme |
| `ChatClient/Form1.cs` | İstemci arayüzü: bağlantı bilgileri, mesaj alanı, gönderme |

Ağ iletişimi `ChatHost` ve `ChatSession` sınıflarında tutulmuştur; formlar yalnızca bu sınıfların olaylarını dinleyip arayüzü günceller.

## İletişim Protokolü

Basit, satır tabanlı bir metin protokolü kullanılır (UTF-8, her mesaj bir satır):

1. İstemci bağlanınca gönderdiği **ilk satır kullanıcı adıdır**.
2. Sonraki her satır bir sohbet mesajıdır.
3. Sunucu her mesajı `kullanıcıAdı: mesaj` biçiminde **bağlı tüm istemcilere** (gönderen dahil) iletir.
4. Katılma/ayrılma bildirimleri `* ...` ile başlayan sistem satırlarıdır.

## Kurulum ve Çalıştırma

1. Depoyu klonlayın:
   ```
   git clone https://github.com/KULLANICI_ADI/YMH219-ChatApp.git
   ```
2. `YMH219-ChatApp.sln` dosyasını Visual Studio 2022 ile açın.
3. Çözüme sağ tıklayıp **Başlangıç Projelerini Ayarla → Birden çok başlangıç projesi** seçin ve `ChatServer` ile `ChatClient`'ı **Başlat** yapın. Ardından **F5** ile çalıştırın.
4. **Sunucu** penceresinde portu (varsayılan `5000`) kontrol edip **Sunucuyu Başlat**'a basın.
5. **İstemci** penceresinde sunucu adresini (`127.0.0.1`), portu ve bir kullanıcı adı girip **Bağlan**'a basın.
6. İkinci bir istemci için `ChatClient` projesine sağ tıklayın → **Hata Ayıkla → Yeni Örnek Başlat**.

Farklı bilgisayarlar arasında kullanım için istemcide sunucunun yerel IP adresini (sunucu penceresinin üstünde yazar) girin ve sunucu bilgisayarında güvenlik duvarının seçilen porta izin verdiğinden emin olun.

## Temel Özellikler

**Sunucu**
- Seçilen portta dinleme, başlatma ve durdurma
- Bağlı istemcilerin kullanıcı adı, adres ve bağlanma zamanıyla listelenmesi
- Bağlantı, ayrılma ve mesajların zaman damgalı günlüğü
- Aynı kullanıcı adının ikinci kez kullanılmasının engellenmesi
- Port kullanımdaysa uygulamanın kapanmadan hata göstermesi

**İstemci**
- Sunucu adresi, port ve kullanıcı adıyla bağlanma
- Gönderilen ve alınan tüm mesajların zaman bilgisiyle gösterilmesi
- Bağlan / Mesaj Gönder / Bağlantıyı Kes işlevleri (Enter ile gönderme dahil)
- Bağlantı durumunun arayüzde gösterilmesi
- Sunucu kapalıysa, bağlantı koparsa veya zaman aşımında uygulamanın kapanmadan kullanıcıyı bilgilendirmesi
- Birden fazla istemcinin aynı sohbet odasında yazışabilmesi

## Ekran Görüntüleri

                   ![Sunucu ekranı]
<img width="355" height="318" alt="chatbot1" src="https://github.com/user-attachments/assets/f17a72b7-d25f-4ec9-af21-1a3e51819736" />


                   ![İstemci ekranı]
<img width="336" height="305" alt="chatbot2" src="https://github.com/user-attachments/assets/2e540031-b56f-4c36-82c7-17b7aa6d8900" />


## Bilinen Sınırlamalar / Geliştirme Notları

- Mesajlar şifrelenmez; yalnızca ders amaçlı, güvenilir yerel ağda kullanım için tasarlanmıştır.
- Tek bir ortak sohbet odası vardır; özel mesaj ve mesaj geçmişinin dosyaya kaydı yoktur.
- Mesajlar tek satırlıdır.
- Kullanıcı adı en fazla 20 karakterdir.
