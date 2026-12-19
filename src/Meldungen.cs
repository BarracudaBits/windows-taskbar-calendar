using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Windows.UI.Notifications;
using Windows.Data.Xml.Dom;
using System.Collections.Generic;
using System.Threading;
using F=System.Windows.Forms;

[ComVisible(true),Guid("53E31837-6600-4A81-9395-75CFFE746F94"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface INotificationActivationCallback {
 void Activate([MarshalAs(UnmanagedType.LPWStr)]string appId,
    [MarshalAs(UnmanagedType.LPWStr)]string arguments,IntPtr input,uint count);
}
[ComVisible(true),Guid("90E08875-5B19-431A-84AC-60B5167CF187"),ClassInterface(ClassInterfaceType.None)]
public sealed class KalenderAktion:INotificationActivationCallback {
 public static Action<string> Aufruf;
 public void Activate(string appId,string arguments,IntPtr input,uint count){
  var handler=Aufruf;
  if(appId==Meldungen.AppId&&handler!=null)handler(arguments);
 }
}
static class Meldungen {
 public const string AppId="Tageskalender.Desktop.9DE7B021";
 const string Group="Termine";
 static readonly RegistrationServices com=new RegistrationServices();
 static int cookie;
 static string icon;
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)]
 static extern int SetCurrentProcessExplicitAppUserModelID(string appId);
 public static void Registrieren(Action<string> handler){
  string id=typeof(KalenderAktion).GUID.ToString("B");
  string dir=Path.GetDirectoryName(Daten.Datei);
  Directory.CreateDirectory(dir);
  icon=Path.Combine(dir,"Tageskalender.png");
  using(var src=typeof(Meldungen).Assembly.GetManifestResourceStream("Kalender.png")){
   if(!File.Exists(icon)||new FileInfo(icon).Length!=src.Length)
    using(var dest=File.Create(icon))src.CopyTo(dest);
  }
  using(var key=Registry.CurrentUser.CreateSubKey(@"Software\Classes\CLSID\"+id+@"\LocalServer32")){
   key.SetValue("","\""+F.Application.ExecutablePath+"\" /benachrichtigung");
  }
  using(var key=Registry.CurrentUser.CreateSubKey(@"Software\Classes\AppUserModelId\"+AppId)){
   key.SetValue("DisplayName","Taskbar Calendar");
   key.SetValue("IconUri",icon);
   key.SetValue("IconBackgroundColor","0");
   key.SetValue("CustomActivator",id);
  }
  SetCurrentProcessExplicitAppUserModelID(AppId);
  KalenderAktion.Aufruf=handler;
  cookie=com.RegisterTypeForComClients(typeof(KalenderAktion),RegistrationClassContext.LocalServer,RegistrationConnectionType.MultipleUse);
 }
 public static void Ende(){
  KalenderAktion.Aufruf=null;
  if(cookie!=0)com.UnregisterTypeForComClients(cookie);
 }
 static string Kurz(string value,int n){
  string s=new string((value??"").Where(c=>!char.IsControl(c)||c=='\n').Take(n).ToArray());
  if(s.Length>0&&char.IsHighSurrogate(s[s.Length-1]))s=s.Substring(0,s.Length-1);
  return System.Security.SecurityElement.Escape(s);
 }
 public static string Vorlage(Alarm h){
  return "<toast launch=\""+h.Marke+"\"><visual><binding template=\"ToastGeneric\"><text>"+Kurz(h.Titel,120)+
   "</text><text>"+Kurz(h.Text,250)+"</text></binding></visual>"+
   "<actions><input id=\"zeit\" type=\"selection\" defaultInput=\"10\">"+
   "<selection id=\"5\" content=\"" + UiText.Pick("5 Minuten","5 minutes") + "\"/><selection id=\"10\" content=\"" + UiText.Pick("10 Minuten","10 minutes") + "\"/>"+
   "<selection id=\"15\" content=\"" + UiText.Pick("15 Minuten","15 minutes") + "\"/><selection id=\"30\" content=\"" + UiText.Pick("30 Minuten","30 minutes") + "\"/>"+
   "<selection id=\"60\" content=\"" + UiText.Pick("1 Stunde","1 hour") + "\"/></input>"+
   "<action activationType=\"system\" arguments=\"snooze\" hint-inputId=\"zeit\" content=\"" + UiText.Pick("Später erinnern","Snooze") + "\"/>"+
   "<action activationType=\"system\" arguments=\"dismiss\" content=\"" + UiText.Pick("Erledigt","Dismiss") + "\"/></actions></toast>";
 }
 public static string Status(){
  var status=ToastNotificationManager.CreateToastNotifier(AppId).Setting;
  return status==NotificationSetting.Enabled?"":UiText.Pick("Windows-Benachrichtigungen sind deaktiviert (", "Windows notifications are disabled (")+status+").";
 }
 public static void Anzeigen(Alarm h,bool leise=false){
  var xml=new XmlDocument();xml.LoadXml(Vorlage(h));
  var toast=new ToastNotification(xml){Group=Group,Tag=h.Marke,SuppressPopup=leise,
    ExpirationTime=DateTimeOffset.Now.AddDays(leise?0:3).AddMinutes(5)};
  var n=ToastNotificationManager.CreateToastNotifier(AppId);
  bool neu=false;
  try{
   if(n.Setting!=NotificationSetting.Enabled)throw new InvalidOperationException(Status());
  }catch(Exception e){
   // Windows kann einen neuen Absender erst beim ersten Show anlegen.
   if(e.HResult!=unchecked((int)0x80070490))throw;
   neu=true;
  }
  n.Show(toast);
  if(neu&&n.Setting!=NotificationSetting.Enabled)throw new InvalidOperationException(Status());
 }
 public static bool ImCenter(string tag){
  return ToastNotificationManager.History.GetHistory(AppId).Any(t=>t.Tag==tag&&t.Group==Group);
 }
 public static void Entfernen(string tag){
  if(string.IsNullOrEmpty(tag))return;
  try{
   var notifier=ToastNotificationManager.CreateToastNotifier(AppId);
   foreach(var t in notifier.GetScheduledToastNotifications())
    if(t.Tag==tag&&t.Group==Group)notifier.RemoveFromSchedule(t);
   ToastNotificationManager.History.Remove(tag,Group,AppId);
  }catch(Exception){}
 }
}


