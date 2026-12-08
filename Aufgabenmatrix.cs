using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using System.Xml.Serialization;

public class Aufgabe
{
    public string Titel { get; set; }
    public string Notizen { get; set; }
    public int Dringlichkeit { get; set; }
    public int Wichtigkeit { get; set; }
    public bool Erledigt { get; set; }
    public DateTime? GeplantAm { get; set; }
    public DateTime? ErstelltAm { get; set; }
    public DateTime? AbgeschlossenAm { get; set; }

    internal void DatumUebernehmen(Aufgabe vorher, DateTime heute)
    {
        ErstelltAm = vorher == null ? heute.Date : vorher.ErstelltAm;
        AbgeschlossenAm = !Erledigt ? (DateTime?)null :
            vorher != null && vorher.Erledigt ? vorher.AbgeschlossenAm : heute.Date;
    }
    public int PrioritaetDoppelt { get { return 2 * Dringlichkeit + 3 * Wichtigkeit; } }
    public string Prioritaet { get { return (PrioritaetDoppelt / 2m).ToString("0.#", CultureInfo.GetCultureInfo("de-DE")); } }
}

static class Speicher
{
    static readonly XmlSerializer Format = new XmlSerializer(typeof(List<Aufgabe>));

    public static List<Aufgabe> Laden(string pfad)
    {
        if (!File.Exists(pfad)) return new List<Aufgabe>();
        using (var stream = File.OpenRead(pfad))
            return (List<Aufgabe>)Format.Deserialize(stream);
    }

    public static void Sichern(string pfad, List<Aufgabe> daten)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(pfad));
        string temp = pfad + ".tmp";
        using (var writer = XmlWriter.Create(temp, new XmlWriterSettings { Indent = true, NewLineHandling = NewLineHandling.Entitize }))
            Format.Serialize(writer, daten);
        if (File.Exists(pfad)) File.Replace(temp, pfad, null);
        else File.Move(temp, pfad);
    }
}

static class Programm
{
    internal static readonly Icon AppIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);

    [STAThread]
    static void Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--test")
        {
            var dringlich = new Aufgabe { Titel = "Prüfung", Dringlichkeit = 3, Notizen = "Zeile 1\r\nZeile 2" };
            var wichtig = new Aufgabe { Titel = "Planen", Wichtigkeit = 1 };
            if (dringlich.PrioritaetDoppelt <= wichtig.PrioritaetDoppelt ||
                new Aufgabe { Dringlichkeit = 3, Wichtigkeit = 3 }.Prioritaet != "7,5")
                throw new InvalidOperationException("Priorität");
            var daten = new List<Aufgabe> { dringlich, wichtig };
            Speicher.Sichern(args[1], daten);
            daten = Speicher.Laden(args[1]);
            if (daten.Count != 2 || daten[0].Titel != dringlich.Titel || daten[0].Notizen != dringlich.Notizen)
                throw new InvalidOperationException("Speicherung");
            if (daten[0].ErstelltAm.HasValue || daten[0].AbgeschlossenAm.HasValue)
                throw new InvalidOperationException("Altdaten");
            if (UpdateDienst.PaketLesen(@"{""tag_name"":""v1.3.0""}") != null)
                throw new InvalidOperationException("Aktuelle Version");
            string hash = new string('a', 64);
            string release = @"{""tag_name"":""v9.9.9"",""assets"":[{""name"":""Aufgabenmatrix-Setup.exe"",""size"":1,""digest"":""sha256:" + hash +
                @""",""browser_download_url"":""https://github.com/RicF123/AufgabenWerk/releases/download/v9.9.9/Aufgabenmatrix-Setup.exe""}]}";
            if (UpdateDienst.PaketLesen(release).Hash != hash)
                throw new InvalidOperationException("Neues Release");
            using (var leer = new MemoryStream())
                if (!UpdateDienst.HashStimmt(leer, "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855") ||
                    UpdateDienst.HashStimmt(leer, hash)) throw new InvalidOperationException("Prüfsumme");
            var tag = new DateTime(2026, 12, 8);
            daten[0].DatumUebernehmen(null, tag.AddDays(-1));
            var erledigt = new Aufgabe { Erledigt = true };
            erledigt.DatumUebernehmen(daten[0], tag);
            var filter = new Datumsfilter { Von = tag, Bis = tag, NachAbschluss = true };
            if (!filter.Passt(erledigt) || filter.Passt(daten[0])) throw new InvalidOperationException("Abschlussfilter");
            filter.NachAbschluss = false;
            if (filter.Passt(erledigt)) throw new InvalidOperationException("Erstellfilter");
            filter.Von = tag.AddDays(-1);
            if (!filter.Passt(erledigt)) throw new InvalidOperationException("Inklusive Erstellgrenze");
            var wiederOffen = new Aufgabe();
            wiederOffen.DatumUebernehmen(erledigt, tag.AddDays(1));
            if (wiederOffen.AbgeschlossenAm.HasValue || wiederOffen.ErstelltAm != erledigt.ErstelltAm)
                throw new InvalidOperationException("Wiedereröffnung");
            if (MiniFenster.Wochenbeginn(new DateTime(2026, 12, 13)) != new DateTime(2026, 12, 7) ||
                MiniFenster.HeuteHinweis(0, 0) == MiniFenster.HeuteHinweis(2, 0))
                throw new InvalidOperationException("Widget-Zeitraum");
            daten[0].GeplantAm = tag;
            daten[0].Erledigt = true;
            daten[0].AbgeschlossenAm = erledigt.AbgeschlossenAm;
            Speicher.Sichern(args[1], daten);
            if ((Speicher.Laden(args[1])[0].AbgeschlossenAm != tag || Speicher.Laden(args[1])[0].GeplantAm != tag) || !Speicher.Laden(args[1])[0].Erledigt) throw new InvalidOperationException("Status");
            Application.EnableVisualStyles();
            daten.Add(new Aufgabe { Titel = "Für Kundin Mia Muster das Angebot mit Lieferterminen, Ansprechpartnern und den aktualisierten Zahlungsbedingungen prüfen und die Rückmeldung vorbereiten", Dringlichkeit = 3, Wichtigkeit = 3 });
            daten.Add(new Aufgabe { Titel = "LangesWortOhneLeerzeichenABCDEFGHIJKLMNOPQRSTUVWXYZABCDEFGHIJKLMNOPQRSTUVWXYZABCDEFGHIJKLMNOPQRSTUVWXYZ", Dringlichkeit = 0, Wichtigkeit = 3 });
            using (var dashboard = new Dashboard(args[1], daten))
            using (var dialog = new AufgabeDialog(daten[0]))
            using (var mini = new MiniFenster(delegate { }, delegate { }))
            {
                dashboard.Show();
                Application.DoEvents();
                using (var vorschau = new Bitmap(dashboard.Width, dashboard.Height))
                {
                    dashboard.DrawToBitmap(vorschau, new Rectangle(Point.Empty, dashboard.Size));
                    vorschau.Save(args[1] + "-matrix.png", System.Drawing.Imaging.ImageFormat.Png);
                }
                mini.Show();
                mini.Aktualisieren(new[] {
                    new Aufgabe { Titel = "Angebot versenden", GeplantAm = DateTime.Today, Wichtigkeit = 3, Dringlichkeit = 3 },
                    new Aufgabe { Titel = "Wochenplanung vorbereiten", GeplantAm = MiniFenster.Wochenbeginn(DateTime.Today).AddDays(DateTime.Today.DayOfWeek == DayOfWeek.Monday ? 1 : 0), Wichtigkeit = 3, Dringlichkeit = 1 },
                    new Aufgabe { Titel = "Rückruf beim Kunden", GeplantAm = DateTime.Today, Wichtigkeit = 1, Dringlichkeit = 3 },
                    new Aufgabe { Titel = "Unterlagen sortieren", GeplantAm = DateTime.Today, Wichtigkeit = 1, Dringlichkeit = 1 },
                    new Aufgabe { Titel = "Notizen aus dem Meeting ablegen", GeplantAm = MiniFenster.Wochenbeginn(DateTime.Today).AddDays(DateTime.Today.DayOfWeek == DayOfWeek.Monday ? 1 : 0), Dringlichkeit = 1 }
                });
                Application.DoEvents();
                using (var vorschau = new Bitmap(mini.Width, mini.Height))
                {
                    mini.DrawToBitmap(vorschau, new Rectangle(Point.Empty, mini.Size));
                    vorschau.Save(args[1] + ".png", System.Drawing.Imaging.ImageFormat.Png);
                }
                var schalter = (Button)mini.Controls.Find("WocheSchalter", true).Single();
                if (schalter.Parent.Controls.Cast<Control>().Count(c => c.Tag is Aufgabe) != 3 || !schalter.Text.Contains("(2)"))
                    throw new InvalidOperationException("Widget heute");
                schalter.PerformClick();
                schalter = (Button)mini.Controls.Find("WocheSchalter", true).Single();
                if (schalter.Parent.Controls.Cast<Control>().Count(c => c.Tag is Aufgabe) != 5)
                    throw new InvalidOperationException("Widget Woche");
                mini.Aktualisieren(new[] { new Aufgabe { Erledigt = true, GeplantAm = DateTime.Today } });
                schalter = (Button)mini.Controls.Find("WocheSchalter", true).Single();
                if (!schalter.Parent.Controls.Cast<Control>().Any(c => c.Text == "Alle Aufgaben für heute sind abgeschlossen."))
                    throw new InvalidOperationException("Widget abgeschlossen");
                mini.Aktualisieren(new Aufgabe[0]);
                schalter = (Button)mini.Controls.Find("WocheSchalter", true).Single();
                if (!schalter.Parent.Controls.Cast<Control>().Any(c => c.Text == "Für heute sind keine Aufgaben geplant."))
                    throw new InvalidOperationException("Widget leer");
                if (dashboard.Handle == IntPtr.Zero || dialog.Handle == IntPtr.Zero || mini.Handle == IntPtr.Zero)
                    throw new InvalidOperationException("Fenster");
            }
            return;
        }

        bool miniStart = args.Contains("--mini");
        bool neu;
        using (var miniSignal = new System.Threading.EventWaitHandle(false, System.Threading.EventResetMode.AutoReset, @"Local\Aufgabenmatrix_Mini"))
        using (var dashboardSignal = new System.Threading.EventWaitHandle(false, System.Threading.EventResetMode.AutoReset, @"Local\Aufgabenmatrix_Show"))
        using (var mutex = new System.Threading.Mutex(true, @"Local\Aufgabenmatrix_Dashboard", out neu))
        {
            if (!neu)
            {
                (miniStart ? miniSignal : dashboardSignal).Set();
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            string pfad = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Aufgabenmatrix", "Aufgaben.xml");
            List<Aufgabe> daten;
            try { daten = Speicher.Laden(pfad); }
            catch (Exception fehler)
            {
                MessageBox.Show("Die Aufgaben konnten nicht geladen werden.\n\n" + pfad + "\n\n" + fehler.Message,
                    "Aufgabenmatrix", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            using (var dashboard = new Dashboard(pfad, daten))
            using (var updates = new UpdateDienst(dashboard))
            using (var signalTimer = new Timer { Interval = 200 })
            {
                signalTimer.Tick += delegate
                {
                    if (miniSignal.WaitOne(0)) dashboard.MiniAnzeigen();
                    if (dashboardSignal.WaitOne(0)) dashboard.DashboardAnzeigen();
                };
                signalTimer.Start();
                if (miniStart)
                {
                    // Create the dashboard invisibly so all views share the same state and DPI.
                    var handle = dashboard.Handle;
                    dashboard.MiniAnzeigen();
                    using (var context = new ApplicationContext())
                    {
                        dashboard.FormClosed += delegate { context.ExitThread(); };
                        Application.Run(context);
                    }
                }
                else Application.Run(dashboard);
            }
        }
    }
}

class Dashboard : Form
{
    static readonly Color Tinte = Color.FromArgb(25, 38, 53);
    static readonly Color Hintergrund = Color.FromArgb(245, 247, 250);
    readonly string pfad;
    MiniFenster mini;
    bool wirdGeschlossen;
    internal void FuerUpdateSchliessen()
    {
        wirdGeschlossen = true;
        Close();
    }
    List<Aufgabe> daten;
    readonly FlowLayoutPanel[,] zellen = new FlowLayoutPanel[4, 4];
    readonly FlowLayoutPanel rangliste = NeueListe();
    readonly Panel matrixAusschnitt = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Margin = new Padding(0, 0, 15, 0) };
    readonly TableLayoutPanel matrix = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 5, RowCount = 7, Margin = Padding.Empty };
    readonly Button filterKnopf = new Button { Text = "Datumsfilter …", Dock = DockStyle.Fill, Enabled = false, Margin = new Padding(0, 3, 0, 5) };
    Datumsfilter filter = new Datumsfilter();
    readonly CheckBox erledigte = new CheckBox { Text = "Abgeschlossene anzeigen", AutoSize = true, Margin = new Padding(0, 12, 0, 8) };
    readonly Label status = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };

    public Dashboard(string pfad, List<Aufgabe> daten)
    {
        this.pfad = pfad;
        this.daten = daten;
        Text = "Aufgabenmatrix";
        Icon = Programm.AppIcon;
        Font = new Font("Segoe UI", 10);
        ForeColor = Tinte;
        BackColor = Hintergrund;
        MinimumSize = new Size(800, 570);
        ClientSize = new Size(1080, 720);
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;

        var seite = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(22, 14, 22, 10), ColumnCount = 2, RowCount = 3 };
        seite.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        seite.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 250));
        seite.RowStyles.Add(new RowStyle(SizeType.Absolute, 63));
        seite.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        seite.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        Controls.Add(seite);
        seite.Controls.Add(Ueberschrift("Aufgabenmatrix", 25), 0, 0);
        var neu = new Button { Text = "+ Aufgabe", Dock = DockStyle.Right, Width = 190, Margin = new Padding(0, 9, 0, 11),
            FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(27, 88, 83), ForeColor = Color.White };
        neu.FlatAppearance.BorderSize = 0;
        neu.Click += delegate { Bearbeiten(null); };
        var kopf = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false };
        neu.Dock = DockStyle.None;
        neu.Size = new Size(142, 40);
        var miniKnopf = new Button { Text = "Widget", Size = new Size(94, 40), Margin = new Padding(0, 9, 5, 0) };
        miniKnopf.Click += delegate { MiniAnzeigen(); };
        kopf.Controls.Add(neu);
        kopf.Controls.Add(miniKnopf);
        seite.Controls.Add(kopf, 1, 0);


        matrix.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 30));
        for (int i = 0; i < 4; i++) matrix.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        matrix.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        for (int i = 0; i < 4; i++) matrix.RowStyles.Add(new RowStyle(SizeType.Absolute, 90));
        matrix.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        matrix.RowStyles.Add(new RowStyle(SizeType.Absolute, 27));
        var oben = Ueberschrift("↑ Wichtigkeit", 11);
        matrix.Controls.Add(oben, 0, 0);
        matrix.SetColumnSpan(oben, 5);
        var unten = Achsentext("Dringlichkeit →");
        matrix.Controls.Add(unten, 1, 6);
        matrix.SetColumnSpan(unten, 4);
        for (int i = 0; i < 4; i++)
        {
            matrix.Controls.Add(Achsentext(i.ToString()), 0, 4 - i);
            matrix.Controls.Add(Achsentext(i.ToString()), i + 1, 5);
        }

        for (int y = 0; y < 4; y++)
        for (int x = 0; x < 4; x++)
        {
            bool wichtig = y >= 2;
            bool dringend = x >= 2;
            Color farbe = wichtig ? (dringend ? Color.FromArgb(252, 227, 222) : Color.FromArgb(219, 239, 230))
                : (dringend ? Color.FromArgb(252, 238, 199) : Color.FromArgb(230, 234, 243));
            var feld = new Panel { Dock = DockStyle.Fill, Margin = new Padding(x == 2 ? 5 : 2, y == 1 ? 5 : 2, 2, 2), BackColor = farbe };
            var liste = NeueListe();
            liste.AutoScroll = false;
            zellen[x, y] = liste;
            feld.Controls.Add(liste);
            if ((x == 0 || x == 2) && (y == 3 || y == 1))
            {
                string name = wichtig ? (dringend ? "A  Sofort erledigen" : "B  Einplanen")
                    : (dringend ? "C  Delegieren" : "D  Zurückstellen");
                var label = Ueberschrift(name, 9);
                label.Dock = DockStyle.Top;
                label.Height = 23;
                label.Padding = new Padding(6, 0, 0, 0);
                feld.Controls.Add(label);
            }
            matrix.Controls.Add(feld, x + 1, 4 - y);
        }
        matrixAusschnitt.Controls.Add(matrix);
        matrixAusschnitt.Resize += delegate { MatrixAnpassen(); };
        seite.Controls.Add(matrixAusschnitt, 0, 1);

        var rechts = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 5, ColumnCount = 1, Padding = new Padding(10, 4, 10, 5), BackColor = Color.White };
        rechts.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        rechts.RowStyles.Add(new RowStyle(SizeType.Absolute, 25));
        rechts.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        rechts.RowStyles.Add(new RowStyle(SizeType.Absolute, 37));
        rechts.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        rechts.Controls.Add(Ueberschrift("Prioritäten", 16), 0, 0);
        rechts.Controls.Add(new Label { Text = "Dringl. + 1,5 × Wichtigkeit", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9) }, 0, 1);
        rechts.Controls.Add(erledigte, 0, 2);
        rechts.Controls.Add(filterKnopf, 0, 3);
        rechts.Controls.Add(rangliste, 0, 4);
        erledigte.CheckedChanged += delegate { filterKnopf.Enabled = erledigte.Checked; Aktualisieren(); };
        filterKnopf.Click += delegate
        {
            using (var dialog = new FilterDialog(filter))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                filter = dialog.Ergebnis;
                filterKnopf.Text = filter.Aktiv ? "Datumsfilter aktiv …" : "Datumsfilter …";
                Aktualisieren();
            }
        };
        seite.Controls.Add(rechts, 1, 1);
        seite.Controls.Add(status, 0, 2);
        seite.SetColumnSpan(status, 2);
        Aktualisieren();
    }

    static Label Ueberschrift(string text, int groesse)
    {
        return new Label { Text = text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", groesse, FontStyle.Bold), AutoEllipsis = true };
    }

    static Label Achsentext(string text)
    {
        return new Label { Text = text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter };
    }

    static FlowLayoutPanel NeueListe()
    {
        var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };
        panel.SizeChanged += delegate
        {
            panel.SuspendLayout();
            foreach (Control element in panel.Controls) element.Width = Kartenbreite(panel);
            panel.ResumeLayout();
        };
        return panel;
    }

    static int Kartenbreite(FlowLayoutPanel panel)
    {
        return Math.Max(1, panel.Width - (panel.AutoScroll ? SystemInformation.VerticalScrollBarWidth : 0) - 8);
    }

    void Karte(FlowLayoutPanel panel, Aufgabe aufgabe)
    {
        var knopf = new Aufgabenkarte { Text = (aufgabe.Erledigt ? "✓ " : "") + aufgabe.Prioritaet + "  " + aufgabe.Titel,
            AccessibleName = aufgabe.Titel + ", Priorität " + aufgabe.Prioritaet + (aufgabe.Erledigt ? ", abgeschlossen" : ""),
            Width = Kartenbreite(panel), Margin = new Padding(4, 2, 4, 2),
            TextAlign = ContentAlignment.MiddleLeft, FlatStyle = FlatStyle.Flat, BackColor = Color.White,
            ForeColor = aufgabe.Erledigt ? Color.DimGray : Tinte, UseMnemonic = false };
        knopf.FlatAppearance.BorderColor = Color.FromArgb(209, 218, 227);
        knopf.Click += delegate { Bearbeiten(aufgabe); };
        panel.Controls.Add(knopf);
        knopf.GroesseAnpassen();
    }

    void Aktualisieren()
    {
        var listen = zellen.Cast<FlowLayoutPanel>().Concat(new[] { rangliste }).ToList();
        foreach (var panel in listen)
        {
            panel.SuspendLayout();
            while (panel.Controls.Count > 0) panel.Controls[0].Dispose();
        }
        foreach (var aufgabe in Sortiert(daten.Where(a => !a.Erledigt || (erledigte.Checked && filter.Passt(a)))))
        {
            Karte(zellen[aufgabe.Dringlichkeit, aufgabe.Wichtigkeit], aufgabe);
            Karte(rangliste, aufgabe);
        }
        foreach (var panel in listen) panel.ResumeLayout();
        int fertig = daten.Count(a => a.Erledigt);
        MatrixAnpassen();
        if (mini != null) mini.Aktualisieren(WidgetPrioritaeten());
        status.Text = (daten.Count - fertig) + " offen   ·   " + fertig + " abgeschlossen   ·   0 = nicht wichtig / dringlich, 3 = sehr wichtig / dringlich";
    }

    void MatrixAnpassen()
    {
        if (zellen[3, 3] == null || matrixAusschnitt.ClientSize.Height < 100) return;
        int achsen = (int)(matrix.RowStyles[0].Height + matrix.RowStyles[5].Height + matrix.RowStyles[6].Height);
        int minimum = Math.Max(55, (matrixAusschnitt.ClientSize.Height - achsen - 1) / 4);
        int gesamt = achsen;
        for (int y = 0; y < 4; y++)
        {
            int hoehe = minimum;
            for (int x = 0; x < 4; x++)
            {
                var liste = zellen[x, y];
                var feld = liste.Parent;
                int kopf = feld.Controls.OfType<Label>().Sum(l => l.Height);
                int karten = liste.Controls.Cast<Control>().Sum(k => k.Height + k.Margin.Vertical);
                hoehe = Math.Max(hoehe, feld.Margin.Vertical + kopf + karten + 2);
            }
            matrix.RowStyles[4 - y].Height = hoehe;
            gesamt += hoehe;
        }
        matrix.Height = gesamt;
    }

    IEnumerable<Aufgabe> WidgetPrioritaeten()
    {
        return Sortiert(daten);
    }

    static IOrderedEnumerable<Aufgabe> Sortiert(IEnumerable<Aufgabe> aufgaben)
    {
        return aufgaben.OrderBy(a => a.Erledigt).ThenByDescending(a => a.PrioritaetDoppelt)
            .ThenByDescending(a => a.Dringlichkeit).ThenBy(a => a.Titel, StringComparer.CurrentCultureIgnoreCase);
    }

    internal void DashboardAnzeigen()
    {
        Show();
        if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
        Activate();
    }

    internal void MiniAnzeigen()
    {
        if (mini == null)
        {
            mini = new MiniFenster(DashboardAnzeigen, Bearbeiten);
            mini.FormClosed += delegate
            {
                mini = null;
                if (!Visible && !wirdGeschlossen) Close();
            };
            mini.Aktualisieren(WidgetPrioritaeten());
        }
        if (!mini.Visible) mini.Show();
        if (mini.WindowState == FormWindowState.Minimized) mini.WindowState = FormWindowState.Normal;
        mini.Activate();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing && !wirdGeschlossen && Visible && mini != null && !mini.IsDisposed)
        {
            e.Cancel = true;
            Hide();
        }
        base.OnFormClosing(e);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        wirdGeschlossen = true;
        if (mini != null) mini.Close();
        base.OnFormClosed(e);
    }

    void Bearbeiten(Aufgabe aufgabe)
    {
        using (var dialog = new AufgabeDialog(aufgabe))
        {
            if (dialog.ShowDialog(mini != null && mini.ContainsFocus ? (IWin32Window)mini : this) != DialogResult.OK) return;
            dialog.Ergebnis.DatumUebernehmen(aufgabe, DateTime.Today);
            var neueDaten = new List<Aufgabe>(daten);
            if (aufgabe == null) neueDaten.Add(dialog.Ergebnis);
            else neueDaten[daten.IndexOf(aufgabe)] = dialog.Ergebnis;
            try { Speicher.Sichern(pfad, neueDaten); }
            catch (Exception fehler)
            {
                MessageBox.Show(this, "Speichern fehlgeschlagen.\n\n" + fehler.Message,
                    "Aufgabenmatrix", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            daten = neueDaten;
            Aktualisieren();
        }
    }
}

sealed class Aufgabenkarte : Button
{
    internal static readonly StringFormat Format = new StringFormat { Trimming = StringTrimming.None };

    internal void GroesseAnpassen()
    {
        if (Width < 16 || IsDisposed) return;
        using (var grafik = CreateGraphics())
        {
            int umbruch = (int)Math.Ceiling(grafik.MeasureString(Text, Font, Width - 16, Format).Height);
            int ziel = Math.Max(31, umbruch + 12);
            if (Height != ziel) Height = ziel;
        }
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        GroesseAnpassen();
    }

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        GroesseAnpassen();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        GroesseAnpassen();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        string text = Text;
        // The themed button paints its border and interaction states. Text is laid out separately.
        var adapter = e.Graphics;
        Color farbe = ClientRectangle.Contains(PointToClient(Cursor.Position)) ? Color.FromArgb(229, 241, 238) : BackColor;
        using (var hintergrund = new SolidBrush(farbe)) adapter.FillRectangle(hintergrund, ClientRectangle);
        using (var rand = new Pen(FlatAppearance.BorderColor)) adapter.DrawRectangle(rand, 0, 0, Width - 1, Height - 1);
        using (var pinsel = new SolidBrush(ForeColor))
            adapter.DrawString(text, Font, pinsel, new RectangleF(8, 6, Math.Max(1, Width - 16), Math.Max(1, Height - 10)), Format);
        if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(adapter, Rectangle.Inflate(ClientRectangle, -2, -2));
    }
}

sealed class Datumsfilter
{
    internal bool NachAbschluss;
    internal DateTime? Von;
    internal DateTime? Bis;
    internal bool Aktiv { get { return Von.HasValue || Bis.HasValue; } }

    internal bool Passt(Aufgabe aufgabe)
    {
        if (!Aktiv) return true;
        DateTime? datum = NachAbschluss ? aufgabe.AbgeschlossenAm : aufgabe.ErstelltAm;
        return datum.HasValue && (!Von.HasValue || datum.Value.Date >= Von.Value.Date)
            && (!Bis.HasValue || datum.Value.Date <= Bis.Value.Date);
    }
}

sealed class FilterDialog : Form
{
    readonly ComboBox feld = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
    readonly DateTimePicker von = new DateTimePicker { Dock = DockStyle.Fill, Format = DateTimePickerFormat.Short, ShowCheckBox = true };
    readonly DateTimePicker bis = new DateTimePicker { Dock = DockStyle.Fill, Format = DateTimePickerFormat.Short, ShowCheckBox = true };
    internal Datumsfilter Ergebnis { get; private set; }

    internal FilterDialog(Datumsfilter filter)
    {
        Text = "Abgeschlossene Aufgaben filtern";
        Icon = Programm.AppIcon;
        Font = new Font("Segoe UI", 10);
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(445, 247);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 2, RowCount = 5 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 3; i++) layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 43));
        var namen = new[] { "Datum", "Von", "Bis" };
        for (int i = 0; i < namen.Length; i++)
            layout.Controls.Add(new Label { Text = namen[i], Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, i);
        feld.Items.AddRange(new[] { "Erstellt am", "Abgeschlossen am" });
        feld.SelectedIndex = filter.NachAbschluss ? 1 : 0;
        von.Value = filter.Von ?? DateTime.Today;
        bis.Value = filter.Bis ?? DateTime.Today;
        von.Checked = filter.Von.HasValue;
        bis.Checked = filter.Bis.HasValue;
        layout.Controls.Add(feld, 1, 0);
        layout.Controls.Add(von, 1, 1);
        layout.Controls.Add(bis, 1, 2);
        var hinweis = new Label { Text = "Aktiviere ein Datum zum Filtern. Aufgaben ohne bekanntes Datum erscheinen ohne Datumsfilter.", Dock = DockStyle.Fill };
        layout.Controls.Add(hinweis, 0, 3);
        layout.SetColumnSpan(hinweis, 2);
        var aktionen = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false };
        var anwenden = new Button { Text = "Anwenden", Width = 94, Height = 30 };
        var zurueck = new Button { Text = "Zurücksetzen", Width = 112, Height = 30 };
        var abbrechen = new Button { Text = "Abbrechen", Width = 99, Height = 30, DialogResult = DialogResult.Cancel };
        aktionen.Controls.Add(anwenden);
        aktionen.Controls.Add(abbrechen);
        aktionen.Controls.Add(zurueck);
        layout.Controls.Add(aktionen, 0, 4);
        layout.SetColumnSpan(aktionen, 2);
        Controls.Add(layout);
        AcceptButton = anwenden;
        CancelButton = abbrechen;
        anwenden.Click += delegate
        {
            if (von.Checked && bis.Checked && von.Value.Date > bis.Value.Date)
            {
                MessageBox.Show(this, "Das Von-Datum muss vor dem Bis-Datum liegen oder mit ihm übereinstimmen.", Text);
                return;
            }
            Ergebnis = new Datumsfilter { NachAbschluss = feld.SelectedIndex == 1,
                Von = von.Checked ? von.Value.Date : (DateTime?)null, Bis = bis.Checked ? bis.Value.Date : (DateTime?)null };
            DialogResult = DialogResult.OK;
        };
        zurueck.Click += delegate { Ergebnis = new Datumsfilter(); DialogResult = DialogResult.OK; };
    }
}

class MiniFenster : Form
{
    static readonly Color Tinte = Color.FromArgb(21, 48, 41);
    static readonly Color Gedimmt = Color.FromArgb(76, 100, 91);
    static readonly Color Flaeche = Color.FromArgb(237, 244, 240);
    readonly FlowLayoutPanel karten;
    readonly Label untertitel;
    readonly Action<Aufgabe> bearbeiten;
    readonly Timer tageswechsel = new Timer { Interval = 30000 };
    List<Aufgabe> daten = new List<Aufgabe>();
    DateTime angezeigterTag;
    bool wocheOffen;
    readonly Font titelSchrift = new Font("Segoe UI", 10, FontStyle.Bold);
    readonly Font infoSchrift = new Font("Segoe UI", 8.5f);

    public MiniFenster(Action dashboard, Action<Aufgabe> bearbeiten)
    {
        this.bearbeiten = bearbeiten;
        Text = "Aufgaben-Widget";
        Icon = Programm.AppIcon;
        Font = new Font("Segoe UI", 9);
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(367, 430);
        Load += delegate { ClientSize = new Size(Skaliert(367), Skaliert(405)); };
        MinimumSize = new Size(325, 280);
        BackColor = Flaeche;
        ForeColor = Tinte;
        StartPosition = FormStartPosition.Manual;
        Shown += delegate
        {
            var bereich = Screen.FromPoint(Cursor.Position).WorkingArea;
            Location = new Point(Math.Max(bereich.Left, bereich.Right - Width - 16), bereich.Top + 16);
        };

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(14, 14, 14, 8), ColumnCount = 1, RowCount = 3 };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        var kopf = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Tinte, Padding = new Padding(12, 5, 10, 5),
            Margin = new Padding(0, 0, 0, 8), RowCount = 2, ColumnCount = 2 };
        kopf.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 44));
        kopf.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        kopf.RowStyles.Add(new RowStyle(SizeType.Percent, 58));
        kopf.RowStyles.Add(new RowStyle(SizeType.Percent, 42));
        var symbol = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.CenterImage, Image = new Icon(Programm.AppIcon, 32, 32).ToBitmap() };
        kopf.Controls.Add(symbol, 0, 0);
        kopf.SetRowSpan(symbol, 2);
        kopf.Controls.Add(new Label { Text = "Aufgaben im Fokus", Font = new Font("Segoe UI", 14, FontStyle.Bold),
            ForeColor = Color.White, Dock = DockStyle.Fill, TextAlign = ContentAlignment.BottomLeft, AutoEllipsis = true }, 1, 0);
        untertitel = new Label { ForeColor = Color.FromArgb(185, 218, 204), Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        kopf.Controls.Add(untertitel, 1, 1);
        layout.Controls.Add(kopf, 0, 0);

        karten = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true,
            Margin = Padding.Empty };
        karten.ClientSizeChanged += delegate { KartenbreiteAnpassen(); };
        layout.Controls.Add(karten, 0, 1);
        var aktionen = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = Padding.Empty, Padding = new Padding(0, 7, 0, 0) };
        var knopf = new Button { Text = "Dashboard öffnen", AutoSize = true, Height = 31, FlatStyle = FlatStyle.Flat,
            BackColor = Tinte, ForeColor = Color.White, Margin = new Padding(0, 0, 7, 0) };
        knopf.FlatAppearance.BorderSize = 0;
        knopf.Click += delegate { dashboard(); };
        var oben = new CheckBox { Text = "Im Vordergrund", AutoSize = true, Margin = new Padding(8, 7, 0, 0) };
        oben.CheckedChanged += delegate { TopMost = oben.Checked; };
        aktionen.Controls.Add(knopf);
        aktionen.Controls.Add(oben);
        layout.Controls.Add(aktionen, 0, 2);
        Controls.Add(layout);
        TageswechselStarten();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            tageswechsel.Dispose();
            titelSchrift.Dispose();
            infoSchrift.Dispose();
        }
        base.Dispose(disposing);
    }

    int Skaliert(int wert)
    {
        return (int)Math.Round(wert * CurrentAutoScaleDimensions.Width / 96f);
    }

    void KartenbreiteAnpassen()
    {
        int breite = Math.Max(1, karten.Width - SystemInformation.VerticalScrollBarWidth - 1);
        using (var grafik = karten.CreateGraphics())
        {
            foreach (Control karte in karten.Controls)
            {
                karte.Width = breite;
                var aufgabe = karte.Tag as Aufgabe;
                if (aufgabe == null) continue;
                int titelBreite = Math.Max(1, breite - Skaliert(75));
                int titelHoehe = (int)Math.Ceiling(grafik.MeasureString(aufgabe.Titel, titelSchrift, titelBreite, Aufgabenkarte.Format).Height);
                karte.Height = Math.Max(Skaliert(49), titelHoehe + Skaliert(29));
            }
        }
    }

    void TageswechselStarten()
    {
        tageswechsel.Tick += delegate
        {
            if (angezeigterTag != DateTime.Today) NeuZeichnen(DateTime.Today);
        };
        tageswechsel.Start();
    }

    public void Aktualisieren(IEnumerable<Aufgabe> aufgaben)
    {
        daten = aufgaben.ToList();
        NeuZeichnen(DateTime.Today);
    }

    internal static DateTime Wochenbeginn(DateTime datum)
    {
        return datum.Date.AddDays(-((int)datum.DayOfWeek + 6) % 7);
    }

    internal static string HeuteHinweis(int gesamt, int offen)
    {
        if (gesamt == 0) return "Für heute sind keine Aufgaben geplant.";
        if (offen == 0) return "Alle Aufgaben für heute sind abgeschlossen.";
        return offen == 1 ? "1 offene Aufgabe heute" : offen + " offene Aufgaben heute";
    }

    void NeuZeichnen(DateTime heute)
    {
        angezeigterTag = heute;
        var heutige = daten.Where(a => a.GeplantAm.HasValue && a.GeplantAm.Value.Date == heute).ToList();
        var heuteOffen = heutige.Where(a => !a.Erledigt).ToList();
        DateTime wochenstart = Wochenbeginn(heute);
        DateTime wochenende = wochenstart.AddDays(7);
        var woche = daten.Where(a => !a.Erledigt && a.GeplantAm.HasValue &&
            a.GeplantAm.Value.Date >= wochenstart && a.GeplantAm.Value.Date < wochenende &&
            a.GeplantAm.Value.Date != heute).ToList();

        karten.SuspendLayout();
        while (karten.Controls.Count > 0) karten.Controls[0].Dispose();
        untertitel.Text = "Heute · " + heute.ToString("dd.MM.yyyy");
        karten.Controls.Add(new Label { Text = HeuteHinweis(heutige.Count, heuteOffen.Count),
            Height = Skaliert(heuteOffen.Count == 0 ? 46 : 25), Margin = Padding.Empty,
            AutoEllipsis = false, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Gedimmt });
        foreach (var aufgabe in heuteOffen) KarteHinzufuegen(aufgabe, false);

        var wocheKnopf = new Button { Text = (wocheOffen ? "▾" : "▸") + "  Diese Woche (" + woche.Count + ")",
            Height = Skaliert(33), Margin = new Padding(0, Skaliert(6), 0, Skaliert(4)), FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(218, 234, 224), ForeColor = Tinte, TextAlign = ContentAlignment.MiddleLeft };
        wocheKnopf.FlatAppearance.BorderSize = 0;
        wocheKnopf.AccessibleName = "Diese Woche, " + woche.Count + " offene Aufgaben, " + (wocheOffen ? "einklappen" : "ausklappen");
        wocheKnopf.Click += delegate
        {
            wocheOffen = !wocheOffen;
            NeuZeichnen(heute);
            var schalter = karten.Controls.Cast<Control>().First(c => c.Name == "WocheSchalter");
            schalter.Focus();
            karten.ScrollControlIntoView(schalter);
        };
        wocheKnopf.Name = "WocheSchalter";
        karten.Controls.Add(wocheKnopf);
        if (wocheOffen)
        {
            if (woche.Count == 0)
                karten.Controls.Add(new Label { Text = "Keine weiteren offenen Aufgaben diese Woche.", Height = Skaliert(46),
                    Margin = Padding.Empty, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Gedimmt });
            foreach (var aufgabe in woche) KarteHinzufuegen(aufgabe, true);
        }
        KartenbreiteAnpassen();
        karten.ResumeLayout();
    }

    void KarteHinzufuegen(Aufgabe aufgabe, bool wochendatumZeigen)
    {
        var karte = new Button { Tag = aufgabe, Height = Skaliert(49), Margin = new Padding(0, 0, 0, Skaliert(4)), BackColor = Color.White,
            FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, AccessibleName = aufgabe.Titel + ", Priorität " + aufgabe.Prioritaet };
        karte.FlatAppearance.BorderSize = 0;
        karte.FlatAppearance.MouseOverBackColor = Color.FromArgb(223, 238, 230);
        karte.Click += delegate { bearbeiten(aufgabe); };
        karte.Paint += delegate(object sender, PaintEventArgs e) { KarteZeichnen(e.Graphics, karte, aufgabe, wochendatumZeigen); };
        karten.Controls.Add(karte);
    }

    void KarteZeichnen(Graphics grafik, Button karte, Aufgabe aufgabe, bool wochendatumZeigen)
    {
        bool wichtig = aufgabe.Wichtigkeit >= 2;
        bool dringend = aufgabe.Dringlichkeit >= 2;
        Color ton = wichtig ? (dringend ? Color.FromArgb(252, 221, 212) : Color.FromArgb(207, 238, 220))
            : (dringend ? Color.FromArgb(249, 233, 189) : Color.FromArgb(225, 233, 238));
        string klasse = wichtig ? (dringend ? "A" : "B") : (dringend ? "C" : "D");
        var badge = new Rectangle(Skaliert(10), Skaliert(9), Skaliert(45), Skaliert(31));
        using (var pinsel = new SolidBrush(ton)) grafik.FillRectangle(pinsel, badge);
        TextRenderer.DrawText(grafik, aufgabe.Prioritaet, titelSchrift, badge, Tinte,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        int start = Skaliert(65);
        int breite = Math.Max(0, karte.Width - start - Skaliert(10));
        var flags = TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
        using (var pinsel = new SolidBrush(Tinte))
            grafik.DrawString(aufgabe.Titel, titelSchrift, pinsel, new RectangleF(start, Skaliert(5), breite, karte.Height - Skaliert(26)), Aufgabenkarte.Format);
                string info = wochendatumZeigen
            ? aufgabe.GeplantAm.Value.ToString("ddd dd.MM.") + "  ·  " + klasse
            : klasse + "  ·  Dringlich " + aufgabe.Dringlichkeit + "  ·  Wichtig " + aufgabe.Wichtigkeit;
        TextRenderer.DrawText(grafik, info, infoSchrift, new Rectangle(start, karte.Height - Skaliert(22), breite, Skaliert(16)), Gedimmt, flags);
        if (karte.Focused && ShowFocusCues)
            ControlPaint.DrawFocusRectangle(grafik, Rectangle.Inflate(karte.ClientRectangle, -2, -2));
    }
}

class AufgabeDialog : Form
{
    readonly TextBox titel = new TextBox { Dock = DockStyle.Fill, MaxLength = 200 };
    readonly TextBox notizen = new TextBox { Dock = DockStyle.Fill, Multiline = true, AcceptsReturn = true, ScrollBars = ScrollBars.Vertical };
    readonly ComboBox dringlichkeit = Auswahl("dringlich");
    readonly ComboBox wichtigkeit = Auswahl("wichtig");
    readonly DateTimePicker geplant = new DateTimePicker { Dock = DockStyle.Fill, Format = DateTimePickerFormat.Short, ShowCheckBox = true };
    readonly CheckBox fertig = new CheckBox { Text = "Abgeschlossen", AutoSize = true };
    readonly Label prioritaet = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
    public Aufgabe Ergebnis { get; private set; }

    public AufgabeDialog(Aufgabe aufgabe)
    {
        Icon = Programm.AppIcon;
        Text = aufgabe == null ? "Aufgabe anlegen" : "Aufgabe bearbeiten";
        Font = new Font("Segoe UI", 10);
        ClientSize = new Size(545, 481);
        MinimumSize = new Size(450, 365);
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.Dpi;
        MinimizeBox = false;
        ShowInTaskbar = false;

        var raster = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 9, Padding = new Padding(19, 14, 19, 13) };
        raster.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 122));
        raster.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (int hoehe in new[] { 36, 36, 36, 36, 30, 25 }) raster.RowStyles.Add(new RowStyle(SizeType.Absolute, hoehe));
        raster.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        raster.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        raster.RowStyles.Add(new RowStyle(SizeType.Absolute, 39));
        Controls.Add(raster);
        Zeile(raster, "Titel", titel, 0);
        Zeile(raster, "Dringlichkeit", dringlichkeit, 1);
        Zeile(raster, "Wichtigkeit", wichtigkeit, 2);
        Zeile(raster, "Aufgabendatum", geplant, 3);
        raster.Controls.Add(prioritaet, 1, 4);
        if (aufgabe != null)
        {
            string erstellt = aufgabe.ErstelltAm.HasValue ? aufgabe.ErstelltAm.Value.ToShortDateString() : "unbekannt";
            string abschluss = aufgabe.AbgeschlossenAm.HasValue ? aufgabe.AbgeschlossenAm.Value.ToShortDateString() : "unbekannt";
            var datenText = new Label { Text = "Erstellt " + erstellt + (aufgabe.Erledigt ? "   ·   Abgeschlossen " + abschluss : ""),
                Dock = DockStyle.Fill, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft };
            raster.RowCount = 10;
            raster.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
            raster.Controls.Add(datenText, 0, 9);
            raster.SetColumnSpan(datenText, 2);
        }
        raster.Controls.Add(new Label { Text = "Details und Notizen", Dock = DockStyle.Fill }, 0, 5);
        raster.SetColumnSpan(raster.GetControlFromPosition(0, 5), 2);
        raster.Controls.Add(notizen, 0, 6);
        raster.SetColumnSpan(notizen, 2);
        raster.Controls.Add(fertig, 0, 7);
        raster.SetColumnSpan(fertig, 2);
        var aktionen = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false };
        var speichern = new Button { Text = "Speichern", Width = 112, Height = 30 };
        var abbrechen = new Button { Text = "Abbrechen", Width = 112, Height = 30, DialogResult = DialogResult.Cancel };
        aktionen.Controls.Add(speichern);
        aktionen.Controls.Add(abbrechen);
        raster.Controls.Add(aktionen, 0, 8);
        raster.SetColumnSpan(aktionen, 2);
        AcceptButton = speichern;
        CancelButton = abbrechen;

        titel.Text = aufgabe == null ? "" : aufgabe.Titel;
        notizen.Text = aufgabe == null ? "" : aufgabe.Notizen;
        dringlichkeit.SelectedIndex = aufgabe == null ? 0 : aufgabe.Dringlichkeit;
        wichtigkeit.SelectedIndex = aufgabe == null ? 0 : aufgabe.Wichtigkeit;
        geplant.Value = aufgabe == null ? DateTime.Today : aufgabe.GeplantAm ?? DateTime.Today;
        geplant.Checked = aufgabe == null || aufgabe.GeplantAm.HasValue;
        fertig.Checked = aufgabe != null && aufgabe.Erledigt;
        dringlichkeit.SelectedIndexChanged += delegate { Vorschau(); };
        wichtigkeit.SelectedIndexChanged += delegate { Vorschau(); };
        Vorschau();
        speichern.Click += delegate
        {
            if (String.IsNullOrWhiteSpace(titel.Text))
            {
                MessageBox.Show(this, "Bitte gib einen Titel ein.", "Aufgabe");
                titel.Focus();
                return;
            }
            Ergebnis = Werte();
            DialogResult = DialogResult.OK;
        };
        ActiveControl = titel;
    }

    static ComboBox Auswahl(string eigenschaft)
    {
        var auswahl = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        auswahl.Items.AddRange(new[] { "0 · Nicht " + eigenschaft, "1 · Leicht " + eigenschaft,
            "2 · " + Char.ToUpper(eigenschaft[0]) + eigenschaft.Substring(1), "3 · Sehr " + eigenschaft });
        return auswahl;
    }

    static void Zeile(TableLayoutPanel raster, string text, Control eingabe, int zeile)
    {
        raster.Controls.Add(new Label { Text = text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, zeile);
        raster.Controls.Add(eingabe, 1, zeile);
    }

    Aufgabe Werte()
    {
        return new Aufgabe { Titel = titel.Text.Trim(), Notizen = notizen.Text, Erledigt = fertig.Checked,
            Dringlichkeit = dringlichkeit.SelectedIndex, Wichtigkeit = wichtigkeit.SelectedIndex,
            GeplantAm = geplant.Checked ? geplant.Value.Date : (DateTime?)null };
    }

    void Vorschau()
    {
        prioritaet.Text = "Priorität  " + Werte().Prioritaet + " / 7,5";
    }
}
