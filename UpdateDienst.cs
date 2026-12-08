using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

internal sealed class UpdateDienst : IDisposable
{
    internal const string VersionText = "1.3.0";
    static readonly Version Aktuell = Version.Parse(VersionText);
    const string Projekt = "RicF123/AufgabenWerk";
    const string SetupDatei = "Aufgabenmatrix-Setup.exe";
    const string Api = "https://api.github.com/repos/" + Projekt + "/releases/latest";
    const int MaxSetupBytes = 32 * 1024 * 1024;
    readonly Dashboard dashboard;
    readonly Timer zeitplan = new Timer { Interval = 2000 };
    readonly NotifyIcon hinweis = new NotifyIcon { Icon = Programm.AppIcon, Text = "Aufgabenmatrix" };
    Version gemeldet;
    bool prueft;
    bool beendet;

    internal UpdateDienst(Dashboard dashboard)
    {
        this.dashboard = dashboard;
        dashboard.UpdateAngefordert += PruefeManuell;
        zeitplan.Tick += PruefeAutomatisch;
        hinweis.BalloonTipClicked += PruefeManuell;
        zeitplan.Start();
    }

    async void PruefeManuell(object sender, EventArgs e)
    {
        if (Application.OpenForms.Cast<Form>().Any(f => f.Modal)) return;
        dashboard.DashboardAnzeigen();
        await Pruefen(true);
    }

    async void PruefeAutomatisch(object sender, EventArgs e)
    {
        zeitplan.Interval = (int)TimeSpan.FromHours(4).TotalMilliseconds;
        await Pruefen(false);
    }

    async Task Pruefen(bool manuell)
    {
        if (prueft || beendet) return;
        prueft = true;
        try
        {
            Paket paket = await Task.Run(() => PaketLesen(LeseText()));
            if (beendet) return;
            if (paket == null)
            {
                if (manuell) MessageBox.Show(dashboard, "Version " + VersionText + " ist aktuell.", "Aufgabenmatrix");
                return;
            }
            dashboard.UpdateVerfuegbar(paket.Version);
            if (!manuell)
            {
                if (gemeldet != paket.Version)
                {
                    gemeldet = paket.Version;
                    hinweis.Visible = true;
                    hinweis.ShowBalloonTip(7000, "Aufgabenmatrix-Update verfügbar",
                        "Version " + paket.Version + " ist bereit. Klicke hier für das Update.", ToolTipIcon.Info);
                }
                return;
            }

            string meldung = "Version " + paket.Version + " herunterladen und installieren? Die App wird für das Update geschlossen.";
            if (!String.Equals(Application.ExecutablePath, Installationspfad(), StringComparison.OrdinalIgnoreCase))
                meldung += "\n\nDer Installer richtet die neue Version im Windows-Benutzerkonto ein.";
            if (MessageBox.Show(dashboard, meldung, "Aufgabenmatrix-Update", MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes) return;
            dashboard.UpdateLaedt(true);
            string setup = await Task.Run(() => Herunterladen(paket));
            if (beendet) return;
            Process.Start(setup, "--update " + Process.GetCurrentProcess().Id.ToString(CultureInfo.InvariantCulture));
            dashboard.FuerUpdateSchliessen();
        }
        catch (WebException fehler)
        {
            if (manuell && !beendet)
            {
                var antwort = fehler.Response as HttpWebResponse;
                string meldung = antwort != null && antwort.StatusCode == HttpStatusCode.NotFound
                    ? "Auf GitHub ist derzeit kein öffentliches Release verfügbar."
                    : "Die Verbindung zu GitHub konnte nicht hergestellt werden.";
                MessageBox.Show(dashboard, meldung, "Aufgabenmatrix-Update", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            if (fehler.Response != null) fehler.Response.Dispose();
        }
        catch (Exception fehler)
        {
            if (manuell && !beendet)
                MessageBox.Show(dashboard, fehler.Message, "Aufgabenmatrix-Update", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            prueft = false;
            if (!beendet) dashboard.UpdateLaedt(false);
        }
    }

    static string Installationspfad()
    {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Aufgabenmatrix", "Aufgabenmatrix.exe");
    }

    static HttpWebRequest Anfrage(string url, bool api)
    {
        // This .NET Framework build needs to opt into TLS 1.2 for GitHub.
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        var request = (HttpWebRequest)WebRequest.Create(url);
        request.UserAgent = "Aufgabenmatrix/" + VersionText;
        request.Timeout = 15000;
        request.ReadWriteTimeout = 15000;
        request.AllowAutoRedirect = !api;
        if (api) request.Accept = "application/vnd.github+json";
        return request;
    }

    static string LeseText()
    {
        using (var antwort = (HttpWebResponse)Anfrage(Api, true).GetResponse())
        using (var stream = antwort.GetResponseStream())
        using (var text = new StreamReader(stream))
            return text.ReadToEnd();
    }

    internal static Paket PaketLesen(string json)
    {
        var release = new JavaScriptSerializer().Deserialize<Release>(json);
        Version version;
        string tag = release == null ? null : release.tag_name;
        if (String.IsNullOrEmpty(tag) || !Version.TryParse(tag.TrimStart('v'), out version) ||
            version.Build < 0 || version.Revision >= 0 || tag != "v" + version)
            throw new InvalidDataException("Das GitHub-Release braucht einen Versions-Tag wie v1.4.0.");
        if (release.prerelease || release.draft || version <= Aktuell) return null;
        var asset = (release.assets ?? new Datei[0]).SingleOrDefault(a => a.name == SetupDatei);
        string url = "https://github.com/" + Projekt + "/releases/download/" + tag + "/" + SetupDatei;
        if (asset == null || !String.Equals(asset.browser_download_url, url, StringComparison.Ordinal) ||
            String.IsNullOrEmpty(asset.digest) || !asset.digest.StartsWith("sha256:", StringComparison.Ordinal) ||
            asset.digest.Length != 71 || !asset.digest.Substring(7).All(Uri.IsHexDigit) ||
            asset.size <= 0 || asset.size > MaxSetupBytes)
            throw new InvalidDataException("Das Update enthält keinen prüfbaren Aufgabenmatrix-Installer.");
        return new Paket { Version = version, Url = url, Hash = asset.digest.Substring(7), Bytes = asset.size };
    }

    static string Herunterladen(Paket paket)
    {
        string ordner = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Aufgabenmatrix", "Updates", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(ordner);
        string pfad = Path.Combine(ordner, SetupDatei);
        try
        {
            using (var antwort = (HttpWebResponse)Anfrage(paket.Url, false).GetResponse())
            {
                if (antwort.ResponseUri.Scheme != Uri.UriSchemeHttps)
                    throw new InvalidDataException("Der Installer muss über HTTPS geladen werden.");
                using (var stream = antwort.GetResponseStream())
                using (var datei = File.Create(pfad))
                {
                    var puffer = new byte[8192];
                    int gelesen;
                    while ((gelesen = stream.Read(puffer, 0, puffer.Length)) > 0)
                    {
                        if (datei.Length + gelesen > paket.Bytes) throw new InvalidDataException("Der Installer ist größer als im Release angegeben.");
                        datei.Write(puffer, 0, gelesen);
                    }
                    if (datei.Length != paket.Bytes) throw new InvalidDataException("Der Download ist unvollständig.");
                }
            }
            using (var datei = File.OpenRead(pfad))
                if (!HashStimmt(datei, paket.Hash)) throw new InvalidDataException("Die Prüfsumme des Installers stimmt nicht.");
            return pfad;
        }
        catch
        {
            File.Delete(pfad);
            Directory.Delete(ordner);
            throw;
        }
    }

    internal static bool HashStimmt(Stream datei, string hash)
    {
        using (var sha = SHA256.Create())
            return String.Equals(BitConverter.ToString(sha.ComputeHash(datei)).Replace("-", ""), hash, StringComparison.OrdinalIgnoreCase);
    }

    public void Dispose()
    {
        beendet = true;
        zeitplan.Dispose();
        hinweis.Dispose();
        dashboard.UpdateAngefordert -= PruefeManuell;
    }

    internal sealed class Paket
    {
        internal Version Version;
        internal string Url;
        internal string Hash;
        internal int Bytes;
    }

    public sealed class Release
    {
        public string tag_name { get; set; }
        public bool prerelease { get; set; }
        public bool draft { get; set; }
        public Datei[] assets { get; set; }
    }

    public sealed class Datei
    {
        public string name { get; set; }
        public string browser_download_url { get; set; }
        public string digest { get; set; }
        public int size { get; set; }
    }
}
