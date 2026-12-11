using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using UnityEngine;

// Konuşmaları Windows'un kendi Türkçe sesiyle okutur. Gizli bir PowerShell süreci metni WAV'a çevirir,
// telsiz konuşmaları burada dar banda süzülüp cızırtı eklenir. İnternet gerekmez.
public static class Seslendirme
{
    public class Is { public int id; public bool telsiz, bitti; public AudioClip klip; public string dosya; }

    static Process surec;
    static StreamWriter giris;
    static readonly ConcurrentQueue<string> cikti = new ConcurrentQueue<string>();
    static readonly Dictionary<int, Is> bekleyen = new Dictionary<int, Is>();
    static int sayac;
    static AudioSource kaynak;
    static string klasor;
    public static bool Hazir { get; private set; }
    public static bool Yok { get; private set; }
    public static bool Acik { get => PlayerPrefs.GetInt("konusma", 1) == 1; set => PlayerPrefs.SetInt("konusma", value ? 1 : 0); }
    public static bool Konusuyor => kaynak && kaynak.isPlaying;

    // tek tırnaklı: komut satırına olduğu gibi geçer
    const string Betik = @"$ErrorActionPreference='Stop';
try {
Add-Type -AssemblyName System.Runtime.WindowsRuntime;
[void][Windows.Media.SpeechSynthesis.SpeechSynthesizer,Windows.Media.SpeechSynthesis,ContentType=WindowsRuntime];
$m=([System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' })[0].MakeGenericMethod([Windows.Media.SpeechSynthesis.SpeechSynthesisStream]);
$s=New-Object Windows.Media.SpeechSynthesis.SpeechSynthesizer;
$v=[Windows.Media.SpeechSynthesis.SpeechSynthesizer]::AllVoices | Where-Object { $_.Language -eq 'tr-TR' } | Select-Object -First 1;
if ($v -eq $null) { [Console]::Out.WriteLine('yok'); exit };
$s.Voice=$v;
[Console]::Out.WriteLine('hazir');
} catch { [Console]::Out.WriteLine('yok'); exit };
while (($l=[Console]::In.ReadLine()) -ne $null) {
$p=$l.Split('|');
try {
$s.Options.AudioPitch=[double]::Parse($p[1],[Globalization.CultureInfo]::InvariantCulture);
$s.Options.SpeakingRate=[double]::Parse($p[2],[Globalization.CultureInfo]::InvariantCulture);
$t=$m.Invoke($null,@($s.SynthesizeTextToStreamAsync([Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($p[3])))));
$t.Wait();
$a=[System.IO.WindowsRuntimeStreamExtensions]::AsStreamForRead($t.Result);
$f=[System.IO.File]::Create([Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($p[4])));
$a.CopyTo($f); $f.Close();
[Console]::Out.WriteLine('tamam|'+$p[0]);
} catch { [Console]::Out.WriteLine('hata|'+$p[0]) }
}";

    public static void Kur(GameObject kok)
    {
        kaynak = kok.AddComponent<AudioSource>();
        kaynak.playOnAwake = false;
        try
        {
            klasor = Path.Combine(Application.temporaryCachePath, "konusma");
            Directory.CreateDirectory(klasor);
            surec = new Process { StartInfo = new ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -Command \"" + Betik.Replace("\r", "").Replace("{\n", "{ ").Replace("\n", " ") + "\"") {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true } };
            surec.Start();
            giris = surec.StandardInput;
            var okuyucu = surec.StandardOutput;
            new Thread(() => { try { string l; while ((l = okuyucu.ReadLine()) != null) cikti.Enqueue(l); } catch { } cikti.Enqueue("kapandi"); }) { IsBackground = true }.Start();
        }
        catch (Exception e) { UnityEngine.Debug.LogWarning("seslendirme: " + e.Message); Yok = true; }
    }

    public static void Kapat()
    {
        try { giris?.Close(); if (surec != null && !surec.WaitForExit(500)) surec.Kill(); } catch { }
        surec = null; giris = null;
    }

    static string B64(string s) => Convert.ToBase64String(Encoding.UTF8.GetBytes(s));

    // metni kuyruğa atar; ses hazır olunca Is.klip dolar
    public static Is Iste(string metin, string kim, bool telsiz)
    {
        if (Yok || !Acik || giris == null) return null;
        float perde = 1f, hiz = 1.1f;
        if (kim == "Kaptan") perde = .85f;
        else if (kim == "Kule") { perde = 1.12f; hiz = 1.2f; }
        else if (kim.StartsWith("Kabin") || kim.StartsWith("Anons") || kim == "Asistanın") { perde = 1.45f; hiz = 1.05f; }
        else if (kim.StartsWith("Teknik")) perde = .7f;
        var i = new Is { id = ++sayac, telsiz = telsiz, dosya = Path.Combine(klasor, sayac + ".wav") };
        bekleyen[i.id] = i;
        var kult = System.Globalization.CultureInfo.InvariantCulture;
        try { giris.WriteLine(i.id + "|" + perde.ToString(kult) + "|" + hiz.ToString(kult) + "|" + B64(Okunus(metin)) + "|" + B64(i.dosya)); giris.Flush(); }
        catch (Exception e) { UnityEngine.Debug.LogWarning("seslendirme: " + e.Message); Yok = true; return null; }
        return i;
    }

    // uçuş numarası, tescil ve kısaltmalar harf harf okunsun
    static string Okunus(string s) => System.Text.RegularExpressions.Regex.Replace(
        System.Text.RegularExpressions.Regex.Replace(s, @" \([A-Z]{3}\)", ""),
        @"\b([A-Z]{2,3}|TC-[A-Z]{3})\b", m => string.Join(" ", m.Value.Replace("-", "").ToCharArray()));

    public static void Guncelle()
    {
        while (cikti.TryDequeue(out var l))
        {
            if (l == "hazir") Hazir = true;
            else if (l == "yok" || l == "kapandi") { Yok = true; foreach (var i in bekleyen.Values) i.bitti = true; bekleyen.Clear(); }
            else
            {
                var p = l.Split('|');
                if (p.Length < 2 || !int.TryParse(p[1], out var id) || !bekleyen.TryGetValue(id, out var i)) continue;
                bekleyen.Remove(id);
                if (p[0] == "tamam") try { i.klip = Oku(i.dosya, i.telsiz); File.Delete(i.dosya); } catch (Exception e) { UnityEngine.Debug.LogWarning("seslendirme: " + e.Message); }
                i.bitti = true;
            }
        }
    }

    public static void Cal(Is i, float guc = 1)
    {
        if (i?.klip == null || !kaynak) return;
        kaynak.Stop(); kaynak.clip = i.klip; kaynak.volume = guc; kaynak.Play();
    }
    public static void Sustur() { if (kaynak) kaynak.Stop(); }

    // 16 bit PCM WAV okur
    static AudioClip Oku(string dosya, bool telsiz)
    {
        var b = File.ReadAllBytes(dosya);
        int kanal = 1, hz = 22050, bas = -1, boy = 0;
        for (int p = 12; p + 8 <= b.Length;)
        {
            string ad = Encoding.ASCII.GetString(b, p, 4); int n = BitConverter.ToInt32(b, p + 4);
            if (ad == "fmt ") { kanal = BitConverter.ToInt16(b, p + 10); hz = BitConverter.ToInt32(b, p + 12); }
            if (ad == "data") { bas = p + 8; boy = Math.Min(n, b.Length - bas); break; }
            p += 8 + n + (n & 1);
        }
        if (bas < 0 || boy < 2) return null;
        var v = new float[boy / 2 / kanal];
        for (int i = 0; i < v.Length; i++) v[i] = BitConverter.ToInt16(b, bas + i * 2 * kanal) / 32768f;
        if (telsiz)
        {
            // 400–2800 Hz arası, hafif kırpma ve hışırtı
            var r = new System.Random(5);
            float dk = 1 - Mathf.Exp(-2 * Mathf.PI * 2800 / hz), ak = 1 - Mathf.Exp(-2 * Mathf.PI * 400 / hz), a = 0, c = 0;
            for (int i = 0; i < v.Length; i++)
            {
                a += (v[i] - a) * dk; c += (a - c) * ak;
                v[i] = Mathf.Clamp((a - c) * 2.2f, -.7f, .7f) + ((float)r.NextDouble() * 2 - 1) * .012f;
            }
        }
        var k = AudioClip.Create("konusma", v.Length, 1, hz, false);
        k.SetData(v, 0);
        return k;
    }
}
