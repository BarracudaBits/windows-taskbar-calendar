using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Markup;

internal static class UiText {
    internal static bool English { get; private set; }

    internal static void Initialize(string testCulture) {
        var ui = testCulture == null ? CultureInfo.CurrentUICulture : CultureInfo.GetCultureInfo(testCulture);
        English = ui.TwoLetterISOLanguageName != "de";
        var culture = CultureInfo.GetCultureInfo(Pick("de-DE", "en-US"));
        CultureInfo.DefaultThreadCurrentCulture = culture;
        Thread.CurrentThread.CurrentCulture = culture;
        if (testCulture != null) Thread.CurrentThread.CurrentUICulture = ui;
    }

    internal static string Pick(string german, string english) {
        return English ? english : german;
    }

    // Only translate literal attributes in embedded templates, before any user data is bound.
    internal static object Load(Stream stream) {
        if (!English) return XamlReader.Load(stream);
        string markup;
        using (var reader = new StreamReader(stream, Encoding.UTF8)) markup = reader.ReadToEnd();
        foreach (var pair in Labels)
            markup = markup.Replace("=\"" + pair.Key + "\"", "=\"" + pair.Value + "\"");
        return XamlReader.Parse(markup);
    }

    static readonly System.Collections.Generic.Dictionary<string,string> Labels =
        new System.Collections.Generic.Dictionary<string,string> {
            {"Aus", "Off"},
            {"Ein", "On"},
            {"Abbrechen", "Cancel"},
            {"Speichern", "Save"},
            {"Strg+Eingabe", "Ctrl+Enter"},
            {"Titel", "Title"},
            {"Farbe", "Color"},
            {"Ort", "Location"},
            {"Datum und Uhrzeit", "Date and time"},
            {"Datum auswählen", "Choose date"},
            {"Morgen", "Tomorrow"},
            {"Beginn", "Start"},
            {"Dauer", "Duration"},
            {"Ganztägige Termine beginnen um 00:00 Uhr. Erinnerungen beziehen sich auf Mitternacht.", "All-day events start at midnight. Reminders are relative to midnight."},
            {"Wiederholung", "Repeat"},
            {"Bis einschließlich (optional)", "End date (inclusive, optional)"},
            {"Serienende auswählen", "Choose series end date"},
            {"Erinnerungen", "Reminders"},
            {"E-Mail", "Email"},
            {"Für E-Mail-Erinnerungen zuerst den SMTP-Zugang in den Einstellungen einrichten.", "Set up SMTP in Settings to use email reminders."},
            {"Wann möchtest du erinnert werden?", "When would you like to be reminded?"},
            {"Hinzufügen", "Add"},
            {"Testmail senden", "Send test email"},
            {"Allgemein", "General"},
            {"Kalender per Linksklick auf die Taskleistenuhr öffnen", "Open the calendar when I click the taskbar clock"},
            {"Bei der Windows-Anmeldung starten", "Start when I sign in to Windows"},
            {"Für Erinnerungen muss der Kalender im Hintergrund laufen.", "Keep the calendar running in the background for reminders."},
            {"E-Mail-Erinnerungen", "Email reminders"},
            {"Der Versand erfolgt über SMTP mit STARTTLS. Port 465 wird nicht unterstützt.", "Email uses SMTP with STARTTLS. Port 465 is not supported."},
            {"SMTP-Server", "SMTP server"},
            {"Benutzername", "Username"},
            {"Passwort oder App-Passwort", "Password or app password"},
            {"Das Passwort wird für dein Windows-Konto verschlüsselt gespeichert.", "Your password is encrypted for your Windows account."},
            {"Absenderadresse", "Sender address"},
            {"Empfängeradresse", "Recipient address"},
            {"Die E-Mail enthält Titel, Datum und Uhrzeit sowie Ort und Notizen, sofern vorhanden.", "Emails include the title, date, time, location and any notes."},
            {"Löschen", "Delete"},
            {"Ganztägig", "All day"},
            {"Heute", "Today"},
            {"Ende", "End"},
            {"Notizen", "Notes"},
            {"Einstellungen", "Settings"},
            {"Datum", "Date"},
            {"Serienende", "Series end"},
            {"Eigener Vorlauf", "Custom lead time"},
            {"Zeiteinheit", "Time unit"},
        };
}

