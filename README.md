# YMH219-ChatApp

C# ve Windows Forms ile hazırlanmış, TCP/IP üzerinden çalışan istemci-sunucu sohbet uygulaması. Sunucuyu başlatıp aynı bilgisayardan veya aynı yerel ağdaki başka bir bilgisayardan kullanıcı adıyla bağlanabilir, odadaki diğer kullanıcılarla mesajlaşabilirsiniz.

## Teknolojiler

- C# ve .NET 10 (`net10.0-windows`)
- Windows Forms
- `TcpListener` ve `TcpClient`
- Asenkron ağ okuma/yazma (`async` / `await`)
- UTF-8, satır tabanlı JSON ileti biçimi (`System.Text.Json`)
- Harici NuGet paketi kullanılmıyor

## Kurulum ve çalıştırma

Gereksinimler: Windows ve .NET 10 SDK veya Visual Studio'da .NET masaüstü geliştirme iş yükü.

```powershell
git clone https://github.com/ibrhm17/YMH219-ChatApp.git
cd YMH219-ChatApp
dotnet restore YMH219.ChatApp.csproj
dotnet run --project YMH219.ChatApp.csproj
```

Visual Studio'da `YMH219.ChatApp.csproj` dosyasını açıp **F5** tuşuna basarak da çalıştırabilirsiniz.

## Temel özellikler

- Sunucu için port seçme, başlatma ve durdurma
- İstemcinin kullanıcı adı, sunucu adresi ve port ile bağlanması
- Aynı odada birden fazla istemciye mesaj yayını
- Gönderen adı ve yerel saat damgasıyla mesaj listesi
- Sunucuda bağlı kullanıcıların listelenmesi
- Bağlanma, mesaj gönderme ve bağlantıyı kesme kontrolleri
- Port/adres hatalarında uygulamayı kapatmadan kullanıcıya açıklama gösterilmesi
- `Enter` tuşuyla mesaj gönderme

## Ekran görüntüleri

### Sunucu ve bağlı istemciler

![Sunucu ve istemci bağlantılarıyla sohbet ekranı](docs/screenshots/server-session.png)

### İstemci sohbet görünümü

![İstemcide zaman damgalı mesajların görünümü](docs/screenshots/client-session.png)

## Sınıf yapısı

| Sınıf | Sorumluluk |
|---|---|
| `ChatServer` | İstemci bağlantılarını kabul eder, bağlı kullanıcıları yönetir ve oda iletilerini yayınlar. |
| `ChatClient` | Sunucuya bağlanır, kullanıcı adı/mesaj iletir ve gelen iletileri asenkron okur. |
| `ChatPacket` | JSON satırı olarak taşınan katılma, sohbet ve bilgilendirme iletilerini tutar. |
| `MainForm` | Windows Forms arayüzünü, olayları, doğrulamayı ve kullanıcı geri bildirimini yönetir. |
| `ChatMessageRow` | Sohbet iletilerini gönderen, saat ve hizalamayla gösterir. |

## Bilinen sınırlamalar ve geliştirme notları

- Uygulama ders kapsamında aynı bilgisayarda veya aynı yerel ağda kullanım içindir; hesap doğrulaması ve ileti şifrelemesi içermez.
- İletiler sunucu ve istemciler çalışırken bellekte tutulur; kalıcı sohbet geçmişi kaydedilmez.
- İnternet üzerinden kullanım için port yönlendirme, güvenli aktarım ve kimlik doğrulama ayrıca tasarlanmalıdır.
- `bin/`, `obj/` ve `.vs/` klasörleri `.gitignore` ile depoya alınmaz.

## Öğrenci bilgileri

- **Ad Soyad:** İbrahim Yıldırım
- **Öğrenci numarası:** 250541040
