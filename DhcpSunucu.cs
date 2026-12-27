// Technoscope DHCP Server
// by Kamil Özgen · Technoscope — MIT License
// Dante ve ses ağları için basit DHCP sunucusu (Windows, .NET Framework 4.x)
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

[assembly: AssemblyTitle("Technoscope DHCP Server")]
[assembly: AssemblyProduct("Technoscope DHCP Server")]
[assembly: AssemblyCompany("Kamil Özgen · Technoscope")]
[assembly: AssemblyCopyright("© 2026 Kamil Özgen · Technoscope")]
[assembly: AssemblyDescription("Dante ve ses ağları için DHCP sunucusu")]
[assembly: AssemblyVersion("3.0.0.0")]
[assembly: AssemblyFileVersion("3.0.0.0")]

namespace Technoscope
{
    static class Dil
    {
        public static int K;
        public static readonly string[] Kodlar = { "tr", "en", "de" };
        public static readonly string[] Adlar = { "Türkçe", "English", "Deutsch" };
        public static string T(string tr, string en, string de) { return K == 1 ? en : K == 2 ? de : tr; }
        public static System.Globalization.CultureInfo Kultur { get { return new System.Globalization.CultureInfo(K == 1 ? "en-US" : K == 2 ? "de-DE" : "tr-TR"); } }

        // Kayıtlı dil; yoksa Windows'un dili
        public static void Yukle(string dosya)
        {
            string w = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            K = w == "tr" ? 0 : w == "de" ? 2 : 1;
            try
            {
                if (File.Exists(dosya))
                    foreach (var s in File.ReadAllLines(dosya, Encoding.UTF8))
                        if (s.StartsWith("AYAR|dil|")) { int i = Array.IndexOf(Kodlar, s.Substring(9)); if (i >= 0) K = i; }
            }
            catch { }
        }
    }


    // Koyu / açık tema. İlk açılışta Windows'un temasına uyar, sonra seçim hatırlanır.
    static class Tema
    {
        public static bool Koyu;
        public static bool Tepsi;   // çarpıya basınca saatin yanında çalışsın
        public static bool AcilisTepsi;   // Windows açılışında saatin yanında başlasın

        public static Color Zemin { get { return Koyu ? Color.FromArgb(28, 30, 34) : Color.FromArgb(244, 247, 251); } }
        public static Color Yuzey { get { return Koyu ? Color.FromArgb(38, 41, 46) : Color.White; } }
        public static Color Giris { get { return Koyu ? Color.FromArgb(22, 24, 28) : Color.White; } }
        public static Color Dugme { get { return Koyu ? Color.FromArgb(54, 58, 66) : SystemColors.Control; } }
        public static Color Kenar { get { return Koyu ? Color.FromArgb(78, 84, 94) : Color.FromArgb(200, 205, 212); } }
        public static Color Metin { get { return Koyu ? Color.FromArgb(228, 232, 238) : Color.FromArgb(40, 50, 65); } }
        public static Color Ikincil { get { return Koyu ? Color.FromArgb(160, 170, 185) : Color.FromArgb(60, 70, 85); } }
        public static Color Yesil { get { return Koyu ? Color.FromArgb(95, 210, 135) : Color.FromArgb(20, 130, 70); } }
        public static Color Kirmizi { get { return Koyu ? Color.FromArgb(255, 120, 120) : Color.FromArgb(200, 40, 40); } }
        public static Color SatirDolu { get { return Koyu ? Color.FromArgb(82, 40, 42) : Color.FromArgb(253, 228, 225); } }
        public static Color SatirBos { get { return Koyu ? Color.FromArgb(30, 66, 46) : Color.FromArgb(226, 245, 233); } }
        public static readonly Color Mavi = Color.FromArgb(30, 144, 255);
        public static readonly Color Baslik = Color.FromArgb(8, 16, 32);

        // Kayıtlı tema; yoksa Windows'un "uygulama modu"
        public static void Yukle(string dosya)
        {
            Koyu = false;
            Tepsi = false;
            AcilisTepsi = false;
            try
            {
                using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    var v = k == null ? null : k.GetValue("AppsUseLightTheme");
                    if (v is int) Koyu = (int)v == 0;
                }
            }
            catch { }
            try
            {
                if (File.Exists(dosya))
                    foreach (var s in File.ReadAllLines(dosya, Encoding.UTF8))
                    {
                        if (s.StartsWith("AYAR|tema|")) Koyu = s.Substring(10) == "koyu";
                        if (s.StartsWith("AYAR|tepsi|")) Tepsi = s == "AYAR|tepsi|1";
                        if (s.StartsWith("AYAR|acilis|")) AcilisTepsi = s == "AYAR|acilis|1";
                    }
            }
            catch { }
        }

        public static string AyarSatiri() { return "AYAR|tema|" + (Koyu ? "koyu" : "acik"); }

        // Başlıktaki ☾ / ☀ düğmesi
        public static Button Dugmesi(Point konum, Action degisti)
        {
            var b = new Button
            {
                Text = Koyu ? "☀" : "☾", Location = konum, Size = new Size(30, 24), Tag = "sabit",
                FlatStyle = FlatStyle.Flat, BackColor = Baslik, ForeColor = Color.White, Cursor = Cursors.Hand,
                Font = new Font("Segoe UI Symbol", 10f), TabStop = false
            };
            b.FlatAppearance.BorderColor = Color.FromArgb(70, 90, 120);
            new ToolTip().SetToolTip(b, Koyu ? Dil.T("Açık tema", "Light theme", "Helles Design") : Dil.T("Koyu tema", "Dark theme", "Dunkles Design"));
            b.Click += (o, e) => { Koyu = !Koyu; degisti(); };
            return b;
        }

        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int val, int size);
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string app, string id);

        static void TutamactaCalistir(Control c, Action<Control> is_)
        {
            if (c.IsHandleCreated) { try { is_(c); } catch { } }
            else c.HandleCreated += (o, e) => { try { is_(c); } catch { } };
        }

        // Pencereyi ve içindeki her şeyi seçili temaya boya
        public static void Uygula(Form f)
        {
            f.BackColor = Zemin; f.ForeColor = Metin;
            if (Koyu)
                TutamactaCalistir(f, c =>
                {
                    int v = 1;
                    if (DwmSetWindowAttribute(c.Handle, 20, ref v, 4) != 0) DwmSetWindowAttribute(c.Handle, 19, ref v, 4);
                });
            foreach (Control c in f.Controls) Boya(c);
        }

        static void KoyuKaydirma(Control c)
        {
            if (Koyu) TutamactaCalistir(c, k => SetWindowTheme(k.Handle, "DarkMode_Explorer", null));
        }

        static void Boya(Control c)
        {
            if ("baslik".Equals(c.Tag) || "sabit".Equals(c.Tag)) return;
            if (c is Button)
            {
                var b = (Button)c;
                if (Koyu) { b.FlatStyle = FlatStyle.Flat; b.BackColor = Dugme; b.ForeColor = Metin; b.FlatAppearance.BorderColor = Kenar; }
            }
            else if (c is TextBox)
            {
                c.BackColor = Giris; c.ForeColor = Metin;
                if (Koyu) ((TextBox)c).BorderStyle = BorderStyle.FixedSingle;
                KoyuKaydirma(c);
            }
            else if (c is ComboBox)
            {
                c.BackColor = Giris; c.ForeColor = Metin;
                if (Koyu) ((ComboBox)c).FlatStyle = FlatStyle.Flat;
            }
            else if (c is ListBox) { c.BackColor = Giris; c.ForeColor = Metin; if (Koyu) ((ListBox)c).BorderStyle = BorderStyle.FixedSingle; KoyuKaydirma(c); }
            else if (c is ListView) { c.BackColor = Giris; c.ForeColor = Metin; ListeBasligi((ListView)c); KoyuKaydirma(c); }
            else if (c is GroupBox) { c.ForeColor = Metin; if (Koyu) ((GroupBox)c).FlatStyle = FlatStyle.Flat; }
            else if (c is CheckBox || c is RadioButton) c.ForeColor = Metin;
            else if (c is LinkLabel) { }
            else if (c is Label) c.ForeColor = c.ForeColor.ToArgb() == Color.FromArgb(60, 70, 85).ToArgb() ? Ikincil : Metin;
            else if (c is UserControl || c is Panel) c.BackColor = Yuzey;
            foreach (Control k in c.Controls) Boya(k);
        }

        // Koyu temada liste başlıklarını da koyu çiz
        static void ListeBasligi(ListView lv)
        {
            if (!Koyu) return;
            lv.OwnerDraw = true;
            lv.DrawColumnHeader += (o, e) =>
            {
                using (var b = new SolidBrush(Dugme)) e.Graphics.FillRectangle(b, e.Bounds);
                using (var p = new Pen(Kenar)) e.Graphics.DrawLine(p, e.Bounds.Right - 1, e.Bounds.Top + 3, e.Bounds.Right - 1, e.Bounds.Bottom - 4);
                TextRenderer.DrawText(e.Graphics, e.Header.Text, lv.Font, new Rectangle(e.Bounds.X + 6, e.Bounds.Y, e.Bounds.Width - 8, e.Bounds.Height), Metin,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            };
            lv.DrawItem += (o, e) => e.DrawDefault = true;
            lv.DrawSubItem += (o, e) => e.DrawDefault = true;
        }
    }

    class MaskItem
    {
        public int Prefix; public string Mask;
        public MaskItem(int p) { Prefix = p; uint v = p == 0 ? 0 : 0xFFFFFFFFu << (32 - p); Mask = (v >> 24) + "." + ((v >> 16) & 255) + "." + ((v >> 8) & 255) + "." + (v & 255); }
        public long Cihaz { get { return Prefix >= 31 ? 0 : (1L << (32 - Prefix)) - 2; } }
        public override string ToString()
        {
            string c = Cihaz >= 1000000 ? (Cihaz / 1000000.0).ToString("0.#") + Dil.T(" milyon", " million", " Mio.") : Cihaz.ToString("N0", Dil.Kultur);
            return Mask + "     /" + Prefix + "  ·  " + c + Dil.T(" cihaz", " devices", " Geräte");
        }
    }

    // Basit .xlsx yazıcı (ek kütüphane gerektirmez)
    static class Excel
    {
        static string Xml(string s)
        {
            return System.Security.SecurityElement.Escape(s ?? "");
        }

        public static void XlsxYaz(string yol, List<string[]> satirlar, List<int[]> stiller, double[] genislik, int baslikSatiri)
        {
            string harf = "ABCDEFGHIJ";
            var sh = new StringBuilder();
            sh.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
            sh.Append("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">");
            sh.Append("<sheetViews><sheetView workbookViewId=\"0\"><pane ySplit=\"" + baslikSatiri + "\" topLeftCell=\"A" + (baslikSatiri + 1) + "\" activePane=\"bottomLeft\" state=\"frozen\"/></sheetView></sheetViews>");
            sh.Append("<cols>");
            for (int i = 0; i < genislik.Length; i++)
                sh.Append("<col min=\"" + (i + 1) + "\" max=\"" + (i + 1) + "\" width=\"" + genislik[i].ToString(System.Globalization.CultureInfo.InvariantCulture) + "\" customWidth=\"1\"/>");
            sh.Append("</cols><sheetData>");
            for (int r = 0; r < satirlar.Count; r++)
            {
                sh.Append("<row r=\"" + (r + 1) + "\"" + (r == 0 ? " ht=\"22\" customHeight=\"1\"" : "") + ">");
                for (int c = 0; c < satirlar[r].Length; c++)
                {
                    string adr = harf[c].ToString() + (r + 1);
                    sh.Append("<c r=\"" + adr + "\" s=\"" + stiller[r][c] + "\" t=\"inlineStr\"><is><t xml:space=\"preserve\">" + Xml(satirlar[r][c]) + "</t></is></c>");
                }
                sh.Append("</row>");
            }
            sh.Append("</sheetData>");
            sh.Append("<autoFilter ref=\"A" + baslikSatiri + ":E" + satirlar.Count + "\"/>");
            sh.Append("<pageMargins left=\"0.5\" right=\"0.5\" top=\"0.6\" bottom=\"0.6\" header=\"0.3\" footer=\"0.3\"/>");
            sh.Append("<pageSetup orientation=\"landscape\" fitToWidth=\"1\" fitToHeight=\"0\"/>");
            sh.Append("</worksheet>");

            string stil =
"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
"<styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">" +
"<fonts count=\"4\">" +
"<font><sz val=\"11\"/><name val=\"Calibri\"/><family val=\"2\"/></font>" +
"<font><b/><sz val=\"14\"/><color rgb=\"FF1F4E79\"/><name val=\"Calibri\"/><family val=\"2\"/></font>" +
"<font><b/><sz val=\"11\"/><color rgb=\"FFFFFFFF\"/><name val=\"Calibri\"/><family val=\"2\"/></font>" +
"<font><b/><sz val=\"11\"/><name val=\"Calibri\"/><family val=\"2\"/></font>" +
"</fonts>" +
"<fills count=\"6\">" +
"<fill><patternFill patternType=\"none\"/></fill>" +
"<fill><patternFill patternType=\"gray125\"/></fill>" +
"<fill><patternFill patternType=\"solid\"><fgColor rgb=\"FF1F4E79\"/><bgColor indexed=\"64\"/></patternFill></fill>" +
"<fill><patternFill patternType=\"solid\"><fgColor rgb=\"FFFADBD8\"/><bgColor indexed=\"64\"/></patternFill></fill>" +
"<fill><patternFill patternType=\"solid\"><fgColor rgb=\"FFE2F0D9\"/><bgColor indexed=\"64\"/></patternFill></fill>" +
"<fill><patternFill patternType=\"solid\"><fgColor rgb=\"FFDDEBF7\"/><bgColor indexed=\"64\"/></patternFill></fill>" +
"</fills>" +
"<borders count=\"2\"><border><left/><right/><top/><bottom/><diagonal/></border>" +
"<border><left style=\"thin\"><color rgb=\"FFD0D0D0\"/></left><right style=\"thin\"><color rgb=\"FFD0D0D0\"/></right><top style=\"thin\"><color rgb=\"FFD0D0D0\"/></top><bottom style=\"thin\"><color rgb=\"FFD0D0D0\"/></bottom><diagonal/></border></borders>" +
"<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>" +
"<cellXfs count=\"7\">" +
"<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/>" +
"<xf numFmtId=\"0\" fontId=\"1\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyFont=\"1\"/>" +
"<xf numFmtId=\"0\" fontId=\"2\" fillId=\"2\" borderId=\"1\" xfId=\"0\" applyFont=\"1\" applyFill=\"1\" applyBorder=\"1\"/>" +
"<xf numFmtId=\"0\" fontId=\"0\" fillId=\"3\" borderId=\"1\" xfId=\"0\" applyFill=\"1\" applyBorder=\"1\"/>" +
"<xf numFmtId=\"0\" fontId=\"0\" fillId=\"4\" borderId=\"1\" xfId=\"0\" applyFill=\"1\" applyBorder=\"1\"/>" +
"<xf numFmtId=\"0\" fontId=\"3\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyFont=\"1\"/>" +
"<xf numFmtId=\"0\" fontId=\"0\" fillId=\"5\" borderId=\"1\" xfId=\"0\" applyFill=\"1\" applyBorder=\"1\"/>" +
"</cellXfs>" +
"<cellStyles count=\"1\"><cellStyle name=\"Normal\" xfId=\"0\" builtinId=\"0\"/></cellStyles>" +
"</styleSheet>";

            string tipler =
"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
"<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
"<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
"<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
"<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
"<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>" +
"<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>" +
"</Types>";
            string kokRels =
"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
"<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
"<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>" +
"</Relationships>";
            string kitap =
"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
"<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">" +
"<sheets><sheet name=\"IP Tarama\" sheetId=\"1\" r:id=\"rId1\"/></sheets>" +
"<definedNames><definedName name=\"_xlnm._FilterDatabase\" localSheetId=\"0\" hidden=\"1\">'IP Tarama'!$A$" + baslikSatiri + ":$E$" + satirlar.Count + "</definedName></definedNames>" +
"</workbook>";
            string kitapRels =
"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
"<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
"<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/>" +
"<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>" +
"</Relationships>";

            if (File.Exists(yol)) File.Delete(yol);
            using (var fs = new FileStream(yol, FileMode.Create))
            using (var zip = new ZipArchive(fs, ZipArchiveMode.Create))
            {
                Action<string, string> ekle = (ad, icerik) =>
                {
                    var e = zip.CreateEntry(ad, CompressionLevel.Optimal);
                    using (var w = new StreamWriter(e.Open(), new UTF8Encoding(false))) w.Write(icerik);
                };
                ekle("[Content_Types].xml", tipler);
                ekle("_rels/.rels", kokRels);
                ekle("xl/workbook.xml", kitap);
                ekle("xl/_rels/workbook.xml.rels", kitapRels);
                ekle("xl/styles.xml", stil);
                ekle("xl/worksheets/sheet1.xml", sh.ToString());
            }
        }

    }

    static class CihazBilgi
    {
        static Dictionary<string, string> oui;
        static readonly object kilit = new object();

        public static string Uretici(string mac)
        {
            if (string.IsNullOrEmpty(mac) || mac.Length < 8) return "";
            lock (kilit)
            {
                if (oui == null)
                {
                    oui = new Dictionary<string, string>();
                    try
                    {
                        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("oui.gz"))
                        using (var g = new GZipStream(s, CompressionMode.Decompress))
                        using (var r = new StreamReader(g, Encoding.UTF8))
                        {
                            string l;
                            while ((l = r.ReadLine()) != null)
                            {
                                int i = l.IndexOf('\t');
                                if (i == 6) oui[l.Substring(0, 6)] = l.Substring(7);
                            }
                        }
                    }
                    catch { }
                }
            }
            string k = mac.Replace(":", "").Replace("-", "").ToUpperInvariant();
            if (k.Length < 6) return "";
            string v;
            if (oui.TryGetValue(k.Substring(0, 6), out v)) return v;
            // İlk baytın 2. biti açıksa adres uydurmadır (iPhone/Android "özel Wi-Fi adresi")
            int ilk;
            if (int.TryParse(k.Substring(0, 2), System.Globalization.NumberStyles.HexNumber, null, out ilk) && (ilk & 0x02) != 0)
                return Dil.T("Gizli MAC (telefon/tablet)", "Private MAC (phone/tablet)", "Private MAC (Handy/Tablet)");
            return "";
        }

        public static string Ad(IPAddress ip)
        {
            string n = Mdns(ip);
            if (string.IsNullOrEmpty(n)) n = NetBios(ip);
            if (string.IsNullOrEmpty(n)) n = Dns(ip);
            return n ?? "";
        }

        static byte[] Gonder(IPAddress ip, int port, byte[] istek, int bekleMs)
        {
            try
            {
                using (var u = new UdpClient(0))
                {
                    u.Client.ReceiveTimeout = bekleMs;
                    u.Send(istek, istek.Length, new IPEndPoint(ip, port));
                    var uc = new IPEndPoint(IPAddress.Any, 0);
                    return u.Receive(ref uc);
                }
            }
            catch { return null; }
        }

        // Dante cihazları ve Apple/Linux cihazları mDNS ile cevap verir
        static string Mdns(IPAddress ip)
        {
            var b = ip.GetAddressBytes();
            var q = new List<byte> { 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0 };
            foreach (var lbl in new[] { b[3].ToString(), b[2].ToString(), b[1].ToString(), b[0].ToString(), "in-addr", "arpa" })
            {
                q.Add((byte)lbl.Length); q.AddRange(Encoding.ASCII.GetBytes(lbl));
            }
            q.AddRange(new byte[] { 0, 0, 12, 0x80, 1 });
            var c = Gonder(ip, 5353, q.ToArray(), 700);
            if (c == null || c.Length < 12) return null;
            try
            {
                int qd = (c[4] << 8) | c[5], an = (c[6] << 8) | c[7];
                int o = 12;
                for (int i = 0; i < qd; i++) { AdOku(c, ref o); o += 4; }
                for (int i = 0; i < an; i++)
                {
                    AdOku(c, ref o);
                    int tip = (c[o] << 8) | c[o + 1];
                    int len = (c[o + 8] << 8) | c[o + 9];
                    int veri = o + 10;
                    if (tip == 12) { int v = veri; var ad = AdOku(c, ref v); return Temizle(ad); }
                    o = veri + len;
                }
            }
            catch { }
            return null;
        }

        static string AdOku(byte[] c, ref int o)
        {
            var parca = new List<string>();
            int pos = o; bool atladi = false; int sayac = 0;
            while (pos < c.Length && sayac++ < 64)
            {
                int l = c[pos];
                if (l == 0) { pos++; break; }
                if ((l & 0xC0) == 0xC0)
                {
                    int hedef = ((l & 0x3F) << 8) | c[pos + 1];
                    if (!atladi) o = pos + 2;
                    atladi = true; pos = hedef; continue;
                }
                parca.Add(Encoding.UTF8.GetString(c, pos + 1, l));
                pos += l + 1;
            }
            if (!atladi) o = pos;
            return string.Join(".", parca);
        }

        static string Temizle(string ad)
        {
            if (string.IsNullOrEmpty(ad)) return null;
            ad = ad.TrimEnd(new[] { '.' });
            if (ad.EndsWith(".local", StringComparison.OrdinalIgnoreCase)) ad = ad.Substring(0, ad.Length - 6);
            return ad;
        }

        // Windows bilgisayarları NetBIOS ile adını söyler
        static string NetBios(IPAddress ip)
        {
            var q = new List<byte> { 0x13, 0x37, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0x20, (byte)'C', (byte)'K' };
            for (int i = 0; i < 30; i++) q.Add((byte)'A');
            q.AddRange(new byte[] { 0, 0, 0x21, 0, 1 });
            var c = Gonder(ip, 137, q.ToArray(), 700);
            if (c == null || c.Length < 57) return null;
            try
            {
                int adet = c[56];
                for (int i = 0; i < adet; i++)
                {
                    int o = 57 + i * 18;
                    if (o + 18 > c.Length) break;
                    int flag = (c[o + 16] << 8) | c[o + 17];
                    if (c[o + 15] == 0 && (flag & 0x8000) == 0)
                        return Encoding.ASCII.GetString(c, o, 15).Trim();
                }
            }
            catch { }
            return null;
        }

        static string Dns(IPAddress ip)
        {
            try
            {
                var t = System.Net.Dns.GetHostEntryAsync(ip);
                if (t.Wait(1200)) { var h = t.Result.HostName; return h != ip.ToString() ? Temizle(h.Split(new[] { '.' })[0]) : null; }
            }
            catch { }
            return null;
        }
    }


    // ================= Kılavuz (exe içine gömülü Markdown → HTML) =================
    static class Kilavuz
    {
        public static string Md(string kod)
        {
            try
            {
                var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("kilavuz-" + kod + ".md");
                if (s == null) return null;
                using (var r = new StreamReader(s, Encoding.UTF8)) return r.ReadToEnd();
            }
            catch { return null; }
        }

        static string Esc(string s) { return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;"); }

        static string Satir(string s)
        {
            s = Esc(s);
            s = Regex.Replace(s, @"`([^`]+)`", "<code>$1</code>");
            s = Regex.Replace(s, @"\*\*(.+?)\*\*", "<b>$1</b>");
            s = Regex.Replace(s, @"\[([^\]]+)\]\(([^)\s]+)\)", "<a href=\"$2\">$1</a>");
            return s;
        }

        // Kılavuzda kullanılan kadar Markdown: başlık {#id}, paragraf, liste, tablo, kod, alıntı. Resimler programda gösterilmez.
        public static string Html(string md)
        {
            var sb = new StringBuilder();
            var para = new List<string>(); string liste = null; List<string[]> tablo = null; bool kod = false;
            Action kapat = () =>
            {
                if (para.Count > 0) { sb.Append("<p>").Append(string.Join(" ", para)).Append("</p>\n"); para.Clear(); }
                if (liste != null) { sb.Append("</").Append(liste).Append(">\n"); liste = null; }
                if (tablo != null)
                {
                    sb.Append("<table>");
                    for (int i = 0; i < tablo.Count; i++)
                    {
                        sb.Append("<tr>");
                        foreach (var c in tablo[i]) sb.Append(i == 0 ? "<th>" : "<td>").Append(Satir(c)).Append(i == 0 ? "</th>" : "</td>");
                        sb.Append("</tr>");
                    }
                    sb.Append("</table>\n"); tablo = null;
                }
            };
            foreach (var ham in (md ?? "").Replace("\r", "").Split('\n'))
            {
                if (kod) { if (ham.StartsWith("```")) { sb.Append("</pre>\n"); kod = false; } else sb.Append(Esc(ham)).Append("\n"); continue; }
                if (ham.StartsWith("```")) { kapat(); sb.Append("<pre>"); kod = true; continue; }
                string t = ham.Trim();
                if (t == "") { kapat(); continue; }
                var m = Regex.Match(t, @"^(#{1,3})\s+(.*?)(?:\s+\{#([\w-]+)\})?$");
                if (m.Success)
                {
                    kapat(); int n = m.Groups[1].Length;
                    sb.Append("<h").Append(n).Append(m.Groups[3].Success ? " id=\"" + m.Groups[3].Value + "\"" : "").Append(">").Append(Satir(m.Groups[2].Value)).Append("</h").Append(n).Append(">\n");
                    continue;
                }
                if (t.StartsWith("|"))
                {
                    if (tablo == null) { kapat(); tablo = new List<string[]>(); }
                    var h = t.Trim('|').Split('|').Select(x => x.Trim()).ToArray();
                    if (!h.All(x => Regex.IsMatch(x, @"^:?-+:?$"))) tablo.Add(h);
                    continue;
                }
                if (Regex.IsMatch(t, @"^!\[[^\]]*\]\([^)]+\)$")) { kapat(); continue; }
                m = Regex.Match(t, @"^([-*]|\d+\.)\s+(.*)$");
                if (m.Success)
                {
                    string tur = char.IsDigit(m.Groups[1].Value[0]) ? "ol" : "ul";
                    if (liste != tur) { kapat(); sb.Append("<").Append(tur).Append(">\n"); liste = tur; }
                    sb.Append("<li>").Append(Satir(m.Groups[2].Value)).Append("</li>\n");
                    continue;
                }
                if (t.StartsWith(">")) { kapat(); sb.Append("<blockquote>").Append(Satir(t.TrimStart('>').Trim())).Append("</blockquote>\n"); continue; }
                if (liste != null || tablo != null) kapat();
                para.Add(Satir(t));
            }
            kapat();
            if (kod) sb.Append("</pre>\n");
            return sb.ToString();
        }

        public static string Sayfa(string md, bool koyu)
        {
            string z = koyu ? "#1c1e22" : "#f4f7fb", y = koyu ? "#26292e" : "#ffffff", m = koyu ? "#e4e8ee" : "#283241", k = koyu ? "#4e545e" : "#c8cdd4", a = koyu ? "#9fd0ff" : "#1565c0", kz = koyu ? "#16181c" : "#eef2f7";
            return "<!DOCTYPE html><html><head><meta charset=\"utf-8\"><meta http-equiv=\"X-UA-Compatible\" content=\"IE=edge\"><style>" +
                "body{margin:0;background:" + z + ";color:" + m + ";font:15px/1.55 'Segoe UI',sans-serif}" +
                ".s{max-width:760px;margin:0 auto;padding:18px 26px 40px;background:" + y + ";min-height:100%}" +
                "h1{font:600 24px 'Segoe UI Semibold','Segoe UI',sans-serif;margin:6px 0 4px;color:#1e90ff}" +
                "h2{font:600 19px 'Segoe UI Semibold','Segoe UI',sans-serif;margin:28px 0 8px;padding-top:12px;border-top:1px solid " + k + "}" +
                "h3{font:600 16px 'Segoe UI Semibold','Segoe UI',sans-serif;margin:18px 0 6px}" +
                "a{color:" + a + "}code{font:13px Consolas,monospace;background:" + kz + ";padding:1px 4px;border-radius:3px}" +
                "pre{font:13px/1.45 Consolas,monospace;background:" + kz + ";border:1px solid " + k + ";padding:10px 12px;overflow:auto}" +
                "table{border-collapse:collapse;width:100%;margin:8px 0}th,td{border:1px solid " + k + ";padding:6px 8px;text-align:left;vertical-align:top}th{background:" + kz + "}" +
                "blockquote{margin:12px 0;padding:8px 12px;border-left:4px solid #1e90ff;background:" + kz + "}li{margin:3px 0}" +
                "</style></head><body><div class=\"s\">" + Html(md) + "</div></body></html>";
        }
    }

    class KilavuzForm : Form
    {
        static KilavuzForm acik;
        readonly WebBrowser wb;
        string bekleyen;

        public static void Goster(string bolum)
        {
            if (acik == null || acik.IsDisposed) { acik = new KilavuzForm(); acik.Show(); }
            else { if (acik.WindowState == FormWindowState.Minimized) acik.WindowState = FormWindowState.Normal; acik.Activate(); }
            acik.Git(bolum);
        }

        KilavuzForm()
        {
            Text = Dil.T("Kılavuz", "Manual", "Handbuch") + " · " + AnaForm.Baslik;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(860, Math.Min(820, Screen.PrimaryScreen.WorkingArea.Height - 40));
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            wb = new WebBrowser { Dock = DockStyle.Fill, IsWebBrowserContextMenuEnabled = false, AllowWebBrowserDrop = false, ScriptErrorsSuppressed = true };
            wb.Navigating += (o, e) =>
            {
                string u = e.Url.ToString();
                if (u.StartsWith("http") || u.StartsWith("mailto:")) { e.Cancel = true; AnaForm.Ac(u); }
            };
            wb.DocumentCompleted += (o, e) => { if (bekleyen != null) { Kaydir(bekleyen); bekleyen = null; } };
            Controls.Add(wb);
            Tema.Uygula(this);
            string md = Kilavuz.Md(Dil.Kodlar[Dil.K]) ?? Kilavuz.Md("tr") ?? "# " + AnaForm.Baslik;
            wb.DocumentText = Kilavuz.Sayfa(md, Tema.Koyu);
        }

        void Git(string b)
        {
            if (string.IsNullOrEmpty(b)) return;
            if (wb.ReadyState == WebBrowserReadyState.Complete && wb.Document != null) Kaydir(b); else bekleyen = b;
        }

        void Kaydir(string b) { try { var el = wb.Document.GetElementById(b); if (el != null) el.ScrollIntoView(true); } catch { } }
    }

    // ================= Güncelleme (soran) =================
    // Açılışta GitHub'daki son sürüme bir kez bakar. Yeni sürüm varsa başlıkta sarı bir bağlantı gösterir.
    // Asla kendiliğinden kurmaz: kullanıcı "Güncelle"ye basıp onaylarsa zip'i indirir, yeni exe'yi aynı klasöre koyar,
    // yeni programı açar ve eski exe'yi sildirir. Ayarlar (%APPDATA%) olduğu gibi kalır.
    // Windows ile başlat: program yönetici izni istediği için "Çalıştır" kaydı yerine oturum açılışında
    // en yüksek yetkiyle çalışan bir zamanlanmış görev kullanılır (her açılışta izin sorusu çıkmaz)
    static class WindowsBaslat
    {
        internal static string Gorev = "Technoscope DHCP";
        public const string Arg = "--acilis";   // programı Windows'un açtığını belli eder

        static string Kayit()
        {
            var sb = new StringBuilder();
            return Ag.Calistir("schtasks.exe", "/query /tn \"" + Gorev + "\" /xml", sb) == 0 ? sb.ToString() : null;
        }
        public static bool Acik { get { return Kayit() != null; } }

        public static void Ayarla(bool ac)
        {
            var sb = new StringBuilder();
            if (!ac)
            {
                if (Acik && Ag.Calistir("schtasks.exe", "/delete /f /tn \"" + Gorev + "\"", sb) != 0) throw new Exception(sb.ToString().Trim());
                return;
            }
            string kim = System.Security.SecurityElement.Escape(WindowsIdentity.GetCurrent().Name);
            string xml = "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">" +
                "<RegistrationInfo><Author>Technoscope</Author></RegistrationInfo>" +
                "<Triggers><LogonTrigger><Enabled>true</Enabled><UserId>" + kim + "</UserId></LogonTrigger></Triggers>" +
                "<Principals><Principal id=\"Author\"><UserId>" + kim + "</UserId><LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals>" +
                "<Settings><MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries><StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>" +
                "<Enabled>true</Enabled><ExecutionTimeLimit>PT0S</ExecutionTimeLimit></Settings>" +
                "<Actions Context=\"Author\"><Exec><Command>" + System.Security.SecurityElement.Escape(Application.ExecutablePath) + "</Command><Arguments>" + Arg + "</Arguments></Exec></Actions></Task>";
            string dosya = Path.Combine(Path.GetTempPath(), "technoscope-gorev-" + Guid.NewGuid().ToString("N") + ".xml");
            File.WriteAllText(dosya, xml, Encoding.Unicode);
            try { if (Ag.Calistir("schtasks.exe", "/create /f /tn \"" + Gorev + "\" /xml \"" + dosya + "\"", sb) != 0) throw new Exception(sb.ToString().Trim()); }
            finally { try { File.Delete(dosya); } catch { } }
        }

        // Güncelleme exe'nin adını değiştirir: görev başka bir dosyayı gösteriyorsa bu exe'ye çevrilir
        public static void Duzelt()
        {
            try
            {
                var k = Kayit();
                if (k != null && k.IndexOf(Path.GetFileName(Application.ExecutablePath), StringComparison.OrdinalIgnoreCase) < 0) Ayarla(true);
            }
            catch { }
        }
    }

    static class Guncelleme
    {
        const string Repo = "Technoscope-Tv/dhcp-server";
        static readonly object kilit = new object();
        static bool soruldu, indiriliyor;
        static string yeniSurum, zipAdres, sayfaAdres;
        static Action bulundu;

        internal static bool TestModu()
        {
            foreach (var a in Environment.GetCommandLineArgs()) if (a == "--selftest" || a == "--ekran") return true;
            return false;
        }

        // Yeni sürüm açılınca eskisini siler (eski program kapanana kadar birkaç saniye dener)
        public static void EskiyiSil()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "--eskisini-sil");
            if (i < 0 || i + 1 >= args.Length) return;
            string eski = args[i + 1];
            if (string.Equals(Path.GetFullPath(eski), Path.GetFullPath(Application.ExecutablePath), StringComparison.OrdinalIgnoreCase)) return;
            new Thread(() =>
            {
                KisayollariDuzelt(eski, Application.ExecutablePath);
                KisayoluAdlandir(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));
                for (int k = 0; k < 60; k++)
                {
                    try { if (!File.Exists(eski)) return; File.Delete(eski); return; }
                    catch { Thread.Sleep(500); }
                }
            }) { IsBackground = true }.Start();
        }

        // Güncellemeden sonra masaüstündeki kısayollar yeni exe'yi göstersin.
        // Hedefi eski exe olan ya da aynı klasörde artık olmayan eski bir sürümü (Technoscope_DHCP_Server_vX.Y.exe) gösteren kısayollar çevrilir.
        internal static void KisayollariDuzelt(string eski, string yeni)
        {
            try
            {
                var t = Type.GetTypeFromProgID("WScript.Shell");
                if (t == null) return;
                string yeniTam = Path.GetFullPath(yeni), eskiTam = Path.GetFullPath(eski), klasor = Path.GetDirectoryName(yeniTam);
                Func<string, string> kok = ad => Regex.Replace(Path.GetFileNameWithoutExtension(ad), @"_v\d+(\.\d+)*(_yeni)?$", "", RegexOptions.IgnoreCase);
                string urun = kok(yeniTam);
                Func<string, bool> eskiMi = h =>
                {
                    if (string.IsNullOrEmpty(h)) return false;
                    string tam = Path.GetFullPath(h);
                    if (string.Equals(tam, yeniTam, StringComparison.OrdinalIgnoreCase)) return false;
                    if (string.Equals(tam, eskiTam, StringComparison.OrdinalIgnoreCase)) return true;
                    return string.Equals(Path.GetDirectoryName(tam), klasor, StringComparison.OrdinalIgnoreCase)
                        && tam.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && urun != "" && string.Equals(kok(tam), urun, StringComparison.OrdinalIgnoreCase) && !File.Exists(tam);
                };
                object kabuk = Activator.CreateInstance(t);
                try
                {
                    foreach (var d in new[] { Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory) })
                    {
                        if (string.IsNullOrEmpty(d) || !Directory.Exists(d)) continue;
                        foreach (var dosya in Directory.GetFiles(d, "*.lnk"))
                        {
                            object k = null;
                            try
                            {
                                k = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, kabuk, new object[] { dosya });
                                var kt = k.GetType();
                                string hedef = kt.InvokeMember("TargetPath", BindingFlags.GetProperty, null, k, null) as string;
                                if (!eskiMi(hedef)) continue;
                                kt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, k, new object[] { yeniTam });
                                kt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, k, new object[] { klasor });
                                string ikon = kt.InvokeMember("IconLocation", BindingFlags.GetProperty, null, k, null) as string ?? "";
                                int virgul = ikon.LastIndexOf(',');
                                string ikonDosya = virgul >= 0 ? ikon.Substring(0, virgul) : ikon;
                                if (ikonDosya.Trim() == "" || eskiMi(ikonDosya.Trim()))
                                    kt.InvokeMember("IconLocation", BindingFlags.SetProperty, null, k, new object[] { yeniTam + ",0" });
                                kt.InvokeMember("Save", BindingFlags.InvokeMethod, null, k, null);
                            }
                            catch { }   // ortak masaüstü yönetici izni ister; olmazsa geç
                            finally { if (k != null) try { Marshal.ReleaseComObject(k); } catch { } }
                        }
                    }
                }
                finally { try { Marshal.ReleaseComObject(kabuk); } catch { } }
            }
            catch { }
        }

        // Kısayolun adı "DHCP"; eski adlı kısayol yeni ada çevrilir (ikinci kısayol kalmaz)
        internal const string KisayolAdi = "DHCP", EskiKisayolAdi = "Technoscope DHCP Server";
        internal static void KisayoluAdlandir(string klasor)
        {
            try
            {
                string eski = Path.Combine(klasor, EskiKisayolAdi + ".lnk"), yeni = Path.Combine(klasor, KisayolAdi + ".lnk");
                if (!File.Exists(eski)) return;
                if (File.Exists(yeni)) File.Delete(eski); else File.Move(eski, yeni);
            }
            catch { }
        }

        // Masaüstünde "DHCP" adlı kısayol; varsa yeni exe'ye çevrilir (ikincisi açılmaz)
        public static string MasaustuKisayolu()
        {
            var t = Type.GetTypeFromProgID("WScript.Shell");
            if (t == null) throw new Exception("WScript.Shell");
            string exe = Path.GetFullPath(Application.ExecutablePath);
            string masaustu = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), yol = Path.Combine(masaustu, KisayolAdi + ".lnk");
            KisayoluAdlandir(masaustu);
            object kabuk = Activator.CreateInstance(t), k = null;
            try
            {
                k = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, kabuk, new object[] { yol });
                var kt = k.GetType();
                kt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, k, new object[] { exe });
                kt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, k, new object[] { Path.GetDirectoryName(exe) });
                kt.InvokeMember("IconLocation", BindingFlags.SetProperty, null, k, new object[] { exe + ",0" });
                kt.InvokeMember("Description", BindingFlags.SetProperty, null, k, new object[] { KisayolAdi });
                kt.InvokeMember("Save", BindingFlags.InvokeMethod, null, k, null);
            }
            finally
            {
                if (k != null) try { Marshal.ReleaseComObject(k); } catch { }
                try { Marshal.ReleaseComObject(kabuk); } catch { }
            }
            return yol;
        }

        // Başlıktaki "by Kamil Özgen · Technoscope" yazısının yerine bağlantıyı koyar
        public static void Bagla(Form f, Label by, Func<bool> mesgul, string baslik, string mesgulYazi)
        {
            if (TestModu() || by.Parent == null) return;
            var lnk = new LinkLabel
            {
                AutoSize = true, Location = by.Location, BackColor = by.BackColor, Font = new Font(by.Font, FontStyle.Bold),
                LinkColor = Color.FromArgb(255, 204, 51), ActiveLinkColor = Color.White, LinkBehavior = LinkBehavior.HoverUnderline, Visible = false
            };
            by.Parent.Controls.Add(lnk);
            lnk.BringToFront();
            Action goster = () =>
            {
                if (lnk.IsDisposed || yeniSurum == null) return;
                lnk.Text = string.Format(Dil.T("Yeni sürüm v{0} hazır · Güncelle", "New version v{0} available · Update", "Neue Version v{0} verfügbar · Aktualisieren"), yeniSurum);
                lnk.Visible = true;
                by.Visible = false;
            };
            lnk.LinkClicked += (o, e) => Tikla(f, lnk, mesgul, baslik, mesgulYazi);
            if (yeniSurum != null) { goster(); return; }
            Action bul = () =>
            {
                try
                {
                    if (f.IsDisposed) return;
                    if (f.IsHandleCreated) f.BeginInvoke(goster);
                    else f.HandleCreated += (o, e) => f.BeginInvoke(goster);
                }
                catch { }
            };
            lock (kilit) bulundu += bul;
            f.FormClosed += (o, e) => { lock (kilit) bulundu -= bul; };
            if (soruldu) return;
            soruldu = true;
            new Thread(Sor) { IsBackground = true }.Start();
        }

        static HttpWebRequest Istek(string adres, int sure)
        {
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; // TLS 1.2
            var r = (HttpWebRequest)WebRequest.Create(adres);
            r.UserAgent = "Technoscope-Tools";
            r.Timeout = sure;
            r.ReadWriteTimeout = sure;
            return r;
        }

        static void Sor()
        {
            try { Bak(); }
            catch { } // İnternet yoksa sessizce geç
        }

        // true: yeni sürüm var; false: güncel; GitHub'a ulaşılamazsa hata fırlatır
        internal static bool Bak()
        {
            var r = Istek("https://api.github.com/repos/" + Repo + "/releases/latest", 8000);
            r.Accept = "application/vnd.github+json";
            string j;
            using (var y = r.GetResponse())
            using (var s = new StreamReader(y.GetResponseStream(), Encoding.UTF8)) j = s.ReadToEnd();
            var m = Regex.Match(j, "\"tag_name\"\\s*:\\s*\"v?(\\d+)\\.(\\d+)");
            if (!m.Success) throw new Exception("tag_name");
            int maj = int.Parse(m.Groups[1].Value), min = int.Parse(m.Groups[2].Value);
            var bu = Assembly.GetExecutingAssembly().GetName().Version;
            if (maj < bu.Major || (maj == bu.Major && min <= bu.Minor)) return false;
            var z = Regex.Match(j, "\"browser_download_url\"\\s*:\\s*\"([^\"]+\\.zip)\"");
            var h = Regex.Match(j, "\"html_url\"\\s*:\\s*\"([^\"]+/releases/tag/[^\"]+)\"");
            zipAdres = z.Success ? z.Groups[1].Value : null;
            sayfaAdres = h.Success ? h.Groups[1].Value : "https://github.com/" + Repo + "/releases/latest";
            yeniSurum = maj + "." + min;
            Action a;
            lock (kilit) a = bulundu;
            if (a != null) a();
            return true;
        }

        // Program açıkken elle denetleme (sağ üstteki bağlantı)
        public static void Denetle(Form f, Control btn, Func<bool> mesgul, string baslik, string mesgulYazi)
        {
            if (indiriliyor || TestModu()) return;
            string yazi = btn.Text;
            btn.Enabled = false;
            btn.Text = Dil.T("Denetleniyor…", "Checking…", "Wird geprüft…");
            new Thread(() =>
            {
                bool yeni = false; string hata = null;
                try { yeni = Bak(); }
                catch (Exception ex) { hata = ex.Message; }
                try
                {
                    f.BeginInvoke((Action)(() =>
                    {
                        if (btn.IsDisposed) return;
                        btn.Text = yazi; btn.Enabled = true;
                        if (hata != null) MessageBox.Show(f, Dil.T("Güncelleme denetlenemedi:\n", "Could not check for updates:\n", "Die Update-Prüfung ist fehlgeschlagen:\n") + hata, baslik, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        else if (!yeni) MessageBox.Show(f, Dil.T("Güncel sürümdesiniz: v", "You have the latest version: v", "Sie haben die neueste Version: v") + Assembly.GetExecutingAssembly().GetName().Version.ToString(2), baslik, MessageBoxButtons.OK, MessageBoxIcon.Information);
                        else
                        {
                            Action a; lock (kilit) a = bulundu;
                            if (a != null) a(); // sarı bağlantı da görünsün
                            Tikla(f, btn, mesgul, baslik, mesgulYazi);
                        }
                    }));
                }
                catch { }
            }) { IsBackground = true }.Start();
        }

        static void SayfayiAc()
        {
            try { Process.Start(new ProcessStartInfo(sayfaAdres ?? "https://github.com/" + Repo + "/releases/latest") { UseShellExecute = true }); } catch { }
        }

        static bool Yazilabilir(string klasor)
        {
            try
            {
                string t = Path.Combine(klasor, ".technoscope-yazma-testi");
                File.WriteAllText(t, "x");
                File.Delete(t);
                return true;
            }
            catch { return false; }
        }

        static void Tikla(Form f, Control lnk, Func<bool> mesgul, string baslik, string mesgulYazi)
        {
            if (indiriliyor) return;
            if (mesgul != null && mesgul()) { MessageBox.Show(f, mesgulYazi, baslik, MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            string exe = Application.ExecutablePath, klasor = Path.GetDirectoryName(exe);
            if (zipAdres == null || !Yazilabilir(klasor))
            {
                MessageBox.Show(f, Dil.T("Program bu klasöre yeni sürümü yazamıyor. Sürüm sayfası tarayıcıda açılacak; yeni zip dosyasını oradan indirin.",
                                         "The program cannot write the new version to this folder. The release page will open in your browser; download the new zip there.",
                                         "Das Programm kann die neue Version nicht in diesen Ordner schreiben. Die Release-Seite wird im Browser geöffnet; dort die neue Zip-Datei herunterladen."),
                    baslik, MessageBoxButtons.OK, MessageBoxIcon.Information);
                SayfayiAc();
                return;
            }
            if (MessageBox.Show(f, string.Format(Dil.T("{0} v{1} indirilip bu klasöre konsun mu?\n\nProgram kapanır, yeni sürüm açılır ve eski exe silinir. Ayarlarınız korunur.",
                                                       "Download {0} v{1} into this folder?\n\nThe program closes, the new version opens and the old exe is deleted. Your settings are kept.",
                                                       "{0} v{1} herunterladen und in diesen Ordner legen?\n\nDas Programm schließt sich, die neue Version startet und die alte exe wird gelöscht. Ihre Einstellungen bleiben erhalten."), baslik, yeniSurum),
                    baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            indiriliyor = true;
            string eskiYazi = lnk.Text;
            lnk.Text = Dil.T("Yeni sürüm indiriliyor…", "Downloading new version…", "Neue Version wird geladen…");
            lnk.Enabled = false;
            new Thread(() =>
            {
                string yeniExe = null, hata = null;
                try
                {
                    var ms = new MemoryStream();
                    using (var y = Istek(zipAdres, 30000).GetResponse())
                    using (var s = y.GetResponseStream()) s.CopyTo(ms);
                    ms.Position = 0;
                    using (var zip = new ZipArchive(ms, ZipArchiveMode.Read))
                    {
                        var g = zip.Entries.FirstOrDefault(e => e.Name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase));
                        if (g == null) throw new Exception(Dil.T("Zip dosyasında program bulunamadı.", "No program found in the zip file.", "Kein Programm in der Zip-Datei gefunden."));
                        string hedef = Path.Combine(klasor, g.Name);
                        if (string.Equals(hedef, exe, StringComparison.OrdinalIgnoreCase))
                            hedef = Path.Combine(klasor, Path.GetFileNameWithoutExtension(g.Name) + "_yeni.exe");
                        string gecici = hedef + ".indiriliyor";
                        using (var es = g.Open())
                        using (var fs = File.Create(gecici)) es.CopyTo(fs);
                        if (File.Exists(hedef)) File.Delete(hedef);
                        File.Move(gecici, hedef);
                        yeniExe = hedef;
                    }
                }
                catch (Exception ex) { hata = ex.Message; }
                try { f.BeginInvoke((Action)(() => Bitti(f, lnk, eskiYazi, yeniExe, hata, exe, mesgul, baslik, mesgulYazi))); } catch { }
            }) { IsBackground = true }.Start();
        }

        static void Bitti(Form f, Control lnk, string eskiYazi, string yeniExe, string hata, string exe, Func<bool> mesgul, string baslik, string mesgulYazi)
        {
            indiriliyor = false;
            if (!lnk.IsDisposed) { lnk.Text = eskiYazi; lnk.Enabled = true; }
            if (yeniExe == null)
            {
                if (MessageBox.Show(f, Dil.T("Yeni sürüm indirilemedi:\n", "The new version could not be downloaded:\n", "Die neue Version konnte nicht geladen werden:\n") + hata +
                        Dil.T("\n\nSürüm sayfası tarayıcıda açılsın mı?", "\n\nOpen the release page in the browser?", "\n\nRelease-Seite im Browser öffnen?"),
                        baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes) SayfayiAc();
                return;
            }
            if (mesgul != null && mesgul())
            {
                MessageBox.Show(f, mesgulYazi + "\n\n" + Dil.T("Yeni sürüm indirildi: ", "The new version was downloaded: ", "Die neue Version wurde geladen: ") + yeniExe,
                    baslik, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try { Process.Start(new ProcessStartInfo(yeniExe, "--eskisini-sil \"" + exe + "\"") { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(yeniExe) }); }
            catch (Exception ex)
            {
                MessageBox.Show(f, Dil.T("Yeni sürüm açılamadı:\n", "The new version could not be started:\n", "Die neue Version konnte nicht gestartet werden:\n") + ex.Message + "\n\n" + yeniExe,
                    baslik, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Application.Exit();
        }
    }

    static class Program
    {
        public static bool Yeniden;
        public static bool Acilista;  // Windows açılışında saatin yanında başlanacak
        public static Point? SonKonum;
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main()
        {
            { var ar = Environment.GetCommandLineArgs(); if (ar.Length > 2 && ar[1] == "--ekran") { Environment.Exit(EkranGoruntusu(ar.Skip(1).ToArray())); return; } }
            if (Environment.GetCommandLineArgs().Contains("--selftest")) { Environment.Exit(KisayolTesti()); return; }
            Dil.Yukle(AnaForm.AyarDosyasi);
            if (!IsAdmin())
            {
                try { Process.Start(new ProcessStartInfo(Application.ExecutablePath) { UseShellExecute = true, Verb = "runas" }); }
                catch
                {
                    MessageBox.Show(Dil.T("Bu program ağ kartı ayarlarını değiştirebilmek için yönetici izni ister.\n\nLütfen açılan pencerede \"Evet\"e tıklayın.",
                                          "This program needs administrator rights to change network card settings.\n\nPlease click \"Yes\" in the window that opens.",
                                          "Dieses Programm benötigt Administratorrechte, um Netzwerkeinstellungen zu ändern.\n\nBitte klicken Sie im folgenden Fenster auf \"Ja\"."),
                        AnaForm.Baslik, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                return;
            }
            try { if (Environment.OSVersion.Version.Major >= 6) SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            if (!TekKopya()) return;
            Tema.Yukle(AnaForm.AyarDosyasi);
            Guncelleme.EskiyiSil();
            new Thread(WindowsBaslat.Duzelt) { IsBackground = true }.Start();
            Acilista = Tema.AcilisTepsi && Environment.GetCommandLineArgs().Contains(WindowsBaslat.Arg);
            do { Yeniden = false; Application.Run(new AnaForm()); } while (Yeniden);
        }

        // İkinci kopya açılmaz: açık olan programa "pencereni göster" denir
        internal static EventWaitHandle Goster;
        const string GosterAdi = "TechnoscopeDHCP.Goster";
        internal static bool TekKopya()
        {
            // Güncellemede eski program kapanırken yenisi açılır: eskisinin çıkması birkaç saniye beklenir
            int deneme = Environment.GetCommandLineArgs().Contains("--eskisini-sil") ? 60 : 1;
            while (true)
            {
                bool yeni;
                var h = new EventWaitHandle(false, EventResetMode.AutoReset, GosterAdi, out yeni);
                if (yeni) { Goster = h; return true; }
                if (--deneme <= 0) { h.Set(); h.Close(); return false; }
                h.Close();
                Thread.Sleep(250);
            }
        }

        // Derleme sırasında çalışır (--selftest): kısayol açılıyor mu, güncellemeden sonra yeni exe'ye dönüyor mu, sürüm sorgusu çalışıyor mu
        static int KisayolTesti()
        {
            string yol = null;
            try
            {
                string exe = Path.GetFullPath(Application.ExecutablePath), yeni = Path.Combine(Path.GetDirectoryName(exe), "Technoscope_DHCP_Server_v99.0.exe");
                yol = Guncelleme.MasaustuKisayolu();
                if (!string.Equals(KisayolHedefi(yol), exe, StringComparison.OrdinalIgnoreCase)) return 2;
                var t = new Thread(() => Guncelleme.KisayollariDuzelt(exe, yeni));
                t.Start(); t.Join();
                if (!string.Equals(KisayolHedefi(yol), yeni, StringComparison.OrdinalIgnoreCase)) return 3;
            }
            catch { return 1; }
            finally { try { if (yol != null) File.Delete(yol); } catch { } }
            string klasor = Path.Combine(Path.GetTempPath(), "technoscope-dhcp-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(klasor);
                File.WriteAllText(Path.Combine(klasor, Guncelleme.EskiKisayolAdi + ".lnk"), "x");
                Guncelleme.KisayoluAdlandir(klasor);
                var l = Directory.GetFiles(klasor);
                if (l.Length != 1 || Path.GetFileName(l[0]) != "DHCP.lnk") return 4;
                // ikinci kopya açılmamalı
                if (!TekKopya() || TekKopya() || !Goster.WaitOne(0)) return 5;
                int sonuc = TepsiTesti();
                if (sonuc != 0) return sonuc;
                sonuc = AcilisTesti();
                if (sonuc != 0) return sonuc;
            }
            catch { return 1; }
            finally { try { Directory.Delete(klasor, true); } catch { } }
            try { Guncelleme.Bak(); return 0; } catch { return 10; } // 10: GitHub'a ulaşılamadı
        }

        // Kutu işaretliyken çarpı pencereyi saklar, işaretsizken programı kapatır
        static int TepsiTesti()
        {
            using (var f = new AnaForm())
            {
                Tema.Tepsi = true;
                f.Show(); Application.DoEvents();
                if (f.Text != AnaForm.KisaAd) return 6;
                f.Close(); Application.DoEvents();
                if (f.IsDisposed || f.Visible) return 7;
                Goster.Set();
                for (int i = 0; i < 40 && !f.Visible; i++) { Application.DoEvents(); Thread.Sleep(50); }
                if (!f.Visible) return 8;
                Tema.Tepsi = false;
                f.Close(); Application.DoEvents();
                return f.IsDisposed ? 0 : 9;
            }
        }

        // Zamanlanmış görev kuruluyor/kaldırılıyor mu; açılışta pencere gizli mi başlıyor
        static int AcilisTesti()
        {
            WindowsBaslat.Gorev = "Technoscope DHCP sinama";
            try
            {
                WindowsBaslat.Ayarla(true);
                var sb = new StringBuilder();
                if (Ag.Calistir("schtasks.exe", "/query /tn \"" + WindowsBaslat.Gorev + "\" /xml", sb) != 0) return 11;
                string x = sb.ToString();
                if (x.IndexOf(Path.GetFileName(Application.ExecutablePath), StringComparison.OrdinalIgnoreCase) < 0 || !x.Contains(WindowsBaslat.Arg) || !x.Contains("HighestAvailable")) return 12;
                WindowsBaslat.Ayarla(false);
                if (WindowsBaslat.Acik) return 13;
            }
            finally { try { WindowsBaslat.Ayarla(false); } catch { } }
            using (var f = new AnaForm())
            {
                Acilista = true;
                f.Show(); Application.DoEvents();
                if (f.Visible) return 14;
                Goster.Set();
                for (int i = 0; i < 40 && !f.Visible; i++) { Application.DoEvents(); Thread.Sleep(50); }
                if (!f.Visible) return 15;
                f.Close(); Application.DoEvents();
                return f.IsDisposed ? 0 : 16;
            }
        }

        static string KisayolHedefi(string yol)
        {
            var t = Type.GetTypeFromProgID("WScript.Shell");
            object k = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, Activator.CreateInstance(t), new object[] { yol });
            return k.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, k, null) as string;
        }

        // Web sitesi için örnek verili ekran görüntüsü:  --ekran dosya.png tr|en|de acik|koyu
        static int EkranGoruntusu(string[] a)
        {
            try
            {
                Dil.K = Math.Max(0, Array.IndexOf(Dil.Kodlar, a.Length > 2 ? a[2] : "tr"));
                Tema.Koyu = a.Length > 3 && a[3] == "koyu";
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                using (var f = new AnaForm { StartPosition = FormStartPosition.Manual, Location = new Point(0, 0), ShowInTaskbar = false })
                {
                    f.Show();
                    for (int i = 0; i < 30; i++) { Application.DoEvents(); Thread.Sleep(20); }
                    f.DemoGoster();
                    for (int i = 0; i < 10; i++) { Application.DoEvents(); Thread.Sleep(20); }
                    f.Refresh(); Application.DoEvents();
                    using (var tum = new Bitmap(f.Width, f.Height))
                    {
                        f.DrawToBitmap(tum, new Rectangle(Point.Empty, f.Size));
                        var ic = f.PointToScreen(Point.Empty);
                        var kayma = new Point(ic.X - f.Left, ic.Y - f.Top);
                        using (var b = tum.Clone(new Rectangle(kayma, f.ClientSize), tum.PixelFormat))
                            b.Save(a[1], System.Drawing.Imaging.ImageFormat.Png);
                    }
                    f.Close();
                }
                return 0;
            }
            catch (Exception ex) { Console.WriteLine(ex); return 1; }
        }

        static bool IsAdmin()
        {
            try { return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator); }
            catch { return false; }
        }
    }

    // Windows yardımcıları: ARP sorgusu ve komut çalıştırma
    static class Ag
    {
        [DllImport("iphlpapi.dll", ExactSpelling = true)]
        static extern int SendARP(uint destIp, uint srcIp, byte[] macAddr, ref int physicalAddrLen);

        public static string Sorgula(IPAddress hedef)
        {
            try
            {
                var mac = new byte[6]; int len = 6;
                uint dst = BitConverter.ToUInt32(hedef.GetAddressBytes(), 0);
                if (SendARP(dst, 0, mac, ref len) == 0 && len > 0)
                    return string.Join(":", mac.Take(len).Select(x => x.ToString("X2")));
            }
            catch { }
            return null;
        }

        public static int Calistir(string exe, string args, StringBuilder sb)
        {
            try
            {
                var psi = new ProcessStartInfo(exe, args)
                {
                    UseShellExecute = false, CreateNoWindow = true,
                    RedirectStandardOutput = true, RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.GetEncoding(857)
                };
                using (var p = Process.Start(psi))
                {
                    string o = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
                    p.WaitForExit(30000);
                    if (sb != null) sb.AppendLine(o.Trim());
                    return p.ExitCode;
                }
            }
            catch (Exception ex) { if (sb != null) sb.AppendLine(ex.Message); return -1; }
        }

        public static uint Say(IPAddress a) { var b = a.GetAddressBytes(); return ((uint)b[0] << 24) | ((uint)b[1] << 16) | ((uint)b[2] << 8) | b[3]; }
        public static IPAddress Adr(uint v) { return new IPAddress(new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v }); }

        public static bool V4(string s, out IPAddress a)
        {
            a = null;
            s = (s ?? "").Trim();
            if (s.Split(new[] { '.' }).Length != 4) return false;
            return IPAddress.TryParse(s, out a) && a.AddressFamily == AddressFamily.InterNetwork;
        }
    }

    // ================= DHCP motoru =================
    class DhcpKira
    {
        public IPAddress Ip; public string Mac = ""; public string Ad = ""; public DateTime Bitis; public bool Teklif;
    }

    class DhcpSunucu
    {
        public IPAddress Sunucu, Mask, Gateway;
        public IPAddress Dns;   // seçenek 6 (ör. Technoscope DNS Sunucusu)
        public string Alan;     // seçenek 15, ör. "yayin"
        public uint Bas, Bit;
        public TimeSpan Sure = TimeSpan.FromDays(1);
        public bool Suresiz; // kira süresi sınırsız
        // Adreste statik bir cihaz var mı (ARP)? Test için değiştirilebilir.
        public Func<IPAddress, bool> Mesgul = a => Ag.Sorgula(a) != null;
        public event Action<string> Log;
        public event Action Degisti;
        public event Action<string> YabanciSunucu;
        public static bool HerYeriDinle; // sadece test için
        readonly object kilit = new object();
        readonly Dictionary<string, DhcpKira> kiralar = new Dictionary<string, DhcpKira>();
        readonly Dictionary<uint, DateTime> mesgulAdresler = new Dictionary<uint, DateTime>();
        UdpClient sock, kontrol;
        volatile bool calisiyor;

        public List<DhcpKira> Kiralar()
        {
            lock (kilit)
                return kiralar.Values.Where(k => !k.Teklif).Select(k => new DhcpKira { Ip = k.Ip, Mac = k.Mac, Ad = k.Ad, Bitis = k.Bitis }).OrderBy(k => Ag.Say(k.Ip)).ToList();
        }

        void Yaz(string s) { var h = Log; if (h != null) h(s); }
        void Bildir() { KiralariPaylas(); var h = Degisti; if (h != null) h(); }

        // Kiraları Technoscope DNS Sunucusu için ortak dosyaya yaz (DNS bu isimleri kendiliğinden ekler)
        public static string KiraDosyasi = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Technoscope", "DhcpKiralar.txt");
        static readonly List<DhcpSunucu> calisanlar = new List<DhcpSunucu>();
        static readonly object dosyaKilit = new object();
        static void KiralariPaylas()
        {
            try
            {
                List<DhcpKira> hepsi;
                lock (calisanlar) hepsi = calisanlar.SelectMany(x => x.Kiralar()).ToList();
                var l = new List<string> { "# Technoscope DHCP Server · ip|mac|ad|bitis · Technoscope DNS Server okur" };
                foreach (var k in hepsi)
                    l.Add(k.Ip + "|" + k.Mac + "|" + (k.Ad ?? "").Replace("|", " ") + "|" + (k.Bitis == DateTime.MaxValue ? "suresiz" : k.Bitis.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", System.Globalization.CultureInfo.InvariantCulture)));
                lock (dosyaKilit)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(KiraDosyasi));
                    string gecici = KiraDosyasi + ".tmp";
                    File.WriteAllLines(gecici, l, new UTF8Encoding(false));
                    if (File.Exists(KiraDosyasi)) File.Replace(gecici, KiraDosyasi, null); else File.Move(gecici, KiraDosyasi);
                }
            }
            catch { }
        }

        public void Baslat()
        {
            sock = new UdpClient();
            sock.EnableBroadcast = true;
            try { sock.Client.IOControl(-1744830452, new byte[] { 0 }, null); } catch { } // Windows: ICMP hatası okumayı bozmasın
            sock.Client.Bind(new IPEndPoint(HerYeriDinle ? IPAddress.Any : Sunucu, 67));
            calisiyor = true;
            lock (calisanlar) calisanlar.Add(this);
            KiralariPaylas();
            new Thread(Dongu) { IsBackground = true }.Start();
            try
            {
                kontrol = new UdpClient();
                kontrol.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                kontrol.Client.Bind(new IPEndPoint(HerYeriDinle ? IPAddress.Any : Sunucu, 68));
                new Thread(KontrolDongu) { IsBackground = true }.Start();
            }
            catch { kontrol = null; Yaz(Dil.T("Not: başka sunucuları sürekli izleme açılamadı.", "Note: continuous watch for other servers could not be started.", "Hinweis: Dauerüberwachung anderer Server nicht möglich.")); }
            Yaz(Dil.T("Sunucu başladı: ", "Server started: ", "Server gestartet: ") + Ag.Adr(Bas) + " – " + Ag.Adr(Bit));
        }

        public void Durdur()
        {
            calisiyor = false;
            try { if (sock != null) sock.Close(); } catch { }
            try { if (kontrol != null) kontrol.Close(); } catch { }
            lock (calisanlar) calisanlar.Remove(this);
            KiralariPaylas();
        }

        void Dongu()
        {
            while (calisiyor)
            {
                var uc = new IPEndPoint(IPAddress.Any, 0);
                byte[] p;
                try { p = sock.Receive(ref uc); } catch { if (!calisiyor) break; continue; }
                try
                {
                    IPEndPoint hedef;
                    var r = Isle(p, out hedef);
                    if (r != null && hedef != null) sock.Send(r, r.Length, hedef);
                }
                catch (Exception ex) { Yaz(Dil.T("Hata: ", "Error: ", "Fehler: ") + ex.Message); }
            }
        }

        // Başka bir sunucunun cevaplarını (68 numaralı port) izle
        void KontrolDongu()
        {
            while (calisiyor)
            {
                var uc = new IPEndPoint(IPAddress.Any, 0);
                byte[] p;
                try { p = kontrol.Receive(ref uc); } catch { if (!calisiyor) break; continue; }
                Dictionary<byte, byte[]> o;
                if (p.Length < 240 || p[0] != 2 || !Ayristir(p, out o)) continue;
                byte[] sid;
                if (o.TryGetValue(54, out sid) && sid.Length == 4 && !new IPAddress(sid).Equals(Sunucu))
                {
                    var h = YabanciSunucu; if (h != null) h(new IPAddress(sid).ToString());
                }
            }
        }

        internal static bool Ayristir(byte[] p, out Dictionary<byte, byte[]> o)
        {
            o = new Dictionary<byte, byte[]>();
            if (p.Length < 240 || p[236] != 99 || p[237] != 130 || p[238] != 83 || p[239] != 99) return false;
            int i = 240;
            while (i < p.Length)
            {
                byte k = p[i++];
                if (k == 0) continue;
                if (k == 255 || i >= p.Length) break;
                int l = p[i++];
                if (i + l > p.Length) break;
                var v = new byte[l]; Array.Copy(p, i, v, 0, l); o[k] = v; i += l;
            }
            return true;
        }

        bool Havuzda(IPAddress a)
        {
            uint v = Ag.Say(a);
            return v >= Bas && v <= Bit && !a.Equals(Sunucu) && (Gateway == null || !a.Equals(Gateway));
        }
        bool AyniAgda(IPAddress a) { return (Ag.Say(a) & Ag.Say(Mask)) == (Ag.Say(Sunucu) & Ag.Say(Mask)); }
        bool BaskasindaMi(IPAddress a, string mac) { return kiralar.Values.Any(k => k.Mac != mac && k.Ip.Equals(a)); }
        static IPEndPoint Yayin() { return new IPEndPoint(IPAddress.Broadcast, 68); }

        bool MesgulMu(IPAddress a)
        {
            uint v = Ag.Say(a); DateTime t;
            if (mesgulAdresler.TryGetValue(v, out t) && DateTime.Now - t < TimeSpan.FromMinutes(10)) return true;
            if (Mesgul(a))
            {
                mesgulAdresler[v] = DateTime.Now;
                Yaz(a + Dil.T(" başka bir cihazda (statik), atlandı", " is used by another device (static), skipped", " von anderem Gerät belegt (statisch), übersprungen"));
                return true;
            }
            return false;
        }

        IPAddress AdresSec(string mac, IPAddress istenen)
        {
            DhcpKira k;
            if (kiralar.TryGetValue(mac, out k) && Havuzda(k.Ip)) return k.Ip;
            if (istenen != null && Havuzda(istenen) && !BaskasindaMi(istenen, mac) && !MesgulMu(istenen)) return istenen;
            for (uint v = Bas; v <= Bit && v >= Bas; v++)
            {
                var a = Ag.Adr(v);
                if (!Havuzda(a) || BaskasindaMi(a, mac) || MesgulMu(a)) continue;
                return a;
            }
            return null;
        }

        void Temizle()
        {
            foreach (var m in kiralar.Where(x => x.Value.Bitis < DateTime.Now).Select(x => x.Key).ToList()) kiralar.Remove(m);
        }

        void AdBul(DhcpKira k)
        {
            if (k.Ad != "") return;
            var ip = k.Ip;
            Task.Run(() =>
            {
                Thread.Sleep(4000);
                string n = CihazBilgi.Ad(ip);
                if (string.IsNullOrEmpty(n)) return;
                lock (kilit) { if (k.Ad == "") k.Ad = n; }
                Bildir();
            });
        }

        static void Ekle32(List<byte> r, byte kod, uint v)
        {
            r.Add(kod); r.Add(4); r.Add((byte)(v >> 24)); r.Add((byte)(v >> 16)); r.Add((byte)(v >> 8)); r.Add((byte)v);
        }

        byte[] Cevap(byte[] q, int tip, IPAddress yi, bool kira, IPAddress ci)
        {
            var r = new List<byte>(new byte[236]);
            r[0] = 2; r[1] = q[1]; r[2] = q[2];
            for (int i = 4; i < 8; i++) r[i] = q[i];
            r[10] = q[10]; r[11] = q[11];
            if (ci != null) { var c = ci.GetAddressBytes(); for (int i = 0; i < 4; i++) r[12 + i] = c[i]; }
            var y = yi.GetAddressBytes(); for (int i = 0; i < 4; i++) r[16 + i] = y[i];
            for (int i = 28; i < 44; i++) r[i] = q[i];
            r.AddRange(new byte[] { 99, 130, 83, 99, 53, 1, (byte)tip, 54, 4 });
            r.AddRange(Sunucu.GetAddressBytes());
            if (tip != 6)
            {
                r.Add(1); r.Add(4); r.AddRange(Mask.GetAddressBytes());
                if (Gateway != null) { r.Add(3); r.Add(4); r.AddRange(Gateway.GetAddressBytes()); }
                if (Dns != null) { r.Add(6); r.Add(4); r.AddRange(Dns.GetAddressBytes()); }
                if (!string.IsNullOrEmpty(Alan)) { var a = Encoding.ASCII.GetBytes(Alan); r.Add(15); r.Add((byte)a.Length); r.AddRange(a); }
                if (kira)
                {
                    if (Suresiz) Ekle32(r, 51, 0xFFFFFFFFu); // RFC 2131: sonsuz kira
                    else { uint s = (uint)Sure.TotalSeconds; Ekle32(r, 51, s); Ekle32(r, 58, s / 2); Ekle32(r, 59, s / 8 * 7); }
                }
            }
            r.Add(255);
            while (r.Count < 300) r.Add(0);
            return r.ToArray();
        }

        public byte[] Isle(byte[] p, out IPEndPoint hedef)
        {
            hedef = null;
            Dictionary<byte, byte[]> o;
            if (p.Length < 240 || p[0] != 1 || !Ayristir(p, out o)) return null;
            byte[] t, tmp;
            if (!o.TryGetValue(53, out t) || t.Length != 1) return null;
            if (p[24] != 0 || p[25] != 0 || p[26] != 0 || p[27] != 0) return null; // relay desteklenmiyor
            int tip = t[0];
            string mac = BitConverter.ToString(p, 28, 6).Replace("-", ":");
            string ad = o.TryGetValue(12, out tmp) ? Encoding.ASCII.GetString(tmp).Trim(new[] { '\0', ' ' }) : "";
            var ciaddr = new IPAddress(new[] { p[12], p[13], p[14], p[15] });
            bool ciVar = !ciaddr.Equals(IPAddress.Any);
            IPAddress istenen = o.TryGetValue(50, out tmp) && tmp.Length == 4 ? new IPAddress(tmp) : null;
            IPAddress sid = o.TryGetValue(54, out tmp) && tmp.Length == 4 ? new IPAddress(tmp) : null;

            lock (kilit)
            {
                Temizle();
                if (tip == 1) // DISCOVER → OFFER
                {
                    var ip = AdresSec(mac, istenen);
                    if (ip == null) { Yaz(Dil.T("Dağıtılacak boş adres kalmadı (", "No free address left (", "Keine freie Adresse mehr (") + mac + ")"); return null; }
                    DhcpKira k;
                    if (!kiralar.TryGetValue(mac, out k) || !k.Ip.Equals(ip))
                    {
                        k = new DhcpKira { Ip = ip, Mac = mac, Teklif = true, Bitis = DateTime.Now.AddSeconds(60) };
                        kiralar[mac] = k;
                    }
                    if (ad != "") k.Ad = ad;
                    hedef = Yayin();
                    return Cevap(p, 2, ip, true, null);
                }
                if (tip == 3) // REQUEST → ACK / NAK
                {
                    if (sid != null && !sid.Equals(Sunucu))
                    {
                        DhcpKira k0;
                        if (kiralar.TryGetValue(mac, out k0) && k0.Teklif) kiralar.Remove(mac);
                        var h = YabanciSunucu; if (h != null) h(sid.ToString());
                        return null;
                    }
                    var ip = istenen ?? (ciVar ? ciaddr : null);
                    if (ip == null) return null;
                    if (Havuzda(ip) && !BaskasindaMi(ip, mac))
                    {
                        DhcpKira k;
                        if (!kiralar.TryGetValue(mac, out k) || !k.Ip.Equals(ip)) { k = new DhcpKira { Ip = ip, Mac = mac }; kiralar[mac] = k; }
                        bool yeni = k.Teklif || k.Bitis == default(DateTime);
                        k.Teklif = false; k.Bitis = Suresiz ? DateTime.MaxValue : DateTime.Now + Sure;
                        if (ad != "") k.Ad = ad;
                        if (yeni) Yaz(ip + Dil.T(" verildi → ", " given to → ", " vergeben an → ") + (k.Ad != "" ? k.Ad + " " : "") + "(" + mac + ")");
                        hedef = ciVar ? new IPEndPoint(ciaddr, 68) : Yayin();
                        Bildir();
                        AdBul(k);
                        return Cevap(p, 5, ip, true, ciVar ? ciaddr : null);
                    }
                    if (sid != null || AyniAgda(ip))
                    {
                        Yaz(mac + " " + ip + Dil.T(" adresini istedi, reddedildi", " was requested, refused", " angefragt, abgelehnt"));
                        hedef = Yayin();
                        return Cevap(p, 6, IPAddress.Any, false, null);
                    }
                    return null;
                }
                if (tip == 4) // DECLINE: adres başka cihazda çıktı
                {
                    if (istenen != null) mesgulAdresler[Ag.Say(istenen)] = DateTime.Now;
                    kiralar.Remove(mac);
                    Yaz(mac + Dil.T(" adresi kullanamadı (", " could not use the address (", " konnte die Adresse nicht nutzen (") + istenen + ")");
                    Bildir();
                    return null;
                }
                if (tip == 7) // RELEASE
                {
                    DhcpKira k;
                    if (kiralar.TryGetValue(mac, out k) && k.Ip.Equals(ciaddr))
                    {
                        kiralar.Remove(mac);
                        Yaz(ciaddr + Dil.T(" bırakıldı", " released", " freigegeben"));
                        Bildir();
                    }
                    return null;
                }
                if (tip == 8 && ciVar) // INFORM
                {
                    hedef = new IPEndPoint(ciaddr, 68);
                    return Cevap(p, 5, IPAddress.Any, false, ciaddr);
                }
            }
            return null;
        }

        // Ağda başka bir DHCP sunucusu var mı? (DISCOVER gönderip birkaç saniye cevap bekler)
        public static string BaskaSunucuBul(IPAddress kart, int ms, out bool bakildi)
        {
            bakildi = false;
            try
            {
                using (var u = new UdpClient())
                {
                    u.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                    u.EnableBroadcast = true;
                    u.Client.Bind(new IPEndPoint(HerYeriDinle ? IPAddress.Any : kart, 68));
                    var rnd = new Random();
                    var q = new byte[300];
                    q[0] = 1; q[1] = 1; q[2] = 6;
                    var x = new byte[4]; rnd.NextBytes(x); Array.Copy(x, 0, q, 4, 4);
                    q[10] = 0x80;
                    var m = new byte[3]; rnd.NextBytes(m);
                    q[28] = 0x02; q[29] = 0x54; q[30] = 0x53; q[31] = m[0]; q[32] = m[1]; q[33] = m[2];
                    q[236] = 99; q[237] = 130; q[238] = 83; q[239] = 99; q[240] = 53; q[241] = 1; q[242] = 1; q[243] = 255;
                    u.Send(q, q.Length, new IPEndPoint(IPAddress.Broadcast, 67));
                    bakildi = true;
                    var son = DateTime.Now.AddMilliseconds(ms);
                    while (DateTime.Now < son)
                    {
                        u.Client.ReceiveTimeout = Math.Max(100, (int)(son - DateTime.Now).TotalMilliseconds);
                        var uc = new IPEndPoint(IPAddress.Any, 0);
                        byte[] c;
                        try { c = u.Receive(ref uc); } catch (SocketException) { break; }
                        Dictionary<byte, byte[]> o;
                        if (c.Length < 240 || c[0] != 2 || !Ayristir(c, out o)) continue;
                        byte[] s;
                        return o.TryGetValue(54, out s) && s.Length == 4 ? new IPAddress(s).ToString() : uc.Address.ToString();
                    }
                }
            }
            catch { }
            return null;
        }
    }

    // ================= Bir ağ için sekme =================
    class DhcpPanel : UserControl
    {
        static readonly Color Mavi = Tema.Mavi;
        static Color Kirmizi { get { return Tema.Kirmizi; } }
        static Color Yesil { get { return Tema.Yesil; } }
        static Color Metin { get { return Tema.Metin; } }
        public string Ad;                     // "Control" (4. sekmede değiştirilebilir)
        public readonly string Blok;          // "172.21.10."
        public readonly bool AdDegisir;
        public Action AdDegisti;
        public readonly int No;
        public readonly bool GatewayVarsayilan;
        public DhcpSunucu Srv;
        public Func<DhcpPanel, NetworkInterface, bool> KartBaskaSekmede; // aynı kart iki sekmede çalışmasın
        public Action CalismaDegisti;
        public Action<bool> KuralGerekli;

        ComboBox cmbKart, cmbSure;
        TextBox txtSunucu, txtBas, txtBit, txtGw, txtLog, txtAd, txtDns, txtAlan;
        ComboBox cmbMask;
        CheckBox chkGw, chkDns;
        Button btnBaslat, btnYenile, btnVarsayilan, btnExcel;
        Label lblKart, lblDurum;
        ListView lv;
        bool yukleniyor;

        public DhcpPanel(int no, string ad, string blok, bool gwVarsayilan, bool adDegisir, Font f)
        {
            No = no; Ad = ad; Blok = blok; GatewayVarsayilan = gwVarsayilan; AdDegisir = adDegisir;
            Font = f; ForeColor = Metin; BackColor = Tema.Yuzey;
            Size = new Size(672, 528);

            int y = 12;
            Func<string, Label> etiket = s => { var l = new Label { Text = s, Location = new Point(12, y + 3), AutoSize = true }; Controls.Add(l); return l; };
            etiket(Dil.T("Ağ kartı", "Network card", "Netzwerkkarte"));
            cmbKart = new ComboBox { Location = new Point(190, y), Size = new Size(360, 26), DropDownStyle = ComboBoxStyle.DropDownList };
            cmbKart.SelectedIndexChanged += (o, e) => { KartBilgisi(); if (!yukleniyor) AlanlariOner(); };
            Controls.Add(cmbKart);
            btnYenile = new Button { Text = Dil.T("Yenile", "Refresh", "Aktualisieren"), Location = new Point(558, y - 1), Size = new Size(108, 28), FlatStyle = FlatStyle.System };
            btnYenile.Click += (o, e) => KartlariYukle(SeciliId());
            Controls.Add(btnYenile);
            y += 32;
            lblKart = new Label { Location = new Point(12, y), Size = new Size(654, 22), Font = new Font(f, FontStyle.Bold) };
            Controls.Add(lblKart);

            y += 30; etiket(Dil.T("Bu bilgisayarın adresi", "This computer's address", "Adresse dieses Computers"));
            txtSunucu = new TextBox { Location = new Point(190, y), Size = new Size(140, 26) }; Controls.Add(txtSunucu);
            btnVarsayilan = new Button { Text = Dil.T("Varsayılan ayarlar", "Default settings", "Standardwerte"), Location = new Point(508, y - 1), Size = new Size(158, 28), FlatStyle = FlatStyle.System };
            btnVarsayilan.Click += (o, e) => Varsayilan();
            Controls.Add(btnVarsayilan);
            y += 34; etiket(Dil.T("Dağıtılacak aralık", "Address range", "Adressbereich"));
            txtBas = new TextBox { Location = new Point(190, y), Size = new Size(140, 26) }; Controls.Add(txtBas);
            Controls.Add(new Label { Text = "–", Location = new Point(336, y + 3), AutoSize = true });
            txtBit = new TextBox { Location = new Point(354, y), Size = new Size(140, 26) }; Controls.Add(txtBit);
            y += 34; etiket(Dil.T("Subnet mask", "Subnet mask", "Subnetzmaske"));
            cmbMask = new ComboBox { Location = new Point(190, y), Size = new Size(304, 26), DropDownStyle = ComboBoxStyle.DropDownList };
            foreach (int pr in new[] { 8, 16, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30 }) cmbMask.Items.Add(new MaskItem(pr));
            Controls.Add(cmbMask);
            y += 34;
            chkGw = new CheckBox { Text = Dil.T("Gateway ver", "Give gateway", "Gateway vergeben"), Location = new Point(12, y + 2), AutoSize = true };
            Controls.Add(chkGw);
            txtGw = new TextBox { Location = new Point(190, y), Size = new Size(140, 26) }; Controls.Add(txtGw);
            chkGw.CheckedChanged += (o, e) => txtGw.Enabled = chkGw.Checked && Srv == null;
            y += 34;
            chkDns = new CheckBox { Text = Dil.T("DNS sunucusu ver", "Give DNS server", "DNS-Server vergeben"), Location = new Point(12, y + 2), AutoSize = true };
            Controls.Add(chkDns);
            txtDns = new TextBox { Location = new Point(190, y), Size = new Size(140, 26) }; Controls.Add(txtDns);
            Controls.Add(new Label { Text = Dil.T("Alan adı", "Domain", "Domäne"), Location = new Point(360, y + 3), AutoSize = true });
            txtAlan = new TextBox { Location = new Point(450, y), Size = new Size(216, 26), Text = "yayin", MaxLength = 63 }; Controls.Add(txtAlan);
            chkDns.CheckedChanged += (o, e) => txtDns.Enabled = txtAlan.Enabled = chkDns.Checked && Srv == null;
            txtDns.Enabled = txtAlan.Enabled = false;
            var ipucuDns = new ToolTip();
            string dnsNot = Dil.T("Cihazlara DNS sunucusu (seçenek 6) ve alan adı (seçenek 15) verilir. Adres boşsa bu bilgisayarın adresi kullanılır; Technoscope DNS Server aynı bilgisayarda çalışıyorsa böyle bırakın.",
                                  "Devices get a DNS server (option 6) and a domain (option 15). If the address is empty, this computer's address is used; leave it so when Technoscope DNS Server runs on this PC.",
                                  "Geräte erhalten einen DNS-Server (Option 6) und eine Domäne (Option 15). Ist die Adresse leer, wird die Adresse dieses Computers verwendet; so lassen, wenn der Technoscope DNS Server auf diesem PC läuft.");
            ipucuDns.SetToolTip(chkDns, dnsNot); ipucuDns.SetToolTip(txtDns, dnsNot); ipucuDns.SetToolTip(txtAlan, dnsNot);
            y += 34; etiket(Dil.T("Kira süresi", "Lease time", "Lease-Dauer"));
            cmbSure = new ComboBox { Location = new Point(190, y), Size = new Size(140, 26), DropDownStyle = ComboBoxStyle.DropDownList };
            cmbSure.Items.AddRange(new object[] { Dil.T("1 saat", "1 hour", "1 Stunde"), Dil.T("12 saat", "12 hours", "12 Stunden"), Dil.T("1 gün", "1 day", "1 Tag"), Dil.T("7 gün", "7 days", "7 Tage"), Dil.T("Süresiz", "Unlimited", "Unbegrenzt") });
            cmbSure.SelectedIndex = 2;
            Controls.Add(cmbSure);
            if (AdDegisir)
            {
                Controls.Add(new Label { Text = Dil.T("Sekme adı", "Tab name", "Tab-Name"), Location = new Point(360, y + 3), AutoSize = true });
                txtAd = new TextBox { Location = new Point(450, y), Size = new Size(216, 26), Text = Ad, MaxLength = 24 };
                txtAd.TextChanged += (o, e) =>
                {
                    string a = txtAd.Text.Trim();
                    Ad = a == "" ? Dil.T("Genel", "General", "Allgemein") : a;
                    if (AdDegisti != null) AdDegisti();
                };
                Controls.Add(txtAd);
            }

            y += 42;
            btnBaslat = new Button { Text = Dil.T("Başlat", "Start", "Starten"), Location = new Point(12, y), Size = new Size(170, 38), BackColor = Mavi, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI Semibold", 10.5f), Tag = "sabit" };
            btnBaslat.FlatAppearance.BorderSize = 0;
            btnBaslat.Click += (o, e) => BaslatDurdur();
            Controls.Add(btnBaslat);
            lblDurum = new Label { Location = new Point(194, y - 2), Size = new Size(472, 44) };
            Controls.Add(lblDurum);

            y += 50;
            Controls.Add(new Label { Text = Dil.T("Adres alan cihazlar", "Devices with an address", "Geräte mit Adresse"), Location = new Point(12, y), AutoSize = true, Font = new Font(f, FontStyle.Bold) });
            btnExcel = new Button { Text = Dil.T("Excel'e aktar", "Export to Excel", "Excel-Export"), Location = new Point(530, y - 6), Size = new Size(136, 27), FlatStyle = FlatStyle.System };
            btnExcel.Click += (o, e) => ExceleAktar();
            Controls.Add(btnExcel);
            y += 22;
            lv = new ListView { View = View.Details, FullRowSelect = true, Location = new Point(12, y), Size = new Size(654, 118) };
            lv.Columns.Add(Dil.T("IP adresi", "IP address", "IP-Adresse"), 105);
            lv.Columns.Add(Dil.T("Cihaz adı", "Device name", "Gerätename"), 165);
            lv.Columns.Add(Dil.T("Üretici", "Manufacturer", "Hersteller"), 155);
            lv.Columns.Add("MAC", 125);
            lv.Columns.Add(Dil.T("Kira bitişi", "Lease ends", "Lease endet"), 90);
            Controls.Add(lv);
            y += 124;
            txtLog = new TextBox { Location = new Point(12, y), Size = new Size(654, 40), Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Font = new Font("Consolas", 8.5f) };
            Controls.Add(txtLog);
        }

        // ---- Ayarlar ----
        public void AyarYukle(Dictionary<string, string> a)
        {
            yukleniyor = true;
            Func<string, string, string> al = (k, d) => { string v; return a.TryGetValue(k, out v) ? v : d; };
            string kartId = al("kart", "");
            KartlariYukle(kartId);
            Varsayilan();
            txtSunucu.Text = al("sunucu", txtSunucu.Text);
            txtBas.Text = al("bas", txtBas.Text);
            txtBit.Text = al("bit", txtBit.Text);
            MaskSec(al("mask", "255.255.255.0"));
            if (AdDegisir) { string kayitliAd = al("ad", Ad); if (kayitliAd.Trim() != "") { Ad = kayitliAd; txtAd.Text = kayitliAd; } }
            txtGw.Text = al("gw", txtGw.Text);
            chkGw.Checked = al("gwvar", chkGw.Checked ? "1" : "0") == "1";
            txtDns.Text = al("dns", ""); txtAlan.Text = al("alan", "yayin");
            chkDns.Checked = al("dnsvar", "0") == "1";
            int s; if (int.TryParse(al("sure", "2"), out s) && s >= 0 && s < cmbSure.Items.Count) cmbSure.SelectedIndex = s;
            yukleniyor = false;
            KartBilgisi();
        }

        public IEnumerable<string> AyarSatirlari()
        {
            yield return "P|" + No + "|kart|" + SeciliId();
            yield return "P|" + No + "|sunucu|" + txtSunucu.Text.Trim();
            yield return "P|" + No + "|bas|" + txtBas.Text.Trim();
            yield return "P|" + No + "|bit|" + txtBit.Text.Trim();
            yield return "P|" + No + "|mask|" + (cmbMask.SelectedItem is MaskItem ? ((MaskItem)cmbMask.SelectedItem).Mask : "255.255.255.0");
            if (AdDegisir) yield return "P|" + No + "|ad|" + Ad;
            yield return "P|" + No + "|gw|" + txtGw.Text.Trim();
            yield return "P|" + No + "|gwvar|" + (chkGw.Checked ? "1" : "0");
            yield return "P|" + No + "|dns|" + txtDns.Text.Trim();
            yield return "P|" + No + "|alan|" + txtAlan.Text.Trim();
            yield return "P|" + No + "|dnsvar|" + (chkDns.Checked ? "1" : "0");
            yield return "P|" + No + "|sure|" + cmbSure.SelectedIndex;
        }

        void Varsayilan()
        {
            if (Srv != null) return;
            IPAddress ip, m; bool dh;
            txtSunucu.Text = Kart(out ip, out m, out dh) && ip.ToString().StartsWith(Blok) && !dh ? ip.ToString() : Blok + "2";
            txtBas.Text = Blok + "100";
            txtBit.Text = Blok + "199";
            MaskSec("255.255.255.0");
            txtGw.Text = Blok + "1";
            chkGw.Checked = GatewayVarsayilan;
        }

        void MaskSec(string mask)
        {
            for (int i = 0; i < cmbMask.Items.Count; i++)
                if (((MaskItem)cmbMask.Items[i]).Mask == mask.Trim()) { cmbMask.SelectedIndex = i; return; }
            for (int i = 0; i < cmbMask.Items.Count; i++)
                if (((MaskItem)cmbMask.Items[i]).Prefix == 24) cmbMask.SelectedIndex = i;
        }

        // Kart değişince: kart zaten bu bloktaysa bilgisayarın adresini kartın adresi yap
        void AlanlariOner()
        {
            if (Srv != null) return;
            IPAddress ip, m; bool dh;
            if (Kart(out ip, out m, out dh) && !dh && ip.ToString().StartsWith(Blok)) txtSunucu.Text = ip.ToString();
        }

        // ---- Kart ----
        class KartOge
        {
            public NetworkInterface Nic;
            public override string ToString()
            {
                string durum = Nic.OperationalStatus == OperationalStatus.Up ? Dil.T("bağlı", "connected", "verbunden") : Dil.T("bağlı değil", "not connected", "nicht verbunden");
                string tur = Nic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ? "Wi-Fi" : Dil.T("Kablolu", "Wired", "Kabel");
                return Nic.Name + "   (" + tur + ", " + durum + ")";
            }
        }

        public string SeciliId() { var k = cmbKart.SelectedItem as KartOge; return k != null ? k.Nic.Id : ""; }

        public void KartlariYukle(string secId)
        {
            bool eski = yukleniyor; yukleniyor = true;
            cmbKart.Items.Clear();
            var kartlar = NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.NetworkInterfaceType != NetworkInterfaceType.Loopback && n.NetworkInterfaceType != NetworkInterfaceType.Tunnel && n.Supports(NetworkInterfaceComponent.IPv4))
                .OrderBy(n => n.OperationalStatus == OperationalStatus.Up ? 0 : 1).ThenBy(n => n.Name).ToList();
            int sec = -1;
            for (int i = 0; i < kartlar.Count; i++)
            {
                cmbKart.Items.Add(new KartOge { Nic = kartlar[i] });
                if (kartlar[i].Id == secId) sec = i;
            }
            if (sec < 0)
                for (int i = 0; i < kartlar.Count && sec < 0; i++)
                {
                    var a = kartlar[i].GetIPProperties().UnicastAddresses.FirstOrDefault(u => u.Address.AddressFamily == AddressFamily.InterNetwork);
                    if (a != null && a.Address.ToString().StartsWith(Blok)) sec = i;
                }
            if (sec < 0 && kartlar.Count > 0) sec = 0;
            if (sec >= 0) cmbKart.SelectedIndex = sec;
            yukleniyor = eski;
            KartBilgisi();
        }

        public NetworkInterface Taze()
        {
            string id = SeciliId();
            return NetworkInterface.GetAllNetworkInterfaces().FirstOrDefault(n => n.Id == id);
        }

        bool Kart(out IPAddress ip, out IPAddress mask, out bool dhcp)
        {
            ip = null; mask = null; dhcp = false;
            var n = Taze();
            if (n == null) return false;
            try
            {
                var p = n.GetIPProperties();
                try { dhcp = p.GetIPv4Properties().IsDhcpEnabled; } catch { }
                var a = p.UnicastAddresses.FirstOrDefault(u => u.Address.AddressFamily == AddressFamily.InterNetwork);
                if (a == null) return false;
                ip = a.Address; mask = a.IPv4Mask;
                return mask != null;
            }
            catch { return false; }
        }

        public void KartBilgisi()
        {
            var n = Taze();
            if (n == null) { lblKart.Text = Dil.T("Ağ kartı seçin.", "Choose a network card.", "Netzwerkkarte wählen."); return; }
            IPAddress ip, m; bool dh;
            string durum = n.OperationalStatus == OperationalStatus.Up ? "" : Dil.T("  ·  kablo takılı değil", "  ·  cable not connected", "  ·  Kabel nicht eingesteckt");
            if (Kart(out ip, out m, out dh))
                lblKart.Text = Dil.T("Şu an: ", "Now: ", "Jetzt: ") + ip + " / " + m + (dh ? Dil.T("  (otomatik)", "  (automatic)", "  (automatisch)") : Dil.T("  (statik)", "  (static)", "  (statisch)")) + durum;
            else lblKart.Text = Dil.T("Şu an: adres yok", "Now: no address", "Jetzt: keine Adresse") + durum;
        }

        // ---- Excel ----
        void ExceleAktar()
        {
            if (lv.Items.Count == 0)
            {
                MessageBox.Show(this, Dil.T("Listede henüz adres alan cihaz yok.", "No devices in the list yet.", "Noch keine Geräte in der Liste."), AnaForm.Baslik, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var n = Taze();
            string temizAd = new string(Ad.Select(ch => char.IsLetterOrDigit(ch) ? ch : '_').ToArray());
            using (var d = new SaveFileDialog
            {
                Title = Dil.T("Listeyi kaydet", "Save list", "Liste speichern"),
                Filter = Dil.T("Excel dosyası|*.xlsx", "Excel file|*.xlsx", "Excel-Datei|*.xlsx"),
                FileName = "DHCP_" + temizAd + "_" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm") + ".xlsx",
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
            })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var satirlar = new List<string[]>();
                    var stiller = new List<int[]>();
                    // stil: 0 normal, 1 başlık, 2 tablo başlığı, 5 kalın etiket, 6 açık mavi satır
                    satirlar.Add(new[] { AnaForm.Baslik + " – " + Ad }); stiller.Add(new[] { 1 });
                    satirlar.Add(new[] { Dil.T("Tarih", "Date", "Datum"), DateTime.Now.ToString("dd.MM.yyyy HH:mm") }); stiller.Add(new[] { 5, 0 });
                    satirlar.Add(new[] { Dil.T("Ağ kartı", "Network card", "Netzwerkkarte"), n != null ? n.Name : "" }); stiller.Add(new[] { 5, 0 });
                    satirlar.Add(new[] { Dil.T("Sunucu adresi", "Server address", "Serveradresse"), txtSunucu.Text.Trim() }); stiller.Add(new[] { 5, 0 });
                    satirlar.Add(new[] { Dil.T("Dağıtılan aralık", "Address range", "Adressbereich"), txtBas.Text.Trim() + " – " + txtBit.Text.Trim() }); stiller.Add(new[] { 5, 0 });
                    satirlar.Add(new[] { Dil.T("Cihaz sayısı", "Devices", "Geräte"), lv.Items.Count.ToString() }); stiller.Add(new[] { 5, 0 });
                    satirlar.Add(new string[0]); stiller.Add(new int[0]);
                    int baslikSatiri = satirlar.Count + 1;
                    satirlar.Add(lv.Columns.Cast<ColumnHeader>().Select(c => c.Text).ToArray()); stiller.Add(new[] { 2, 2, 2, 2, 2 });
                    foreach (ListViewItem it in lv.Items)
                    {
                        satirlar.Add(it.SubItems.Cast<ListViewItem.ListViewSubItem>().Select(si => si.Text).ToArray());
                        stiller.Add(new[] { 6, 6, 6, 6, 6 });
                    }
                    Excel.XlsxYaz(d.FileName, satirlar, stiller, new[] { 18.0, 30, 32, 22, 16 }, baslikSatiri);
                    if (MessageBox.Show(this, Dil.T("Kaydedildi:\n", "Saved:\n", "Gespeichert:\n") + d.FileName + Dil.T("\n\nŞimdi Excel'de açılsın mı?", "\n\nOpen in Excel now?", "\n\nJetzt in Excel öffnen?"),
                        AnaForm.Baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                        Process.Start(new ProcessStartInfo(d.FileName) { UseShellExecute = true });
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, Dil.T("Dosya kaydedilemedi:\n", "Could not save file:\n", "Datei konnte nicht gespeichert werden:\n") + ex.Message, AnaForm.Baslik, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        // ---- Ekran görüntüsü için örnek veri (--ekran) ----
        public void DemoGoster()
        {
            cmbKart.Items.Clear(); cmbKart.Items.Add("Ethernet 2"); cmbKart.SelectedIndex = 0;
            lblKart.Text = Dil.T("Şu an: ", "Now: ", "Jetzt: ") + Blok + "1 / 255.255.255.0" + Dil.T("  (statik)", "  (static)", "  (statisch)");
            txtSunucu.Text = Blok + "1"; txtBas.Text = Blok + "100"; txtBit.Text = Blok + "200";
            Kilitle(true);
            Durum(Dil.T("✓ Çalışıyor: ", "✓ Running: ", "✓ Läuft: ") + Blok + "100 – " + Blok + "200" + Dil.T(" dağıtılıyor.", " being handed out.", " wird vergeben."), Yesil);
            var ornek = new[] {
                new[] { "100", "Yamaha-RIVAGE-PM10", "00:A0:DE:52:1A:03" },
                new[] { "101", "Shure-AD4Q-01", "00:0E:DD:4A:7C:11" },
                new[] { "102", "Shure-AD4Q-02", "00:0E:DD:4A:7C:12" },
                new[] { "103", "Dante-AVIO-USB", "00:1D:C1:0B:44:2E" },
                new[] { "104", "REJI-PC", "3C:52:82:6E:90:A1" } };
            lv.BeginUpdate(); lv.Items.Clear();
            foreach (var o in ornek)
                lv.Items.Add(new ListViewItem(new[] { Blok + o[0], o[1], CihazBilgi.Uretici(o[2]), o[2], Dil.T("Süresiz", "Unlimited", "Unbegrenzt") }));
            lv.EndUpdate();
            txtLog.Clear();
            int s = 0;
            foreach (var o in ornek) txtLog.AppendText("20:14:" + (10 + 7 * s++).ToString("00") + "  DHCPACK " + Blok + o[0] + " → " + o[1] + "\r\n");
        }

        // ---- Durum ve liste ----
        void Durum(string s, Color c) { lblDurum.Text = s; lblDurum.ForeColor = c; }

        void LogYaz(string s) { txtLog.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + s + "\r\n"); }

        void ListeYenile()
        {
            if (Srv == null) return;
            lv.BeginUpdate();
            lv.Items.Clear();
            foreach (var k in Srv.Kiralar())
                lv.Items.Add(new ListViewItem(new[] { k.Ip.ToString(), k.Ad, CihazBilgi.Uretici(k.Mac), k.Mac, k.Bitis == DateTime.MaxValue ? Dil.T("Süresiz", "Unlimited", "Unbegrenzt") : k.Bitis.ToString("dd.MM HH:mm") }));
            lv.EndUpdate();
        }

        void Kilitle(bool calisiyor)
        {
            foreach (Control c in new Control[] { cmbKart, btnYenile, btnVarsayilan, txtSunucu, txtBas, txtBit, cmbMask, chkGw, cmbSure, chkDns }) c.Enabled = !calisiyor;
            txtGw.Enabled = !calisiyor && chkGw.Checked;
            txtDns.Enabled = txtAlan.Enabled = !calisiyor && chkDns.Checked;
            btnBaslat.Text = calisiyor ? Dil.T("■ Durdur", "■ Stop", "■ Stopp") : Dil.T("Başlat", "Start", "Starten");
            btnBaslat.BackColor = calisiyor ? Kirmizi : Mavi;
            if (CalismaDegisti != null) CalismaDegisti();
        }

        public void Durdur(string mesaj, Color renk)
        {
            if (Srv == null) return;
            Srv.Durdur();
            Srv = null;
            if (KuralGerekli != null) KuralGerekli(false);
            Kilitle(false);
            Durum(mesaj, renk);
            LogYaz(mesaj);
        }

        public void Durdur() { Durdur(Dil.T("Sunucu durduruldu.", "Server stopped.", "Server gestoppt."), Metin); }

        async void BaslatDurdur()
        {
            if (Srv != null) { Durdur(); return; }

            IPAddress s, b, e, m, g = null;
            if (!Ag.V4(txtSunucu.Text, out s)) { Durum(Dil.T("Bilgisayarın adresi geçerli değil.", "This computer's address is invalid.", "Adresse dieses Computers ist ungültig."), Kirmizi); return; }
            if (!Ag.V4(txtBas.Text, out b) || !Ag.V4(txtBit.Text, out e)) { Durum(Dil.T("Dağıtılacak aralık geçerli değil.", "Address range is invalid.", "Adressbereich ist ungültig."), Kirmizi); return; }
            var mi = cmbMask.SelectedItem as MaskItem;
            if (mi == null || !Ag.V4(mi.Mask, out m)) { Durum(Dil.T("Bir subnet mask seçin.", "Choose a subnet mask.", "Bitte Subnetzmaske wählen."), Kirmizi); return; }
            uint vm = Ag.Say(m), vs = Ag.Say(s), vb = Ag.Say(b), ve = Ag.Say(e);
            Func<uint, bool> ayni = v => (v & vm) == (vs & vm);
            if (!ayni(vb) || !ayni(ve)) { Durum(Dil.T("Aralık, bilgisayarın adresiyle aynı ağda olmalı.", "The range must be in the same network as this computer.", "Der Bereich muss im selben Netz wie dieser Computer liegen."), Kirmizi); return; }
            if (vb > ve) { Durum(Dil.T("Aralığın başı sonundan büyük olamaz.", "Range start cannot be after range end.", "Bereichsanfang darf nicht nach dem Ende liegen."), Kirmizi); return; }
            if (vs >= vb && vs <= ve) { Durum(Dil.T("Bilgisayarın adresi dağıtılacak aralığın dışında olmalı.", "This computer's address must be outside the range.", "Die Adresse dieses Computers muss außerhalb des Bereichs liegen."), Kirmizi); return; }
            if (chkGw.Checked)
            {
                if (!Ag.V4(txtGw.Text, out g)) { Durum(Dil.T("Gateway geçerli değil.", "Gateway is invalid.", "Gateway ist ungültig."), Kirmizi); return; }
                uint vg = Ag.Say(g);
                if (!ayni(vg)) { Durum(Dil.T("Gateway aynı ağda olmalı.", "Gateway must be in the same network.", "Gateway muss im selben Netz liegen."), Kirmizi); return; }
                if (vg >= vb && vg <= ve) { Durum(Dil.T("Gateway dağıtılacak aralığın dışında olmalı.", "Gateway must be outside the range.", "Gateway muss außerhalb des Bereichs liegen."), Kirmizi); return; }
                if (vg == vs) { Durum(Dil.T("Gateway bu bilgisayarın adresi olamaz.", "Gateway cannot be this computer's address.", "Gateway darf nicht die Adresse dieses Computers sein."), Kirmizi); return; }
            }
            IPAddress dns = null; string alan = null;
            if (chkDns.Checked)
            {
                if (txtDns.Text.Trim() == "") dns = s;
                else if (!Ag.V4(txtDns.Text, out dns)) { Durum(Dil.T("DNS sunucusu adresi geçerli değil.", "DNS server address is invalid.", "DNS-Server-Adresse ist ungültig."), Kirmizi); return; }
                alan = txtAlan.Text.Trim().Trim('.').ToLowerInvariant();
                if (alan != "" && !Regex.IsMatch(alan, @"^[a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?(\.[a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?)*$")) { Durum(Dil.T("Alan adı geçerli değil (ör. yayin).", "Domain is invalid (e.g. yayin).", "Domäne ist ungültig (z. B. yayin)."), Kirmizi); return; }
            }
            var sureler = new[] { TimeSpan.FromHours(1), TimeSpan.FromHours(12), TimeSpan.FromDays(1), TimeSpan.FromDays(7), TimeSpan.FromDays(7) };
            var sure = sureler[cmbSure.SelectedIndex];
            bool suresiz = cmbSure.SelectedIndex == 4;

            var n = Taze();
            if (n == null || n.OperationalStatus != OperationalStatus.Up) { Durum(Dil.T("Kart bağlı değil. Kablo takılı mı?", "The card is not connected. Is the cable plugged in?", "Karte nicht verbunden. Ist das Kabel eingesteckt?"), Kirmizi); return; }
            if (KartBaskaSekmede != null && KartBaskaSekmede(this, n)) { Durum(Dil.T("Bu kartta başka bir sekmede sunucu çalışıyor. Her ağ için ayrı kart seçin.", "A server is already running on this card in another tab. Use a separate card for each network.", "Auf dieser Karte läuft schon ein Server in einem anderen Tab. Für jedes Netz eine eigene Karte wählen."), Kirmizi); return; }

            // Kilit 1: Kart bir DHCP sunucusundan adres almışsa bu ağda zaten sunucu var
            IPAddress kip, kmask; bool dhcp;
            bool adresVar = Kart(out kip, out kmask, out dhcp);
            if (dhcp && adresVar && !kip.ToString().StartsWith("169.254."))
            {
                Durum(Dil.T("✗ Bu kart şu an bir DHCP sunucusundan adres almış (", "✗ This card already got an address from a DHCP server (", "✗ Diese Karte hat schon eine Adresse von einem DHCP-Server (") + kip +
                      Dil.T("). Bu ağda zaten DHCP var; ikinci sunucu çakışma yaratır.", "). There is already DHCP in this network; a second server would cause conflicts.", "). In diesem Netz gibt es schon DHCP; ein zweiter Server würde Konflikte verursachen."), Kirmizi);
                return;
            }

            btnBaslat.Enabled = false;
            try
            {
                if (!adresVar || !kip.Equals(s) || !kmask.Equals(m))
                {
                    if (MessageBox.Show(this, Dil.T("Kartınıza sabit adres verilecek:", "Your card will get a fixed address:", "Ihre Karte erhält eine feste Adresse:") + "\n\n    " + n.Name + "\n    " + s + "   /   " + m + "\n    " +
                        Dil.T("(gateway yazılmaz)\n\nKartın şu anki ayarı silinir. Devam edilsin mi?", "(no gateway)\n\nThe card's current setting will be replaced. Continue?", "(ohne Gateway)\n\nDie aktuelle Einstellung der Karte wird ersetzt. Fortfahren?"),
                        AnaForm.Baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    Durum(Dil.T("Kartın adresi ayarlanıyor...", "Setting the card's address...", "Adresse der Karte wird gesetzt..."), Metin);
                    var sb = new StringBuilder();
                    string ad = n.Name;
                    int kod = await Task.Run(() => Ag.Calistir("netsh", "interface ipv4 set address name=\"" + ad + "\" static " + s + " " + m, sb));
                    bool oldu = false;
                    for (int i = 0; i < 20 && !oldu; i++)
                    {
                        await Task.Delay(500);
                        IPAddress a2, m2; bool d2;
                        if (Kart(out a2, out m2, out d2) && a2.Equals(s)) oldu = true;
                    }
                    KartBilgisi();
                    if (!oldu)
                    {
                        Durum(Dil.T("Kartın adresi ayarlanamadı. ", "Could not set the card's address. ", "Adresse der Karte konnte nicht gesetzt werden. ") + s +
                              Dil.T(" başka bir cihazda olabilir.", " may be used by another device.", " wird evtl. von einem anderen Gerät genutzt.") + (kod != 0 ? " " + sb.ToString().Trim() : ""), Kirmizi);
                        return;
                    }
                    await Task.Delay(1500);
                }

                // Kilit 2: Ağa sor, başka DHCP sunucusu cevap veriyor mu?
                Durum(Dil.T("Ağda başka DHCP sunucusu var mı diye bakılıyor (3 sn)...", "Checking for another DHCP server in the network (3 s)...", "Prüfe auf anderen DHCP-Server im Netz (3 s)..."), Metin);
                bool bakildi = false;
                string baska = await Task.Run(() => DhcpSunucu.BaskaSunucuBul(s, 3000, out bakildi));
                if (baska != null)
                {
                    Durum(Dil.T("✗ Bu ağda zaten bir DHCP sunucusu var (", "✗ There is already a DHCP server in this network (", "✗ In diesem Netz gibt es schon einen DHCP-Server (") + baska +
                          Dil.T("). Çakışma olmasın diye başlatılmadı.", "). Not started to avoid conflicts.", "). Zur Vermeidung von Konflikten nicht gestartet."), Kirmizi);
                    return;
                }

                if (KuralGerekli != null) await Task.Run(() => KuralGerekli(true));

                Srv = new DhcpSunucu { Sunucu = s, Mask = m, Gateway = g, Dns = dns, Alan = alan, Bas = vb, Bit = ve, Sure = sure, Suresiz = suresiz };
                var srv = Srv;
                srv.Log += t => { try { BeginInvoke((Action)(() => LogYaz(t))); } catch { } };
                srv.Degisti += () => { try { BeginInvoke((Action)ListeYenile); } catch { } };
                srv.YabanciSunucu += ip => { try { BeginInvoke((Action)(() =>
                {
                    if (Srv != srv) return;
                    Durdur(Dil.T("✗ Ağda başka bir DHCP sunucusu (", "✗ Another DHCP server (", "✗ Ein anderer DHCP-Server (") + ip +
                           Dil.T(") fark edildi, sunucu kendini durdurdu.", ") was detected; the server stopped itself.", ") wurde erkannt; der Server hat sich selbst gestoppt."), Kirmizi);
                    MessageBox.Show(this, Ad + ": " + Dil.T("Ağda başka bir DHCP sunucusu fark edildi: ", "Another DHCP server was detected: ", "Ein anderer DHCP-Server wurde erkannt: ") + ip +
                        Dil.T("\n\nÇakışma olmasın diye sunucu durduruldu.", "\n\nThe server was stopped to avoid conflicts.", "\n\nDer Server wurde gestoppt, um Konflikte zu vermeiden."),
                        AnaForm.Baslik, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                })); } catch { } };
                try { srv.Baslat(); }
                catch (SocketException)
                {
                    Srv = null;
                    if (KuralGerekli != null) KuralGerekli(false);
                    Durum(Dil.T("67 numaralı port kullanımda. Windows Mobil Erişim Noktası, İnternet Bağlantısı Paylaşımı ya da başka bir DHCP programı açık olabilir.",
                                "Port 67 is in use. Windows Mobile Hotspot, Internet Connection Sharing or another DHCP program may be running.",
                                "Port 67 ist belegt. Mobiler Hotspot, Internetverbindungsfreigabe oder ein anderes DHCP-Programm läuft evtl."), Kirmizi);
                    return;
                }
                lv.Items.Clear();
                Kilitle(true);
                Durum(Dil.T("✓ Çalışıyor: ", "✓ Running: ", "✓ Läuft: ") + b + " – " + e + Dil.T(" dağıtılıyor.", " being handed out.", " wird vergeben.") +
                      (bakildi ? "" : Dil.T("\n(Başka sunucu kontrolü yapılamadı.)", "\n(Could not check for other servers.)", "\n(Prüfung auf andere Server nicht möglich.)")), Yesil);
            }
            finally { btnBaslat.Enabled = true; }
        }
    }

    // ================= Ana pencere =================
    class AnaForm : Form
    {
        static readonly Color Koyu = Tema.Baslik;
        static readonly Color AcikMavi = Color.FromArgb(150, 200, 255);
        static Color Zemin { get { return Tema.Zemin; } }
        static Color Metin { get { return Tema.Metin; } }

        protected override void OnLoad(EventArgs e) { Tema.Uygula(this); SekmeSec(0); base.OnLoad(e); }
        internal static readonly string AyarDosyasi = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Technoscope", "DhcpSunucu.txt");
        public static string Baslik { get { return "Technoscope DHCP Server"; } }
        public const string KisaAd = "DHCP";   // görev çubuğu, üst çubuk, Alt+Tab ve saatin yanı
        const string KuralAdi = "Technoscope DHCP Server";
        const string EskiKuralAdi = "Technoscope DHCP Server"; // v1.5 ve öncesi

        const string YouTubeAdres = "https://www.youtube.com/@Technoscope_Tv";
        const string InstagramAdres = "https://www.instagram.com/technoscope_tv/";
        const string FacebookAdres = "https://www.facebook.com/profile.php?id=61595733611951";
        const string GitHubAdres = "https://github.com/Technoscope-Tv/dhcp-server";
        const string MailAdres = "teknoskop.tv@gmail.com";

        readonly List<DhcpPanel> paneller = new List<DhcpPanel>();
        readonly List<Button> sekmeDugmeleri = new List<Button>();
        int seciliSekme;
        Label lblDurum;

        public AnaForm()
        {
            Text = KisaAd;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            if (Program.SonKonum.HasValue) { StartPosition = FormStartPosition.Manual; Location = Program.SonKonum.Value; }
            else StartPosition = FormStartPosition.CenterScreen;
            BackColor = Zemin;
            Font = new Font("Segoe UI", 9.5f);
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96f, 96f);
            ClientSize = new Size(720, 812);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            // ---- Başlık ----
            var header = new Panel { Location = new Point(0, 0), Size = new Size(720, 118), BackColor = Koyu, Tag = "baslik" };
            Controls.Add(header);
            var pic = new PictureBox { Location = new Point(16, 11), Size = new Size(96, 96), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Koyu };
            try
            {
                var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("logo.png");
                if (s != null) pic.Image = Image.FromStream(s);
            }
            catch { }
            header.Controls.Add(pic);
            var cmbDil = new ComboBox { Location = new Point(604, 12), Size = new Size(102, 24), DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9f) };
            cmbDil.Items.AddRange(Dil.Adlar);
            cmbDil.SelectedIndex = Dil.K;
            cmbDil.SelectedIndexChanged += (o, e) =>
            {
                if (cmbDil.SelectedIndex == Dil.K) return;
                if (paneller.Any(p => p.Srv != null))
                {
                    MessageBox.Show(this, Dil.T("Dili değiştirmek için önce çalışan sunucuları durdurun.", "Stop the running servers before changing the language.", "Vor dem Sprachwechsel bitte laufende Server stoppen."), Baslik);
                    cmbDil.SelectedIndex = Dil.K;
                    return;
                }
                Dil.K = cmbDil.SelectedIndex;
                AyarlariKaydet();
                Program.Yeniden = true;
                Program.SonKonum = Location;
                BeginInvoke((Action)Close);
            };
            header.Controls.Add(cmbDil);
            header.Controls.Add(Tema.Dugmesi(new Point(568, 12), () =>
            {
                if (paneller.Any(p => p.Srv != null))
                {
                    Tema.Koyu = !Tema.Koyu;
                    MessageBox.Show(this, Dil.T("Temayı değiştirmek için önce çalışan sunucuları durdurun.", "Stop the running servers before changing the theme.", "Vor dem Designwechsel bitte laufende Server stoppen."), Baslik);
                    return;
                }
                AyarlariKaydet();
                Program.Yeniden = true;
                Program.SonKonum = Location;
                BeginInvoke((Action)Close);
            }));
            var btnYardim = new Button
            {
                Text = "?", Location = new Point(532, 12), Size = new Size(30, 24), Tag = "sabit", FlatStyle = FlatStyle.Flat, BackColor = Tema.Baslik, ForeColor = Color.White,
                Cursor = Cursors.Hand, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), TabStop = false
            };
            btnYardim.FlatAppearance.BorderColor = Color.FromArgb(70, 90, 120);
            new ToolTip().SetToolTip(btnYardim, Dil.T("Kılavuz (F1)", "Manual (F1)", "Handbuch (F1)"));
            btnYardim.Click += (o, e) => KilavuzForm.Goster(null);
            header.Controls.Add(btnYardim);
            KeyPreview = true;
            KeyDown += (o, e) => { if (e.KeyCode == Keys.F1) { e.Handled = true; KilavuzForm.Goster(null); } };
            SosyalEkle(header, 610);
            header.Controls.Add(new Label { Text = Dil.T("DHCP Server", "DHCP Server", "DHCP-Server"), Location = new Point(126, 22), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI Semibold", 20f), BackColor = Koyu });
            header.Controls.Add(new Label { Text = Dil.T("Dante ve ses ağları için otomatik IP dağıtıcı", "Automatic IP server for Dante and audio networks", "Automatische IP-Vergabe für Dante- und Audionetze"), Location = new Point(129, 64), AutoSize = true, ForeColor = AcikMavi, Font = new Font("Segoe UI", 10.5f), BackColor = Koyu });
            var lblBy = new Label { Text = "by Kamil Özgen  ·  Technoscope  ·  v" + Assembly.GetExecutingAssembly().GetName().Version.ToString(2), Location = new Point(129, 86), AutoSize = true, ForeColor = Color.FromArgb(120, 140, 170), Font = new Font("Segoe UI", 9f), BackColor = Koyu };
            header.Controls.Add(lblBy);
            Func<bool> mesgul = () => paneller.Any(p => p.Srv != null);
            string mesgulYazi = Dil.T("Güncellemeden önce DHCP sunucusunu durdurun.", "Stop the DHCP server before updating.", "Vor dem Aktualisieren bitte den DHCP-Server stoppen.");
            Guncelleme.Bagla(this, lblBy, mesgul, Baslik, mesgulYazi);
            // Sağ üstte, İletişim ve GitHub'ın yanında (Canlı Altyazı'daki gibi)
            var lnkGuncelle = new LinkLabel { Text = Dil.T("Güncellemeleri denetle", "Check for updates", "Nach Updates suchen"), AutoSize = true, Location = new Point(610, 88), BackColor = Koyu, LinkColor = AcikMavi, ActiveLinkColor = Color.White, LinkBehavior = LinkBehavior.HoverUnderline, Font = new Font("Segoe UI", 9f) };
            lnkGuncelle.LinkClicked += (o, e) => Guncelleme.Denetle(this, lnkGuncelle, mesgul, Baslik, mesgulYazi);
            header.Controls.Add(lnkGuncelle);
            lnkGuncelle.Left = 610 - lnkGuncelle.PreferredWidth - 14;

            // ---- Açıklama ----
            Controls.Add(new Label
            {
                Text = Dil.T("Seçtiğiniz ağ kartından bağlı cihazlara otomatik IP dağıtır. Program açıkken çalışır, kapatınca durur. Ağda başka bir DHCP sunucusu (modem, router, şirket ağı) varsa çalışmaz.",
                             "Hands out IP addresses to devices on the selected network card. Works while the program is open and stops when you close it. Will not run if another DHCP server (modem, router, company network) is present.",
                             "Vergibt IP-Adressen an Geräte an der gewählten Netzwerkkarte. Läuft, solange das Programm offen ist. Startet nicht, wenn es schon einen DHCP-Server (Modem, Router, Firmennetz) gibt."),
                Location = new Point(16, 128), Size = new Size(688, 40), ForeColor = Color.FromArgb(60, 70, 85)
            });

            // ---- Sekmeler (koyu temada da boyanabilsin diye kendi düğmelerimiz) ----
            var icerik = new Panel { Location = new Point(12, 212), Size = new Size(696, 532), BorderStyle = BorderStyle.FixedSingle };
            Controls.Add(icerik);
            var tanimlar = new[]
            {
                new { Ad = "Control", Blok = "172.21.10.", Gw = true },
                new { Ad = "Dante Primary", Blok = "172.21.20.", Gw = true },
                new { Ad = "Dante Secondary", Blok = "172.21.30.", Gw = true },
                new { Ad = Dil.T("Genel", "General", "Allgemein"), Blok = "172.21.40.", Gw = true },
            };
            var ayar = AyarlariOku();
            int bx = 12;
            for (int i = 0; i < tanimlar.Length; i++)
            {
                var t = tanimlar[i];
                var p = new DhcpPanel(i, t.Ad, t.Blok, t.Gw, i == 3, Font) { Location = new Point(10, 0), Visible = i == 0 };
                p.AdDegisti = SekmeBasliklari;
                p.KartBaskaSekmede = (kendi, nic) => paneller.Any(x => x != kendi && x.Srv != null && x.SeciliId() == nic.Id);
                p.CalismaDegisti = SekmeBasliklari;
                p.KuralGerekli = KuralAyarla;
                Dictionary<string, string> pa;
                p.AyarYukle(ayar.TryGetValue(i, out pa) ? pa : new Dictionary<string, string>());
                icerik.Controls.Add(p);
                paneller.Add(p);

                int no = i;
                var b = new Button { Text = p.Ad, Location = new Point(bx, 176), Size = new Size(168, 36), FlatStyle = FlatStyle.Flat, Tag = "sabit", Font = new Font("Segoe UI Semibold", 9.5f), Cursor = Cursors.Hand };
                b.FlatAppearance.BorderSize = 0;
                b.Click += (o, e) => SekmeSec(no);
                Controls.Add(b);
                sekmeDugmeleri.Add(b);
                bx += 171;
            }

            // ---- Alt satır ----
            lblDurum = new Label { Location = new Point(374, 750), Size = new Size(334, 22), ForeColor = Metin, AutoEllipsis = true };
            Controls.Add(lblDurum);
            var btnKisayol = new Button { Text = Dil.T("Masaüstüne kısayol oluştur", "Create desktop shortcut", "Desktop-Verknüpfung"), Location = new Point(374, 776), Size = new Size(220, 32), FlatStyle = FlatStyle.System };
            new ToolTip().SetToolTip(btnKisayol, Dil.T("Masaüstüne \"DHCP\" adlı kısayol koyar. Güncellemeden sonra kısayol yeni sürümü açar.", "Puts a shortcut named \"DHCP\" on the desktop. After an update it opens the new version.", "Legt eine Verknüpfung \"DHCP\" auf den Desktop. Nach einem Update öffnet sie die neue Version."));
            btnKisayol.Click += (o, e) =>
            {
                try
                {
                    Guncelleme.MasaustuKisayolu();
                    lblDurum.Text = Dil.T("Masaüstüne \"DHCP\" kısayolu kondu.", "\"DHCP\" shortcut placed on the desktop.", "Verknüpfung \"DHCP\" auf dem Desktop angelegt.");
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, Dil.T("Kısayol oluşturulamadı:\n", "The shortcut could not be created:\n", "Die Verknüpfung konnte nicht angelegt werden:\n") + (ex.InnerException ?? ex).Message, Baslik, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };
            Controls.Add(btnKisayol);
            var btnKapat = new Button { Text = Dil.T("Kapat", "Close", "Schließen"), Location = new Point(604, 776), Size = new Size(104, 32), FlatStyle = FlatStyle.System };
            btnKapat.Click += (o, e) => { cikiliyor = true; Close(); };
            Controls.Add(btnKapat);

            var chkTepsi = new CheckBox { Text = Dil.T("Çarpıya basınca kapanmasın, saatin yanında çalışsın", "Close button keeps it running next to the clock", "Schließen: neben der Uhr weiterlaufen"), Location = new Point(16, 749), AutoSize = true, Checked = Tema.Tepsi };
            chkTepsi.CheckedChanged += (o, e) => { Tema.Tepsi = chkTepsi.Checked; AyarlariKaydet(); };
            Controls.Add(chkTepsi);
            var chkBaslat = new CheckBox { Text = Dil.T("Windows ile başlat", "Start with Windows", "Mit Windows starten"), Location = new Point(16, 768), AutoSize = true, Checked = !Guncelleme.TestModu() && WindowsBaslat.Acik };
            bool geriAl = false;
            chkBaslat.CheckedChanged += (o, e) =>
            {
                if (geriAl) return;
                try { WindowsBaslat.Ayarla(chkBaslat.Checked); }
                catch (Exception ex)
                {
                    geriAl = true; chkBaslat.Checked = !chkBaslat.Checked; geriAl = false;
                    MessageBox.Show(this, Dil.T("Ayarlanamadı:\n", "Could not set:\n", "Konnte nicht eingestellt werden:\n") + ex.Message, Baslik, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };
            Controls.Add(chkBaslat);
            var chkSaat = new CheckBox { Text = Dil.T("Windows açılışında saatin yanında başlasın", "At Windows start, stay next to the clock", "Beim Windows-Start neben der Uhr starten"), Location = new Point(16, 787), AutoSize = true, Checked = Tema.AcilisTepsi };
            chkSaat.CheckedChanged += (o, e) => { Tema.AcilisTepsi = chkSaat.Checked; AyarlariKaydet(); };
            Controls.Add(chkSaat);

            FormClosing += Kapaniyor;
            FormClosed += (o, e) => { TepsiKaldir(); if (gosterSaat != null) gosterSaat.Dispose(); };
            // İkinci kez açılmak istenirse bu pencere öne gelir
            gosterSaat = new System.Windows.Forms.Timer { Interval = 300 };
            gosterSaat.Tick += (o, e) => { if (Program.Goster != null && Program.Goster.WaitOne(0)) AnaGoster(); };
            gosterSaat.Start();
        }

        // ---- Saatin yanı ----
        NotifyIcon tepsi; System.Windows.Forms.Timer gosterSaat; bool cikiliyor;

        // Windows açılışında: pencere hiç gösterilmeden yalnız saatin yanındaki simge
        protected override void SetVisibleCore(bool value)
        {
            if (value && Program.Acilista)
            {
                Program.Acilista = false;
                if (!IsHandleCreated) CreateHandle();
                TepsiSimgesi();
                value = false;
            }
            base.SetVisibleCore(value);
        }

        void TepsiyeKucult()
        {
            AyarlariKaydet();
            TepsiSimgesi();
            Hide();
        }

        void TepsiSimgesi()
        {
            if (tepsi == null)
            {
                var menu = new ContextMenuStrip();
                menu.Items.Add(Dil.T("Programı aç", "Open", "Öffnen"), null, (o, e) => AnaGoster());
                menu.Items.Add(Dil.T("Çıkış", "Exit", "Beenden"), null, (o, e) => BeginInvoke((Action)Cik));
                tepsi = new NotifyIcon { Icon = Icon ?? SystemIcons.Application, Text = KisaAd, ContextMenuStrip = menu, Visible = true };
                tepsi.MouseClick += (o, e) => { if (e.Button == MouseButtons.Left) AnaGoster(); };
            }
        }

        void TepsiKaldir()
        {
            if (tepsi == null) return;
            var t = tepsi; tepsi = null;
            t.Visible = false; t.Dispose();
        }

        void AnaGoster()
        {
            Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
            TepsiKaldir();
        }

        void Cik()
        {
            AnaGoster();   // çalışan sunucu varsa soru görünsün
            cikiliyor = true;
            Close();
        }

        public void DemoGoster() { SekmeSec(0); paneller[0].DemoGoster(); lblDurum.Text = ""; ActiveControl = null; }

        void SekmeSec(int no)
        {
            seciliSekme = no;
            for (int i = 0; i < paneller.Count; i++)
            {
                paneller[i].Visible = i == no;
                bool sec = i == no;
                sekmeDugmeleri[i].BackColor = sec ? Tema.Mavi : Tema.Dugme;
                sekmeDugmeleri[i].ForeColor = sec ? Color.White : Tema.Metin;
            }
            if (paneller[no].Srv == null) paneller[no].KartBilgisi();
        }

        void SekmeBasliklari()
        {
            for (int i = 0; i < paneller.Count; i++)
                if (i < sekmeDugmeleri.Count) sekmeDugmeleri[i].Text = (paneller[i].Srv != null ? "● " : "") + paneller[i].Ad;
            if (lblDurum == null) return;
            int n = paneller.Count(p => p.Srv != null);
            lblDurum.Text = n == 0 ? "" : n + Dil.T(" sunucu çalışıyor.", " server(s) running.", " Server laufen.");
        }

        // Windows Güvenlik Duvarı: ilk sunucu başlarken izin ver, son sunucu durunca kaldır
        readonly object kuralKilit = new object();
        void KuralAyarla(bool gerekli)
        {
            lock (kuralKilit)
            {
                Ag.Calistir("netsh", "advfirewall firewall delete rule name=\"" + KuralAdi + "\"", null);
                Ag.Calistir("netsh", "advfirewall firewall delete rule name=\"" + EskiKuralAdi + "\"", null);
                bool baskaCalisan = paneller.Any(p => p.Srv != null);
                if (gerekli || baskaCalisan)
                    Ag.Calistir("netsh", "advfirewall firewall add rule name=\"" + KuralAdi + "\" dir=in action=allow protocol=UDP localport=67-68 program=\"" + Application.ExecutablePath + "\" enable=yes", null);
            }
        }

        void Kapaniyor(object o, FormClosingEventArgs e)
        {
            // Yalnız çarpı (Alt+F4) saatin yanına indirir; Kapat düğmesi ve Çıkış programı kapatır
            if (Tema.Tepsi && !cikiliyor && !Program.Yeniden && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; TepsiyeKucult(); return; }
            if (paneller.Any(p => p.Srv != null) && !Program.Yeniden)
            {
                if (MessageBox.Show(this, Dil.T("Çalışan DHCP sunucuları var. Durdurulup kapatılsın mı?", "DHCP servers are running. Stop them and close?", "Es laufen DHCP-Server. Stoppen und schließen?"),
                    Baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) { e.Cancel = true; cikiliyor = false; return; }
                foreach (var p in paneller) p.Durdur();
            }
            AyarlariKaydet();
        }

        // ---- Ayar dosyası ----
        Dictionary<int, Dictionary<string, string>> AyarlariOku()
        {
            var d = new Dictionary<int, Dictionary<string, string>>();
            try
            {
                if (File.Exists(AyarDosyasi))
                    foreach (var s in File.ReadAllLines(AyarDosyasi, Encoding.UTF8))
                    {
                        var p = s.Split(new[] { '|' });
                        int no;
                        if (p.Length >= 4 && p[0] == "P" && int.TryParse(p[1], out no))
                        {
                            if (!d.ContainsKey(no)) d[no] = new Dictionary<string, string>();
                            d[no][p[2]] = string.Join("|", p.Skip(3).ToArray());
                        }
                    }
            }
            catch { }
            return d;
        }

        void AyarlariKaydet()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(AyarDosyasi));
                var satir = new List<string> { "AYAR|dil|" + Dil.Kodlar[Dil.K], Tema.AyarSatiri(), "AYAR|tepsi|" + (Tema.Tepsi ? 1 : 0), "AYAR|acilis|" + (Tema.AcilisTepsi ? 1 : 0) };
                foreach (var p in paneller) satir.AddRange(p.AyarSatirlari());
                File.WriteAllLines(AyarDosyasi, satir, Encoding.UTF8);
            }
            catch { }
        }

        // ================= Sosyal medya ve iletişim =================
        // Program yönetici olarak çalıştığı için bağlantıları Explorer üzerinden açıyoruz;
        // böylece tarayıcı normal kullanıcı olarak açılır.
        internal static void Ac(string adres)
        {
            try { Process.Start(new ProcessStartInfo("explorer.exe", "\"" + adres + "\"") { UseShellExecute = true }); }
            catch
            {
                try { Process.Start(new ProcessStartInfo(adres) { UseShellExecute = true }); } catch { }
            }
        }

        static Bitmap Simge(int tur)
        {
            int s = 26;
            var b = new Bitmap(s, s);
            using (var g = Graphics.FromImage(b))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                if (tur == 0)
                {
                    using (var yol = Yuvarlak(new Rectangle(1, 5, s - 2, s - 10), 6)) g.FillPath(new SolidBrush(Color.FromArgb(255, 0, 0)), yol);
                    g.FillPolygon(Brushes.White, new[] { new PointF(10.5f, 9), new PointF(10.5f, 17), new PointF(17.5f, 13) });
                }
                else if (tur == 1)
                {
                    using (var yol = Yuvarlak(new Rectangle(1, 1, s - 2, s - 2), 7))
                    using (var fr = new System.Drawing.Drawing2D.LinearGradientBrush(new Point(0, s), new Point(s, 0), Color.FromArgb(254, 218, 117), Color.FromArgb(150, 47, 191)))
                    {
                        fr.InterpolationColors = new System.Drawing.Drawing2D.ColorBlend
                        {
                            Colors = new[] { Color.FromArgb(254, 218, 117), Color.FromArgb(250, 126, 30), Color.FromArgb(214, 41, 118), Color.FromArgb(150, 47, 191) },
                            Positions = new[] { 0f, 0.3f, 0.6f, 1f }
                        };
                        g.FillPath(fr, yol);
                    }
                    using (var pen = new Pen(Color.White, 2f))
                    {
                        using (var yol = Yuvarlak(new Rectangle(6, 6, 14, 14), 4)) g.DrawPath(pen, yol);
                        g.DrawEllipse(pen, 9.5f, 9.5f, 7, 7);
                    }
                    g.FillEllipse(Brushes.White, 16.5f, 7.5f, 2.2f, 2.2f);
                }
                else
                {
                    g.FillEllipse(new SolidBrush(Color.FromArgb(24, 119, 242)), 1, 1, s - 2, s - 2);
                    using (var f = new Font("Arial", 15f, FontStyle.Bold, GraphicsUnit.Pixel))
                    {
                        var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                        g.DrawString("f", f, Brushes.White, new RectangleF(1, 3, s, s), sf);
                    }
                }
            }
            return b;
        }

        static System.Drawing.Drawing2D.GraphicsPath Yuvarlak(Rectangle r, int y)
        {
            var p = new System.Drawing.Drawing2D.GraphicsPath();
            int d = y * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        void SosyalEkle(Panel header, int x0)
        {
            var ipucu = new ToolTip();
            var liste = new[]
            {
                new { Tur = 0, Adres = YouTubeAdres, Yazi = Dil.T("YouTube'da abone ol", "Subscribe on YouTube", "Auf YouTube abonnieren") },
                new { Tur = 1, Adres = InstagramAdres, Yazi = Dil.T("Instagram'da takip et", "Follow on Instagram", "Auf Instagram folgen") },
                new { Tur = 2, Adres = FacebookAdres, Yazi = Dil.T("Facebook'ta takip et", "Follow on Facebook", "Auf Facebook folgen") },
            };
            int x = x0;
            foreach (var s in liste)
            {
                var pb = new PictureBox { Image = Simge(s.Tur), Location = new Point(x, 44), Size = new Size(26, 26), Cursor = Cursors.Hand, BackColor = Koyu };
                string adres = s.Adres;
                pb.Click += (o, e) => Ac(adres);
                ipucu.SetToolTip(pb, s.Yazi);
                header.Controls.Add(pb);
                x += 34;
            }
            var lnkMail = new LinkLabel { Text = Dil.T("İletişim", "Contact", "Kontakt"), AutoSize = true, Location = new Point(x0, 88), BackColor = Koyu, LinkColor = AcikMavi, ActiveLinkColor = Color.White, LinkBehavior = LinkBehavior.HoverUnderline, Font = new Font("Segoe UI", 9f) };
            lnkMail.LinkClicked += (o, e) => MailAc();
            ipucu.SetToolTip(lnkMail, MailAdres);
            header.Controls.Add(lnkMail);
            var lnkGit = new LinkLabel { Text = "GitHub", AutoSize = true, Location = new Point(x0 + 54, 88), BackColor = Koyu, LinkColor = AcikMavi, ActiveLinkColor = Color.White, LinkBehavior = LinkBehavior.HoverUnderline, Font = new Font("Segoe UI", 9f) };
            lnkGit.LinkClicked += (o, e) => Ac(GitHubAdres);
            ipucu.SetToolTip(lnkGit, Dil.T("Yeni sürümler", "New versions", "Neue Versionen"));
            header.Controls.Add(lnkGit);
            lnkGit.Left = lnkMail.Right + 4;
        }

        void MailAc()
        {
            string surum = Assembly.GetExecutingAssembly().GetName().Version.ToString(3);
            string konu = Dil.T("Technoscope DHCP Server – Soru / Öneri", "Technoscope DHCP Server – Question / Feedback", "Technoscope DHCP Server – Frage / Feedback");
            string govde = Dil.T("Merhaba,\n\n\n\n", "Hello,\n\n\n\n", "Hallo,\n\n\n\n") +
                           "---\n" + Dil.T("Program sürümü: ", "Program version: ", "Programmversion: ") + surum +
                           "\nWindows: " + Environment.OSVersion.Version;
            try { Clipboard.SetText(MailAdres); } catch { }
            Ac("mailto:" + MailAdres + "?subject=" + Uri.EscapeDataString(konu) + "&body=" + Uri.EscapeDataString(govde.Replace("\n", "\r\n")));
            lblDurum.Text = Dil.T("Mail adresi kopyalandı: ", "Email address copied: ", "E-Mail-Adresse kopiert: ") + MailAdres;
        }
    }
}
