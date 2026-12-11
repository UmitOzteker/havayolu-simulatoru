using System;
using System.Collections.Generic;
using System.Linq;

// Karar istemeyen günlük uyarılar: hava, trafik, teknik hatırlatma, şikayet ve övgü.
public static partial class Sirket
{
    static int sonUyari = -9;

    static void UyariGun()
    {
        if (S.olaySik == 0 || S.gun - sonUyari < 2 || Rnd() > (S.olaySik == 2 ? .6 : .38)) return;
        sonUyari = S.gun;
        string us = Meydan.Bul[S.usler[R.Next(S.usler.Count)]].Ad;
        var havuz = new List<Action>
        {
            () => { S.dakiklik = Math.Max(.6, S.dakiklik - .02); HaberEkle(us + " üzerinde kuvvetli yan rüzgâr var: iniş ve kalkışlar yavaşladı.", true, true); },
            () => { S.dakiklik = Math.Max(.6, S.dakiklik - .03); HaberEkle(us + " çevresinde yoğun sis: görüş 400 metreye düştü, seferlerde rötar var.", true, true); },
            () => { S.dakiklik = Math.Min(.98, S.dakiklik + .015); HaberEkle(us + " hava durumu açık: bugün seferler dakik.", false, true); },
            () => { S.dakiklik = Math.Max(.6, S.dakiklik - .02); HaberEkle("Hava sahası yoğun: kalkışlara slot rötarı verildi.", true, true); },
            () => HaberEkle(us + " pistinde kuş sürüsü uyarısı: kule kuş kovma ekibini gönderdi.", false, true),
            () => HaberEkle(us + " pistlerinin biri gece bakım için kısa süre kapatılacak.", false, true),
            () => HaberEkle("Güvenlik kontrol hattı uzadı: yolcular kuyrukta bekliyor.", true, true),
            () => HaberEkle("Pilot sendikası bu hafta yönetimle toplantı yapacak.", false, true),
            () => { Puan(-1); HaberEkle("Bir yolcu sosyal medyada bagaj teslim süresinden şikâyet etti. İtibar −1.", true, true); },
            () => { Puan(1); HaberEkle("Bir yolcu kabin ekibine teşekkür paylaşımı yaptı. İtibar +1.", false, true); },
            () => { S.yakit = Math.Min(1.6, S.yakit * 1.05); HaberEkle("Jet yakıtı fiyatı yükseldi (+%5).", true, true); },
            () => { S.yakit = Math.Max(.45, S.yakit * .95); HaberEkle("Jet yakıtı fiyatı geriledi (−%5).", false, true); },
            () => HaberEkle("Kule: " + us + " yaklaşma sahasında hafif türbülans bildirildi.", false, true),
            () => HaberEkle("Yer hizmetleri: yakıt ikmal araçlarından biri bakıma alındı, ikmaller biraz uzayabilir.", false, true),
        };
        var yaslilar = S.filo.Where(p => p.durum == "ok" && p.saglik < 65).ToList();
        if (yaslilar.Count > 0) { var p = yaslilar[R.Next(yaslilar.Count)]; for (int i = 0; i < 3; i++) havuz.Add(() => HaberEkle($"{p.reg} teknik durumu %{Math.Round(p.saglik)}: bakım önerilir.", true, true)); }
        if (EkipEksik()) for (int i = 0; i < 3; i++) havuz.Add(() => HaberEkle("Ekip eksik: bazı seferler yeterli personel bulamıyor. Ekip sekmesinden işe alım yapın.", true, true));
        if (S.nakit < 5e6) for (int i = 0; i < 3; i++) havuz.Add(() => HaberEkle("Nakit azaldı (" + Para(S.nakit) + "): giderleri gözden geçirin.", true, true));
        var zarar = S.hatlar.Where(h => h.veriVar && h.sonKar < 0).ToList();
        if (zarar.Count > 0) { var h = zarar[R.Next(zarar.Count)]; for (int i = 0; i < 2; i++) havuz.Add(() => HaberEkle($"{h.a} – {h.b} hattı zarar ediyor ({Para(h.sonKar)} / hafta). Fiyat ya da sefer sayısını gözden geçirin.", true, true)); }
        havuz[R.Next(havuz.Count)]();
    }
}
