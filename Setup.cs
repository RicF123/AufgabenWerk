using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

static class Setup
{
    const string InstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Aufgabenmatrix";
    const string AppName = "Aufgabenmatrix.exe";
    const string SetupName = "Aufgabenmatrix-Setup.exe";
    const string DashboardLink = "Aufgabenmatrix.lnk";
    const string WidgetLink = "Aufgabenmatrix - Desktop-Widget.lnk";
    static readonly string InstallDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Aufgabenmatrix");
    static readonly string Start = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
    static readonly string Desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);

    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--test")
        {
            try { Test(Path.GetFullPath(args[1])); return 0; }
            catch (Exception fehler) { Console.Error.WriteLine(fehler); return 1; }
        }

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        try
        {
            if (args.Length == 1 && args[0] == "--uninstall")
            {
                if (MessageBox.Show("Aufgabenmatrix deinstallieren? Deine Aufgaben und Notizen bleiben gespeichert.",
                    "Aufgabenmatrix", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return 0;
                var helper = Path.Combine(Path.GetTempPath(), "Aufgabenmatrix-Uninstall-" + Guid.NewGuid().ToString("N") + ".exe");
                File.Copy(Application.ExecutablePath, helper);
                Process.Start(helper, "--finish-uninstall " + Process.GetCurrentProcess().Id);
                return 0;
            }
            int updateProzess;
            if (args.Length == 2 && args[0] == "--update" && Int32.TryParse(args[1], out updateProzess))
            {
                WarteAufProzess(updateProzess);
                bool desktopLink = File.Exists(Path.Combine(Desktop, WidgetLink));
                Installieren(InstallDir, Start, Desktop, desktopLink);
                Registrieren();
                Process.Start(Path.Combine(InstallDir, AppName));
                return 0;
            }

            int elternProzess;
            if (args.Length == 2 && args[0] == "--finish-uninstall" && Int32.TryParse(args[1], out elternProzess))
            {
                WarteAufProzess(elternProzess);
                Entfernen(InstallDir, Start, Desktop);
                Registry.CurrentUser.DeleteSubKeyTree(InstallKey, false);
                MessageBox.Show("Aufgabenmatrix wurde deinstalliert.", "Aufgabenmatrix");
                return 0;
            }
            using (var fenster = new SetupFenster())
                Application.Run(fenster);
            return 0;
        }
        catch (Exception fehler)
        {
            MessageBox.Show(fehler.Message, "Aufgabenmatrix Setup", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }

    static void WarteAufProzess(int id)
    {
        try
        {
            using (var prozess = Process.GetProcessById(id))
                if (!prozess.WaitForExit(15000)) throw new IOException("Die Aufgabenmatrix ist noch geöffnet.");
        }
        catch (ArgumentException) { }
    }

    static void KopiereApp(string ziel)
    {
        string temp = ziel + ".neu";
        try
        {
            using (var quelle = Assembly.GetExecutingAssembly().GetManifestResourceStream("Aufgabenmatrix.App"))
            using (var datei = File.Create(temp))
                quelle.CopyTo(datei);

            if (File.Exists(ziel)) File.Replace(temp, ziel, null);
            else File.Move(temp, ziel);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    static void Installieren(string ordner, string start, string desktop, bool desktopLink)
    {
        Directory.CreateDirectory(ordner);
        string app = Path.Combine(ordner, AppName);
        try { KopiereApp(app); }
        catch (IOException fehler)
        {
            throw new IOException("Die App konnte nicht kopiert werden. Schließe eine geöffnete Aufgabenmatrix und ihr Widget und versuche es erneut.\n\n" + fehler.Message, fehler);
        }
        string setup = Path.Combine(ordner, SetupName);
        if (!String.Equals(Application.ExecutablePath, setup, StringComparison.OrdinalIgnoreCase))
            File.Copy(Application.ExecutablePath, setup, true);
        Directory.CreateDirectory(start);
        Shortcut(Path.Combine(start, DashboardLink), app, "");
        Shortcut(Path.Combine(start, WidgetLink), app, "--mini");
        if (desktopLink)
        {
            Directory.CreateDirectory(desktop);
            Shortcut(Path.Combine(desktop, WidgetLink), app, "--mini");
        }
        else File.Delete(Path.Combine(desktop, WidgetLink));
    }

    static void Entfernen(string ordner, string start, string desktop)
    {
        File.Delete(Path.Combine(ordner, AppName));
        File.Delete(Path.Combine(ordner, SetupName));
        File.Delete(Path.Combine(start, DashboardLink));
        File.Delete(Path.Combine(start, WidgetLink));
        File.Delete(Path.Combine(desktop, WidgetLink));
        if (Directory.Exists(ordner) && Directory.GetFileSystemEntries(ordner).Length == 0) Directory.Delete(ordner);
    }

    static void Shortcut(string link, string app, string argumente)
    {
        object shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", true));
        try
        {
            var typ = shell.GetType();
            object verknuepfung = typ.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { link });
            try
            {
                var ziel = verknuepfung.GetType();
                ziel.InvokeMember("TargetPath", BindingFlags.SetProperty, null, verknuepfung, new object[] { app });
                ziel.InvokeMember("Arguments", BindingFlags.SetProperty, null, verknuepfung, new object[] { argumente });
                ziel.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, verknuepfung, new object[] { Path.GetDirectoryName(app) });
                ziel.InvokeMember("IconLocation", BindingFlags.SetProperty, null, verknuepfung, new object[] { app + ",0" });
                ziel.InvokeMember("Save", BindingFlags.InvokeMethod, null, verknuepfung, null);
            }
            finally { Marshal.ReleaseComObject(verknuepfung); }
        }
        finally { Marshal.ReleaseComObject(shell); }
    }

    static void Registrieren()
    {
        string app = Path.Combine(InstallDir, AppName);
        string setup = Path.Combine(InstallDir, SetupName);
        using (var key = Registry.CurrentUser.CreateSubKey(InstallKey))
        {
            key.SetValue("DisplayName", "Aufgabenmatrix");
            key.SetValue("DisplayVersion", "1.4.0");
            key.SetValue("DisplayIcon", app);
            key.SetValue("InstallLocation", InstallDir);
            key.SetValue("UninstallString", "\"" + setup + "\" --uninstall");
            key.SetValue("NoModify", 1);
            key.SetValue("NoRepair", 1);
        }
    }

    static void Test(string root)
    {
        string install = Path.Combine(root, "Mit Leerzeichen", "Aufgabenmatrix");
        string start = Path.Combine(root, "Startmenü");
        string desktop = Path.Combine(root, "Desktop");
        Installieren(install, start, desktop, true);
        using (var app = File.OpenRead(Path.Combine(install, AppName)))
        using (var res = Assembly.GetExecutingAssembly().GetManifestResourceStream("Aufgabenmatrix.App"))
        using (var sha = System.Security.Cryptography.SHA256.Create())
            if (!System.Collections.StructuralComparisons.StructuralEqualityComparer.Equals(sha.ComputeHash(app), sha.ComputeHash(res))) throw new IOException("Paketinhalt.");
        if (!File.Exists(Path.Combine(start, DashboardLink)) || !File.Exists(Path.Combine(start, WidgetLink)) ||
            !File.Exists(Path.Combine(desktop, WidgetLink))) throw new IOException("Verknüpfungen.");
        Installieren(install, start, desktop, false);
        if (File.Exists(Path.Combine(desktop, WidgetLink))) throw new IOException("Desktop-Option.");
        Entfernen(install, start, desktop);
        if (Directory.Exists(install) || File.Exists(Path.Combine(start, DashboardLink)) || File.Exists(Path.Combine(start, WidgetLink)))
            throw new IOException("Deinstallation.");
        Installieren(install, start, desktop, true);
    }

    sealed class SetupFenster : Form
    {
        readonly CheckBox desktopLink = new CheckBox { Text = "Widget-Verknüpfung auf dem Desktop erstellen", AutoSize = true, Checked = true };
        readonly Button installieren = new Button { Text = "Installieren", Width = 136, Height = 34 };
        readonly Label beschreibung = new Label { Dock = DockStyle.Fill, AutoEllipsis = true };
        bool fertig;

        public SetupFenster()
        {
            Text = "Aufgabenmatrix Setup";
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            Font = new Font("Segoe UI", 10);
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(495, 250);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20), ColumnCount = 1, RowCount = 4 };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 43));
            layout.Controls.Add(new Label { Text = "Aufgabenmatrix", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 22, FontStyle.Bold) }, 0, 0);
            beschreibung.Text = "Dashboard und Desktop-Widget werden für dieses Windows-Konto installiert. Vorhandene Aufgaben und Notizen bleiben erhalten.";
            layout.Controls.Add(beschreibung, 0, 1);
            layout.Controls.Add(desktopLink, 0, 2);
            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false };
            var schliessen = new Button { Text = "Schließen", Width = 94, Height = 34, DialogResult = DialogResult.Cancel };
            buttons.Controls.Add(installieren);
            buttons.Controls.Add(schliessen);
            layout.Controls.Add(buttons, 0, 3);
            Controls.Add(layout);
            AcceptButton = installieren;
            CancelButton = schliessen;
            installieren.Click += delegate
            {
                try
                {
                    if (fertig)
                    {
                        Process.Start(Path.Combine(InstallDir, AppName), "--mini");
                        Close();
                        return;
                    }
                    Installieren(InstallDir, Start, Desktop, desktopLink.Checked);
                    Registrieren();
                    fertig = true;
                    beschreibung.Text = "Die Aufgabenmatrix und das Desktop-Widget findest du jetzt im Startmenü.";
                    desktopLink.Enabled = false;
                    installieren.Text = "Widget öffnen";
                }
                catch (Exception fehler)
                {
                    MessageBox.Show(this, fehler.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
        }
    }
}
