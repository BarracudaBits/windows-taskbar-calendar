using System;
using System.IO;
using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using System.Text;
using System.Globalization;
using System.Collections.Generic;
using System.Text.RegularExpressions;

internal sealed class TerminMail {
 static readonly CultureInfo De=CultureInfo.GetCultureInfo(UiText.Pick("de-DE","en-US"));
 static readonly string[] Monate={"JAN","FEB","MÄR","APR","MAI","JUN","JUL","AUG","SEP","OKT","NOV","DEZ"};
 static readonly string Template=Laden();
 static string Laden(){
  using(var s=typeof(TerminMail).Assembly.GetManifestResourceStream("Erinnerung.html"))
  using(var reader=new StreamReader(s,Encoding.UTF8))return reader.ReadToEnd().Replace("lang=\"de\"",UiText.Pick("lang=\"de\"","lang=\"en\""));
 }
 static string H(string s){return WebUtility.HtmlEncode(s??"");}
 readonly string subject,text,html;
 const string cid="kalender-icon@tageskalender.local";
 public TerminMail(Alarm a,Termin eintrag,bool test=false){
  var start=a.Terminzeit;
  var titel=a.Titel.Replace('\r',' ').Replace('\n',' ').Trim();
  string ort=eintrag==null?"":(eintrag.Ort??"").Trim();
  string notiz=eintrag==null?"":(eintrag.Notiz??"").Trim().Replace("\r\n","\n").Replace('\r','\n');
  string zeit;
  if(eintrag==null){
   // Bereits wartende Nachrichten aus älteren Kalender-Versionen.
   var teile=(a.Text??"").Split(new[]{"  "},2,StringSplitOptions.None);
   zeit=(teile[0].Contains("ganztägig") || teile[0].Contains("all day"))?UiText.Pick("Ganztägig", "All day"):start.ToString("HH:mm",De)+UiText.Pick(" Uhr", "");
   if(teile.Length==2)ort=teile[1].Trim();
  }else if(eintrag.Ganztag)zeit=UiText.Pick("Ganztägig", "All day");
  else{
   var ende=start.AddMinutes(eintrag.Dauer);
   zeit=start.ToString("HH:mm",De)+" – "+ende.ToString("HH:mm",De)+UiText.Pick(" Uhr", "");
   if(ende.Date>start.Date)zeit+=UiText.Pick(" (+1 Tag)", " (+1 day)");
  }
  string datum=start.ToString(UiText.Pick("dddd, d. MMMM yyyy", "dddd, MMMM d, yyyy"),De);
  subject=test?UiText.Pick("Taskbar Calendar · Testmail", "Taskbar Calendar · Test email"):UiText.Pick("Erinnerung · ", "Reminder · ")+titel;
  string info=UiText.Pick("Der E-Mail-Versand funktioniert. Dieser Beispieltermin wurde nicht in deinen Kalender eingetragen.", "Email is working. This sample event was not added to your calendar.");
  text=(test?info+"\r\n\r\n":"")+titel+"\r\n"+datum+"\r\n"+zeit+(ort==""?"":UiText.Pick("\r\nOrt: ", "\r\nLocation: ")+ort);
  if(notiz.Length>0)text+=UiText.Pick("\r\n\r\nNotizen\r\n", "\r\n\r\nNotes\r\n")+notiz.Replace("\n","\r\n");
  string notizZeile=notiz==""?"":@"<tr><td class='inside' style='padding:0 30px 24px'>
<table role='presentation' width='100%' cellpadding='0' cellspacing='0' border='0' style='table-layout:fixed'>
<tr><td class='line dim' style=""border-top:1px solid #D7E5F4;padding-top:16px;font:400 13px/18px 'Segoe UI',Arial,sans-serif;color:#47627D"">"+UiText.Pick("Notizen","Notes")+@"</td></tr>
<tr><td class='ink' style=""padding-top:4px;overflow-wrap:anywhere;word-break:break-word;font:400 15px/23px 'Segoe UI',Arial,sans-serif;color:#102D54"">"+H(notiz).Replace("\n","<br>")+"</td></tr></table></td></tr>";
  string ortZeile=ort==""?"":@"<tr><td class='inside' style='padding:0 30px 24px'>
<table role='presentation' width='100%' cellpadding='0' cellspacing='0' border='0' style='table-layout:fixed'>
<tr><td class='line dim' style=""border-top:1px solid #D7E5F4;padding-top:16px;font:400 13px/18px 'Segoe UI',Arial,sans-serif;color:#47627D"">"+UiText.Pick("Ort","Location")+@"</td></tr>
<tr><td class='ink' style=""padding-top:2px;overflow-wrap:anywhere;word-break:break-word;font:600 16px/23px 'Segoe UI',Arial,sans-serif;color:#102D54"">"+H(ort)+"</td></tr></table></td></tr>";
  var werte=new Dictionary<string,string>{
   {"subject",H(subject)},{"title",H(titel)},{"preheader",H((test?UiText.Pick("Testmail · ", "Test email · "):"")+datum+" · "+zeit+(ort==""?"":" · "+ort))},
   {"logo","cid:"+cid},{"type",test?UiText.Pick("TESTMAIL", "TEST EMAIL"):UiText.Pick("ERINNERUNG", "REMINDER")},
   {"notice",test?@"<tr><td class='inside' style='padding:18px 30px 0'><div class='test' style=""padding:12px 14px;background:#E5F3FF;color:#134678;font:400 14px/21px 'Segoe UI',Arial,sans-serif"">"+info+"</div></td></tr>":""},
   {"month",UiText.English ? start.ToString("MMM",De).ToUpperInvariant() : Monate[start.Month-1]},{"day",start.Day.ToString(De)},{"date",H(datum)},{"time",H(zeit)},{"place",ortZeile},{"notes",notizZeile}
  };
  html=Regex.Replace(Template,@"\{\{([a-z]+)\}\}",m=>werte[m.Groups[1].Value]);
 }
 public static TerminMail Beispiel(){
  return new TerminMail(new Alarm{Titel=UiText.Pick("Projektbesprechung", "Project meeting"),Terminzeit=DateTime.Today.AddDays(1).AddHours(10)},
   new Termin{Dauer=45,Ort=UiText.Pick("Konferenzraum", "Conference room"),Notiz=UiText.Pick("Bitte den aktuellen Projektplan mitbringen.", "Please bring the latest project plan.")},true);
 }
 public MailMessage Erstellen(string von,string an){
  var msg=new MailMessage();
  try{
   msg.From=new MailAddress(von,"Taskbar Calendar",Encoding.UTF8);msg.To.Add(new MailAddress(an));
   msg.SubjectEncoding=Encoding.UTF8;msg.Subject=subject;
   msg.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(text,Encoding.UTF8,MediaTypeNames.Text.Plain));
   var view=AlternateView.CreateAlternateViewFromString(html,Encoding.UTF8,MediaTypeNames.Text.Html);
   msg.AlternateViews.Add(view);
   var icon=new LinkedResource(typeof(TerminMail).Assembly.GetManifestResourceStream("Kalender.png"),"image/png");
   icon.ContentId=cid;icon.TransferEncoding=TransferEncoding.Base64;view.LinkedResources.Add(icon);
   return msg;
  }catch{msg.Dispose();throw;}
 }
 static void Vorschau(string datei,TerminMail m){
  using(var s=typeof(TerminMail).Assembly.GetManifestResourceStream("Kalender.png"))
  using(var bytes=new MemoryStream()){
   s.CopyTo(bytes);
   File.WriteAllText(datei+".html",m.html.Replace("cid:"+cid,"data:image/png;base64,"+Convert.ToBase64String(bytes.ToArray())),new UTF8Encoding(false));
  }
  using(var c=new SmtpClient())
  using(var msg=m.Erstellen("kalender@example.org","test@example.org")){
   c.DeliveryMethod=SmtpDeliveryMethod.SpecifiedPickupDirectory;
   c.PickupDirectoryLocation=Environment.CurrentDirectory;
   c.Send(msg);
  }
 }
 public static void Test(){
  var a=new Alarm{Titel=UiText.Pick("Projektbesprechung", "Project meeting"),Terminzeit=new DateTime(2027,1,12,10,30,0)};
  var t=new Termin{Dauer=45,Ort="Konferenzraum 2 · Erdgeschoss",Notiz="Bitte den aktuellen Projektplan mitbringen.\r\nWir legen die nächsten Schritte und Fristen fest."};
  var m=new TerminMail(a,t);
  if(!m.html.Contains("mitbringen.<br>Wir")||!m.text.Contains(t.Notiz)||!m.html.Contains(UiText.Pick("11:15 Uhr", "11:15")))throw new Exception("Inhalte");
  Vorschau(UiText.Pick("Erinnerung", "Reminder"),m);Vorschau("Testmail",Beispiel());
  foreach(string leer in new[]{null,"","  \r\n\t"}){
   t.Notiz=leer;m=new TerminMail(a,t);
   if(m.html.Contains(UiText.Pick("Notizen", "Notes"))||m.text.Contains(UiText.Pick("Notizen", "Notes")))throw new Exception("Leere Notiz");
  }
  t.Notiz="A & B\n\n<Test> {{title}}";t.Ort="";m=new TerminMail(a,t);
  if(!m.html.Contains("A &amp; B<br><br>&lt;Test&gt; {{title}}")||!m.text.Contains("A & B\r\n\r\n<Test> {{title}}"))throw new Exception(UiText.Pick("Notizen", "Notes"));
  t.Notiz="";
  t.Ganztag=true;t.Ort="";a.Titel="Müller & Söhne <Test> {{date}}";
  m=new TerminMail(a,t);
  if(!m.text.Contains(UiText.Pick("Ganztägig", "All day"))||m.html.Contains("<Test>")||m.html.Contains(UiText.Pick(">Ort<", ">Location<"))||!m.html.Contains("{{date}}"))throw new Exception("Ganztag");
  t.Ganztag=false;a.Terminzeit=a.Terminzeit.Date.AddHours(23.5);
  if(!new TerminMail(a,t).text.Contains(UiText.Pick("(+1 Tag)", "(+1 day)")))throw new Exception("Datumswechsel");
 }
}

