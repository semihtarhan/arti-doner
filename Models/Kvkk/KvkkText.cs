namespace ArtiDoner.Models.Kvkk;

using ArtiDoner.Models;

/// <summary>KVKK aydınlatma metni ve sipariş onayı ile ilgili sabitler.</summary>
public static class KvkkText
{
    /// <summary>Metin değiştiğinde bu sürüm artırılmalı; onay kayıtları bu değerle saklanır.</summary>
    public const string Version = "2026-12-08-v1";

    // Dükkan bilgileri tek kaynaktan (ShopInfo) gelir; footer ile tutarlı kalır.
    public const string ControllerName = ShopInfo.Name;

    public const string ControllerAddress = ShopInfo.Address;

    public const string ControllerPhone = ShopInfo.PhoneDisplay;

    public const string ControllerEmail = ShopInfo.Email;

    public const int PersonalDataRetentionDays = 30;

    public const string Title = "Kişisel Verilerin Korunması Hakkında Aydınlatma Metni";

    public static readonly IReadOnlyList<KvkkSection> Sections =
    [
        new(
            "1. Veri Sorumlusu",
            [
                $"6698 sayılı Kişisel Verilerin Korunması Kanunu (\"KVKK\") uyarınca kişisel verileriniz, veri sorumlusu sıfatıyla {ControllerName} tarafından aşağıda açıklanan kapsamda işlenmektedir.",
                $"Adres: {ControllerAddress}",
                $"Telefon: {ControllerPhone} · E-posta: {ControllerEmail}"
            ],
            null),

        new(
            "2. İşlenen Kişisel Veriler",
            [
                "Sipariş vermeniz ve siparişinizin hazırlanabilmesi için yalnızca gerekli olan veriler işlenir:"
            ],
            [
                "Kimlik bilgisi: ad ve soyad.",
                "İletişim bilgisi: e-posta adresi.",
                "Müşteri işlem bilgisi: sipariş içeriği, seçilen içerikler/ekstralar, adet, tutar, sipariş notu, gel-al veya masa bilgisi ve masa için belirttiğiniz kişi sayısı.",
                "İşlem güvenliği bilgisi: e-posta doğrulama kodunun geri döndürülemez özeti (hash), doğrulama denemeleri, onay zamanı ve onay verdiğiniz IP adresinin geri döndürülemez özeti.",
                "Teknik bilgi: oturum çerezi ve sunucu erişim kayıtları."
            ]),

        new(
            "3. Kişisel Verilerin İşlenme Amaçları",
            [
                "Kişisel verileriniz aşağıdaki amaçlarla işlenir:"
            ],
            [
                "Gel-al veya masada servis siparişinizin oluşturulması, mutfağa iletilmesi ve teslim edilmesi.",
                "Siparişin size ait olduğunun e-posta ile doğrulanması ve sahte/spam siparişlerin engellenmesi.",
                "Sipariş durumu hakkında sizi bilgilendirmek ve sipariş takibini sağlamak.",
                "Masa rezervasyonlarının çakışmaması ve dükkan kapasitesinin yönetilmesi.",
                "Yasal yükümlülüklerin yerine getirilmesi ve olası uyuşmazlıklarda savunma hakkının kullanılması.",
                "Hizmet güvenliği, hata tespiti ve kötüye kullanımın önlenmesi."
            ]),

        new(
            "4. Hukuki Sebepler",
            [
                "Verileriniz KVKK'nın 5. maddesi kapsamında; sözleşmenin kurulması veya ifasıyla doğrudan ilgili olması (m.5/2-c), veri sorumlusunun hukuki yükümlülüğünü yerine getirmesi (m.5/2-ç) ve temel hak ve özgürlüklerinize zarar vermemek kaydıyla meşru menfaat (m.5/2-f) hukuki sebeplerine dayanılarak işlenir.",
                "Yurt dışında barındırma hizmeti kullanılması nedeniyle verilerin yurt dışına aktarılması, KVKK'nın 9. maddesi kapsamında bu onay ekranında verdiğiniz açık rızanıza dayanır."
            ],
            null),

        new(
            "5. Toplama Yöntemi",
            [
                "Kişisel verileriniz, sipariş formundaki alanları doldurmanız, e-posta doğrulama adımını tamamlamanız ve siteyi kullanmanız sırasında elektronik ortamda otomatik veya kısmen otomatik yollarla toplanır.",
                "Ödeme bilgisi (kart numarası, banka bilgisi) toplanmaz ve saklanmaz; ödeme teslim sırasında dükkanda yapılır."
            ],
            null),

        new(
            "6. Kişisel Verilerin Aktarılması",
            [
                "Verileriniz; siparişin hazırlanması için dükkan çalışanlarıyla, doğrulama e-postasının gönderilmesi için e-posta hizmeti sağlayıcısıyla ve sitenin barındırılması için sunucu/barındırma hizmeti sağlayıcısıyla paylaşılır.",
                "Barındırma ve e-posta hizmeti sağlayıcılarının sunucuları yurt dışında bulunabilir. Bu nedenle verileriniz yurt dışına aktarılabilir. Aktarım yalnızca siparişin oluşturulması ve doğrulama e-postasının gönderilmesi amacıyla sınırlıdır.",
                "Verileriniz pazarlama, reklam veya profilleme amacıyla üçüncü kişilerle paylaşılmaz, satılmaz."
            ],
            null),

        new(
            "7. Saklama Süresi ve İmha",
            [
                "Doğrulanmamış siparişler 2 saat sonra iptal edilir, 24 saat içinde kişisel verileriyle birlikte silinir.",
                $"E-posta ile doğrulanmış siparişlerinizdeki kişisel veriler (ad soyad, e-posta ve sipariş notu) siparişin oluşturulmasından itibaren en fazla {PersonalDataRetentionDays} gün saklanır. Bu sürenin sonunda bu veriler otomatik olarak anonim hale getirilir; siparişin içeriği ve tutarı yalnızca kişiyle ilişkilendirilemeyecek şekilde istatistik amacıyla korunur.",
                $"{PersonalDataRetentionDays} gün sonra sipariş takibi yalnızca e-posta ile yapılamaz hale gelir; bu süreden sonra siparişe ilişkin bilgi için dükkana başvurabilirsiniz.",
                "Saklama süresi dolan veriler silinir, yok edilir veya anonim hale getirilir."
            ],
            null),

        new(
            "8. Çerezler",
            [
                "Site yalnızca hizmetin çalışması için zorunlu olan çerezleri kullanır: oturum çerezi (sepetin ve form bilgilerinin korunması) ve esnaf paneli giriş çerezi.",
                "Reklam, izleme veya analiz amaçlı üçüncü taraf çerezleri kullanılmaz."
            ],
            null),

        new(
            "9. Veri Güvenliği",
            [
                "Verileriniz; TLS ile şifreli iletişim, yetki kontrolü, erişim kısıtlaması, doğrulama kodlarının geri döndürülemez şekilde saklanması ve düzenli güvenlik kontrolleri ile korunur.",
                "Esnaf paneline yalnızca yetkili kişi erişebilir."
            ],
            null),

        new(
            "10. İlgili Kişi Olarak Haklarınız",
            [
                "KVKK'nın 11. maddesi uyarınca; kişisel verilerinizin işlenip işlenmediğini öğrenme, işlenmişse buna ilişkin bilgi talep etme, işlenme amacını ve amacına uygun kullanılıp kullanılmadığını öğrenme, yurt içinde veya yurt dışında aktarıldığı üçüncü kişileri bilme, eksik veya yanlış işlenmişse düzeltilmesini isteme, KVKK'da öngörülen şartlar çerçevesinde silinmesini veya yok edilmesini isteme, düzeltme/silme işlemlerinin aktarıldığı üçüncü kişilere bildirilmesini isteme, münhasıran otomatik sistemlerle analiz edilmesi suretiyle aleyhinize bir sonucun ortaya çıkmasına itiraz etme ve kanuna aykırı işleme nedeniyle zarara uğramanız halinde zararın giderilmesini talep etme haklarına sahipsiniz.",
                $"Haklarınızı kullanmak için {ControllerEmail} adresine veya yukarıdaki adrese yazılı olarak başvurabilirsiniz. Talebiniz en geç 30 gün içinde ücretsiz olarak yanıtlanır."
            ],
            null),

        new(
            "11. Onay ve Değişiklikler",
            [
                "Bu metin, sipariş gönderilmeden önce tamamı okunması zorunlu olacak şekilde sunulur. Onay verdiğinizde metnin tamamını okuduğunuzu, anladığınızı ve siparişiniz için kişisel verilerinizin yukarıda açıklandığı şekilde işlenmesine ve yurt dışına aktarılmasına açık rıza verdiğinizi kabul etmiş olursunuz.",
                $"Metin sürümü: {Version}. Metinde yapılacak önemli değişiklikler bu sayfada yayımlanır."
            ],
            null)
    ];
}

public sealed record KvkkSection(string Heading, IReadOnlyList<string> Paragraphs, IReadOnlyList<string>? Bullets);

/// <summary>Sipariş anında alınan KVKK onayının kaydı.</summary>
public sealed record KvkkConsent(DateTime AcceptedAt, string Version, string IpHash);
