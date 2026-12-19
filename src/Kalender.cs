using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;
using System.Security.Cryptography;
using System.Net;
using System.Net.Mail;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Interop;
using Microsoft.Win32;
using F=System.Windows.Forms;

[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]
[assembly: System.Reflection.AssemblyFileVersion("1.5.1.0")]

[assembly: System.Reflection.AssemblyProduct("Taskbar Calendar")]
[assembly: System.Reflection.AssemblyTitle("Taskbar Calendar")]

public class Termin {
 public string Id=Guid.NewGuid().ToString("N"),Titel="",Ort="",Notiz="",Minuten="15";
 public DateTime Start,Ende=DateTime.MaxValue.Date;
 public int Serie, Farbe, Dauer=60;
 public bool Ganztag,Mail,Desktop=true;
 public bool Am(DateTime d){
  d=d.Date; var s=Start.Date;
  if(d<s||d>Ende.Date)return false;
  switch(Serie){
   case 1:return true;
   case 2:return s.DayOfWeek==d.DayOfWeek;
   case 3:return s.Day==d.Day;
   case 4:return s.Month==d.Month&&s.Day==d.Day;
   default:return d==s;
  }
 }
 public IEnumerable<int> Zeiten(){
  return Minuten.Split(',').Select(x=>int.Parse(x.Trim())).Distinct().OrderByDescending(x=>x);
 }
}
public class Post {
 public static string Fehlertext(Exception e){
  var teile=new List<string>();
  for(;e!=null;e=e.InnerException){
   if(!teile.Contains(e.Message))teile.Add(e.Message);
  }
  return string.Join(Environment.NewLine,teile);
 }
 public string Host="",User="",Von="",An="",Geheim="";
 public int Port=587;
 public bool Bereit{get{return Host!=""&&Geheim!="";}}
 public static string Schutz(string p){return Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(p),null,DataProtectionScope.CurrentUser));}
 internal void Senden(TerminMail inhalt){
  string pass=Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(Geheim),null,DataProtectionScope.CurrentUser));
  using(var client=new SmtpClient(Host,Port))
  using(var msg=inhalt.Erstellen(Von,An)){
   client.EnableSsl=true;client.Timeout=20000;client.DeliveryMethod=SmtpDeliveryMethod.Network;
   client.Credentials=new NetworkCredential(User,pass);
   client.Send(msg);
  }
 }
}
public class Alarm {
 public string Key,Id,Text,Titel;
 public string Marke=Guid.NewGuid().ToString("N").Substring(0,16);
 public DateTime Wann,Terminzeit;
 public bool Email,Fertig;
 public int Versuche;
}
public class Daten {
 public List<Termin> Liste=new List<Termin>();
 public List<Alarm> Historie=new List<Alarm>();
 public Post Smtp=new Post();
 public DateTime Zuletzt=DateTime.Now;
 public bool Uhr=true;
 public static string Datei=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Tageskalender","Kalender.xml");
 static XmlSerializer xml=new XmlSerializer(typeof(Daten));
 public static Daten Lesen(){
  if(!File.Exists(Datei))return new Daten();
  using(var f=File.OpenRead(Datei))return (Daten)xml.Deserialize(f);
 }
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
 static extern bool MoveFileEx(string from,string to,int flags);
 public void Speichern(){
  Directory.CreateDirectory(Path.GetDirectoryName(Datei));
  string tmp=Datei+".neu";
  using(var f=File.Create(tmp)){xml.Serialize(f,this);f.Flush(true);}
  if(File.Exists(Datei))File.Copy(Datei,Datei+".bak",true);
  if(!MoveFileEx(tmp,Datei,9))throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
 }
 public bool Sammeln(DateTime jetzt){
  var alt=Zuletzt;
  var ab=alt<jetzt.AddDays(-7)?jetzt.AddDays(-7):alt;
  if(ab>jetzt)ab=jetzt;
  var keys=new HashSet<string>(Historie.Select(h=>h.Key));
  bool neu=Historie.RemoveAll(h=>h.Fertig&&h.Terminzeit<jetzt.AddDays(-10))>0;
  foreach(var t in Liste){
   foreach(int m in t.Zeiten()){
    for(var d=ab.AddMinutes(m).Date;d<=jetzt.AddMinutes(m).Date;d=d.AddDays(1)){
     if(!t.Am(d))continue;
     var start=d+t.Start.TimeOfDay;
     var when=start.AddMinutes(-m);
     if(when>jetzt||when<ab)continue;
     foreach(bool mail in new[]{false,true}){
      if(mail?!t.Mail:!t.Desktop)continue;
      string key=t.Id+"-"+start.Ticks+"-"+m+"-"+mail;
      if(!keys.Add(key))continue;
      Historie.Add(new Alarm{Key=key,Id=t.Id,Titel=t.Titel,Terminzeit=start,Wann=when,Email=mail,
       Text=start.ToString(t.Ganztag?UiText.Pick("ddd, dd.MM.yyyy · ganztägig", "ddd, yyyy-MM-dd · 'all day'"):UiText.Pick("ddd, dd.MM.yyyy · HH:mm", "ddd, yyyy-MM-dd · HH:mm"))+"  "+t.Ort});
      neu=true;
     }
    }
   }
  }
  Zuletzt=jetzt;return neu;
 }
}
class Uhr {
 delegate IntPtr Proc(int n,IntPtr w,IntPtr l);
 [DllImport("user32.dll")]static extern IntPtr SetWindowsHookEx(int type,Proc p,IntPtr mod,int tid);
 [DllImport("user32.dll")]static extern bool UnhookWindowsHookEx(IntPtr h);
 [DllImport("user32.dll")]static extern IntPtr CallNextHookEx(IntPtr h,int n,IntPtr w,IntPtr l);
 [DllImport("kernel32.dll")]static extern IntPtr GetModuleHandle(string name);
 [DllImport("user32.dll")]static extern IntPtr WindowFromPoint(System.Drawing.Point p);
 [DllImport("user32.dll")]static extern IntPtr GetAncestor(IntPtr h,int flags);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr h,StringBuilder name,int len);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string cls,string title);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindowEx(IntPtr par,IntPtr after,string cls,string title);
 [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out RECT r);
 struct RECT{public int left,top,right,bottom;}
 static string Klasse(IntPtr h){var b=new StringBuilder(100);GetClassName(h,b,100);return b.ToString();}
 public static string Diagnose(){
  var bar=FindWindow("Shell_TrayWnd",null);
  var tray=FindWindowEx(bar,IntPtr.Zero,"TrayNotifyWnd",null);
  var clock=FindWindowEx(tray,IntPtr.Zero,"TrayClockWClass",null);
  RECT r;if(clock==IntPtr.Zero||!GetWindowRect(clock,out r))return UiText.Pick("Uhr nicht gefunden", "Clock not found");
  var p=new System.Drawing.Point((r.left+r.right)/2,(r.top+r.bottom)/2);
  return Klasse(WindowFromPoint(p))+" / "+Klasse(GetAncestor(WindowFromPoint(p),2))+" "+(r.right-r.left)+"x"+(r.bottom-r.top);
 }
 public volatile bool Aktiv;
 public Action Umschalten,Fehler;
 Proc proc;IntPtr hook;bool gedrueckt;Dispatcher thread;
 IntPtr Maus(int n,IntPtr w,IntPtr l){
  if(n>=0&&w.ToInt32()==514&&gedrueckt){gedrueckt=false;return new IntPtr(1);}
  if(n>=0&&Aktiv&&w.ToInt32()==513){
   var p=new System.Drawing.Point(Marshal.ReadInt32(l),Marshal.ReadInt32(l,4));
   var h=WindowFromPoint(p);
   var c=Klasse(h);
   if(c=="TrayClockWClass"||c=="ClockButton"){
    var root=Klasse(GetAncestor(h,2));
    if(root=="Shell_TrayWnd"||root=="Shell_SecondaryTrayWnd"){
     gedrueckt=true;Umschalten();return new IntPtr(1);
    }
   }
  }
  return CallNextHookEx(IntPtr.Zero,n,w,l);
 }
 public void Start(){
  var t=new Thread(new ThreadStart(delegate{
   thread=Dispatcher.CurrentDispatcher;proc=Maus;
   hook=SetWindowsHookEx(14,proc,GetModuleHandle(null),0);
   if(hook==IntPtr.Zero){Fehler();return;}
   try{Dispatcher.Run();}finally{UnhookWindowsHookEx(hook);}
  }));t.IsBackground=true;t.Start();
 }
 public void Stop(){if(thread!=null&&!thread.HasShutdownFinished)thread.BeginInvokeShutdown(DispatcherPriority.Send);}
}

class Kalender : Window {
 Daten db; Uhr hook=new Uhr();
 DateTime tag=DateTime.Today,heute=DateTime.Today;
 TextBlock zeit; bool dialog,klein;int ebene;
 Brush bg,fg,muted,linie,akzent,link,hover;
 string[] farben={"#3699DC","#1FB89B","#EC9B44","#CB7EEE","#E96777"};
 static Brush B(string s){return (Brush)new BrushConverter().ConvertFromString(s);}
 static Thickness M(double x,double y=0){return new Thickness(x,y,x,y);}
 static TextBlock T(string s,double size=14,Brush color=null){
  var t=new TextBlock{Text=s,FontSize=size,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};
  if(color!=null)t.Foreground=color;return t;
 }
 static StackPanel Row(){return new StackPanel{Orientation=Orientation.Horizontal};}
 static Button Btn(object content,Action click,string tip=null){
  var b=new Button{Content=content,MinHeight=32,Padding=M(10,4),Margin=M(2),ToolTip=tip,Cursor=Cursors.Hand};
  b.Click+=delegate{click();};return b;
 }
 Button Flat(object content,Action click,string tip=null,Brush fill=null,Brush border=null){
  var b=Btn(content,click,tip);
  b.Background=fill??Brushes.Transparent;b.Foreground=fg;b.BorderBrush=border??Brushes.Transparent;b.BorderThickness=new Thickness(2);
  b.Padding=M(0);b.Margin=M(1);b.MinHeight=0;
  var f=new FrameworkElementFactory(typeof(Border));
  f.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(BackgroundProperty));
  f.SetValue(Border.BorderBrushProperty,new TemplateBindingExtension(BorderBrushProperty));
  f.SetValue(Border.BorderThicknessProperty,new TemplateBindingExtension(BorderThicknessProperty));
  var p=new FrameworkElementFactory(typeof(ContentPresenter));
  p.SetValue(HorizontalAlignmentProperty,HorizontalAlignment.Center);p.SetValue(VerticalAlignmentProperty,VerticalAlignment.Center);
  f.AppendChild(p);b.Template=new ControlTemplate(typeof(Button)){VisualTree=f};
  var old=b.BorderBrush;b.MouseEnter+=delegate{b.BorderBrush=hover;};b.MouseLeave+=delegate{b.BorderBrush=old;};
  return b;
 }
 Button IconBtn(string code,string tip,Action click){
  var t=T(code,16);t.FontFamily=new FontFamily("Segoe MDL2 Assets");
  var b=Flat(t,click,tip);b.Width=42;b.Height=36;return b;
 }
 static Brush Papier(){
  const int n=128;
  var bytes=new byte[n*n];var rand=new Random(234);
  for(int i=0;i<bytes.Length;i++)bytes[i]=(byte)(34+rand.Next(5));
  var bmp=System.Windows.Media.Imaging.BitmapSource.Create(n,n,96,96,PixelFormats.Gray8,null,bytes,n);
  var b=new ImageBrush(bmp){TileMode=TileMode.Tile,ViewportUnits=BrushMappingMode.Absolute,Viewport=new Rect(0,0,n,n)};
  b.Freeze();return b;
 }
 static readonly Brush dunkel=Papier();
 bool hell;
 void Farben(){
  bool light=Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","SystemUsesLightTheme",0))==1;
  hell=light;bg=light?B("#F2F2F2"):dunkel;fg=light?Brushes.Black:Brushes.White;
  muted=B(light?"#595959":"#B9B9B9");linie=B(light?"#CDCDCD":"#505050");hover=B(light?"#939393":"#929292");
  akzent=B("#0078D7");link=B(light?"#005DA6":"#75C4FF");
  try{
   int v=(int)Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\DWM","ColorizationColor",unchecked((int)0xff0078d7));
   var c=Color.FromRgb((byte)(v>>16),(byte)(v>>8),(byte)v);
   if(c.R+c.G+c.B>110&&c.R+c.G+c.B<540)akzent=new SolidColorBrush(c);
  }catch{}
  if(!light){
   var c=((SolidColorBrush)akzent).Color;
   link=new SolidColorBrush(Color.FromRgb((byte)(178+c.R/4),(byte)(178+c.G/4),(byte)(178+c.B/4)));
  }
  Foreground=fg;Background=bg;
 }
 public Kalender(Daten daten){
  db=daten;Title="Taskbar Calendar";WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
  ShowInTaskbar=false;Topmost=true;Width=362;FontFamily=new FontFamily("Segoe UI");FontSize=14;UseLayoutRounding=true;
  TextOptions.SetTextFormattingMode(this,TextFormattingMode.Ideal);
  TextOptions.SetTextRenderingMode(this,TextRenderingMode.Grayscale);
  Deactivated+=delegate{if(!dialog)Hide();};
  Closing+=delegate(object o,System.ComponentModel.CancelEventArgs e){if(!aus){e.Cancel=true;Hide();}};
  PreviewKeyDown+=(s,e)=>{
   if(e.Key==Key.Escape)Hide();else if(e.Key==Key.Home)Heute();
   else if(e.Key==Key.PageDown)Weiter(1);else if(e.Key==Key.PageUp)Weiter(-1);
   else if(e.Key==Key.N&&Keyboard.Modifiers==ModifierKeys.Control)Edit(null);
  };
  Farben();
 }
 void Heute(){tag=DateTime.Today;ebene=0;Zeigen();}
 void Weiter(int n){
  try{tag=tag.AddMonths(n*(ebene==0?1:ebene==1?12:120));if(tag.Year<2||tag.Year>9998)tag=DateTime.Today;}catch{return;}Zeigen();
 }
 F.Screen monitor;
 static double Skalierung(Window fenster){
  // Vor Show() ist der Visual Tree noch nicht mit dem Fenster verbunden.
  var source=HwndSource.FromHwnd(new WindowInteropHelper(fenster).EnsureHandle());
  var target=source==null?null:source.CompositionTarget;
  return target==null?1.0:target.TransformFromDevice.M11;
 }
 void Position(double hoehe){
  var sc=monitor??F.Screen.PrimaryScreen;
  var r=sc.WorkingArea;
  double k=monitor==null?1.0:Skalierung(this);
  Height=monitor==null?hoehe:Math.Min(k*r.Height,hoehe);
  Left=(r.Right<sc.Bounds.Right||r.Left==sc.Bounds.Left)?r.Right*k-Width:r.Left*k;
  Top=r.Top>sc.Bounds.Top?r.Top*k:r.Bottom*k-Height;
 }
 void Toggle(){
  if(dialog){foreach(Window w in OwnedWindows)w.Activate();return;}
  if(IsVisible){Hide();return;}
  Farben();new WindowInteropHelper(this).EnsureHandle();monitor=F.Screen.FromPoint(F.Cursor.Position);Heute();Show();Activate();Focus();
 }
 void Zeigen(){
  var list=db.Liste.Where(x=>x.Am(tag)).OrderByDescending(x=>x.Ganztag).ThenBy(x=>x.Start.TimeOfDay).ToList();
  int rows=klein?0:Math.Min(3,list.Count);
  double extra=rows==0?0:6+rows*52;
  Position(518+extra);
  var root=new DockPanel();Content=new Border{Background=bg,BorderBrush=hell?linie:B("#383838"),BorderThickness=new Thickness(1),Child=root};
  var head=new StackPanel();DockPanel.SetDock(head,Dock.Top);root.Children.Add(head);
  zeit=T(DateTime.Now.ToString("HH:mm:ss"),46);zeit.FontFamily=new FontFamily("Segoe UI Light");zeit.Margin=new Thickness(21,10,0,0);
  System.Windows.Documents.Typography.SetNumeralAlignment(zeit,FontNumeralAlignment.Tabular);
  head.Children.Add(zeit);
  var datum=Flat(T(DateTime.Today.ToString(UiText.Pick("dddd, d. MMMM yyyy", "dddd, MMMM d, yyyy")),14,link),Heute,UiText.Pick("Zu heute", "Go to today"));
  datum.HorizontalAlignment=HorizontalAlignment.Left;datum.Margin=new Thickness(21,-1,0,18);head.Children.Add(datum);
  head.Children.Add(new Border{Height=1,Background=linie});
  var nav=new DockPanel{Margin=new Thickness(21,8,11,-4)};
  var next=IconBtn("\uE70D",UiText.Pick("Weiter", "Next"),()=>Weiter(1));var prev=IconBtn("\uE70E",UiText.Pick("Zurück", "Previous"),()=>Weiter(-1));
  foreach(var b in new[]{next,prev}){b.Width=46;b.Foreground=hell?fg:B("#D0D0D0");DockPanel.SetDock(b,Dock.Right);nav.Children.Add(b);}
  var name=Flat(T(ebene==0?tag.ToString("MMMM yyyy"):ebene==1?tag.ToString("yyyy"):(tag.Year/10*10)+" – "+(tag.Year/10*10+9),15,hell?fg:B("#E6E6E6")),()=>{ebene=(ebene+1)%3;Zeigen();});
  name.HorizontalAlignment=HorizontalAlignment.Left;nav.Children.Add(name);head.Children.Add(nav);
  var grid=new UniformGrid{Columns=ebene==0?7:4,Margin=M(12,2),Height=Math.Max(175,Math.Min(294,Height-224-Math.Min(58,extra)))};
  grid.MouseWheel+=(s,e)=>Weiter(e.Delta>0?-1:1);
  head.Children.Add(grid);
  if(ebene==0){
   foreach(string s in new[]{"Mo",UiText.Pick("Di", "Tu"),UiText.Pick("Mi", "We"),UiText.Pick("Do", "Th"),"Fr","Sa",UiText.Pick("So", "Su")}){
    var t=T(s,12);t.Margin=new Thickness(0,0,0,-6);t.HorizontalAlignment=HorizontalAlignment.Center;grid.Children.Add(t);
   }
   var first=new DateTime(tag.Year,tag.Month,1);
   first=first.AddDays(-(((int)first.DayOfWeek+6)%7));
   for(int i=0;i<42;i++){
    var d=first.AddDays(i);bool now=d==DateTime.Today;
    var box=new Grid{Width=42,Height=Math.Max(18,grid.Height/7-6)};
    if(now)box.Children.Add(new Border{Background=akzent,BorderBrush=hell?Brushes.White:Brushes.Black,BorderThickness=new Thickness(d==tag?1:0)});
    var t=T(d.Day.ToString(),15,now?Brushes.White:d.Month==tag.Month?fg:hell?B("#747474"):B("#898989"));if(now)t.FontWeight=FontWeights.SemiBold;t.HorizontalAlignment=HorizontalAlignment.Center;box.Children.Add(t);
    t.Margin=new Thickness(0,0,0,2);var dots=Row();dots.Margin=new Thickness(0,0,0,3);dots.HorizontalAlignment=HorizontalAlignment.Center;dots.VerticalAlignment=VerticalAlignment.Bottom;
    var events=db.Liste.Where(x=>x.Am(d)).ToList();
    foreach(var f in events.Select(x=>x.Farbe).Distinct().Take(3))
     dots.Children.Add(new Border{Width=5,Height=4,CornerRadius=new CornerRadius(2),Background=now?Brushes.White:B(farben[f]),Margin=M(1)});
    box.Children.Add(dots);
    var day=Flat(box,()=>{tag=d;klein=false;Zeigen();},d.ToLongDateString()+(events.Count>0?" · "+events.Count+UiText.Pick(" Termin(e)", " event(s)"):""),now?akzent:null,d==tag?akzent:null);
    day.Margin=new Thickness(1);
    grid.Children.Add(day);
   }
  }else for(int i=0;i<12;i++){
   int y=ebene==1?tag.Year:tag.Year/10*10+i-1;
   int m=ebene==1?i+1:tag.Month;
   if(y<2||y>9998){grid.Children.Add(new Border());continue;}
   var d=new DateTime(y,m,1);
   grid.Children.Add(Flat(T(d.ToString(ebene==1?"MMM":"yyyy"),16),()=>{tag=d;ebene--;Zeigen();},null,null,y==tag.Year&&m==tag.Month?link:null));
  }
  head.Children.Add(new Border{Height=1,Background=linie,Margin=new Thickness(0,8,0,5)});
  var line=new DockPanel{Margin=new Thickness(20,0,10,4)};
  Action<Button> rechts=b=>{DockPanel.SetDock(b,Dock.Right);line.Children.Add(b);};
  rechts(IconBtn("\uE713",UiText.Pick("Einstellungen", "Settings"),Settings));
  if(list.Count>0)rechts(IconBtn(klein?"\uE70E":"\uE70D",klein?UiText.Pick("Termine anzeigen", "Show events"):UiText.Pick("Termine ausblenden", "Hide events"),()=>{klein=!klein;Zeigen();}));
  rechts(IconBtn("\uE710",UiText.Pick("Neuer Termin (Strg+N)", "New event (Ctrl+N)"),()=>Edit(null)));
  string titel=tag==DateTime.Today?UiText.Pick("Heute", "Today"):tag.ToString(UiText.Pick("ddd, d. MMM", "ddd, MMM d"));
  var status=T(list.Count==0?UiText.Pick("Keine Termine", "No events"):list.Count+(list.Count==1?UiText.Pick(" Termin", " event"):UiText.Pick(" Termine", " events")),12,muted);
  status.Margin=new Thickness(10,2,0,0);
  line.Children.Add(T(titel,16));line.Children.Add(status);head.Children.Add(line);
  if(rows==0)return;
  var agenda=new StackPanel{Margin=M(18,3)};
  foreach(var x in list){
   var info=new StackPanel{Width=265,Margin=M(9,3)};
   info.Children.Add(T((x.Ganztag?UiText.Pick("Ganztägig", "All day"):x.Start.ToString("HH:mm")+" – "+x.Start.AddMinutes(x.Dauer).ToString("HH:mm")+(x.Start.TimeOfDay.TotalMinutes+x.Dauer>=1440?UiText.Pick(" (+1 Tag)", " (+1 day)"):""))+(x.Serie>0?"   ↻":"")+"   "+x.Ort,12,muted));
   info.Children.Add(T(x.Titel,15));
   var eintrag=Flat(new Border{Child=info,BorderBrush=B(farben[x.Farbe]),BorderThickness=new Thickness(3,0,0,0)},()=>Edit(x),x.Titel+"\n"+x.Notiz);eintrag.Height=50;agenda.Children.Add(eintrag);
  }
  root.Children.Add(new ScrollViewer{Content=agenda,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
 }

 void Modal(Window w){
  dialog=true;try{w.ShowDialog();}finally{dialog=false;if(IsVisible){Activate();Zeigen();}}
 }
 static StackPanel Reihe(Panel p){var r=Row();p.Children.Add(r);return r;}
 static void Fehler(Window w,Exception e){MessageBox.Show(w,e.Message,"Taskbar Calendar",MessageBoxButton.OK,MessageBoxImage.Warning);}
 class Editor {
  readonly Kalender app;
  readonly Termin alt;
  readonly DateTime auswahl;
  public readonly DockPanel page;
  public readonly Window w;
  public readonly Termin vorlage;
  readonly TextBox datum,von,bis,ende;
  readonly ToggleButton ganz,desk,mail;
  readonly ComboBox dauer,serie;
  readonly int[] standard={15,30,45,60,90,120,180,240,480,1440};
  int minuten,farbe;
  bool update;
  readonly SortedSet<int> vorlauf=new SortedSet<int>();
  readonly SortedSet<int> optionen=new SortedSet<int>{0,5,15,30,60,1440};
  Popup popup;
  public C Get<C>(string name) where C:FrameworkElement{return (C)page.FindName(name);}
  TextBox Feld(string id){return Get<TextBox>(id);}
  Brush Farbe(string name){return (Brush)page.Resources[name];}
  static Visibility Sicht(bool ja){return ja?Visibility.Visible:Visibility.Collapsed;}
  static DateTime Vorschlag(DateTime tag){
   var jetzt=DateTime.Now;
   if(tag.Date!=jetzt.Date)return tag.Date.AddHours(9);
   return tag.Date.AddMinutes(15*(2+(int)jetzt.TimeOfDay.TotalMinutes/15));
  }
  public Editor(Kalender kalender,Termin old){
   app=kalender;alt=old;auswahl=app.tag;
   vorlage=old??new Termin{Start=Vorschlag(app.tag)};
   var x=vorlage;
   bool light=app.hell;
   page=DialogSeite("Termin.xaml",light,app.akzent);
   w=new Window{Title="Taskbar Calendar",Width=644,MinWidth=594,MinHeight=350,MaxHeight=SystemParameters.WorkArea.Height-8,
    SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterScreen,UseLayoutRounding=true,
    Background=Farbe("Page"),ShowInTaskbar=false,Topmost=true,ResizeMode=ResizeMode.CanResize,Content=page};
   if(app.IsVisible)w.Owner=app;
   w.SourceInitialized+=delegate{Titelleiste(w,light);};
   Get<TextBlock>("Heading").Text=old==null?UiText.Pick("Neuer Termin", "New event"):x.Serie>0?UiText.Pick("Terminserie bearbeiten", "Edit recurring event"):UiText.Pick("Termin bearbeiten", "Edit event");
   Feld("Title").Text=x.Titel;Feld("Place").Text=x.Ort;Feld("Notes").Text=x.Notiz;
   w.Loaded+=delegate{Feld("Title").Focus();};
   farbe=x.Farbe;FarbenZeigen();
   datum=Feld("Date");ende=Feld("Until");von=Feld("Start");bis=Feld("Finish");
   datum.Text=x.Start.ToString(UiText.Pick("dd.MM.yyyy", "yyyy-MM-dd"));ende.Text=x.Ende.Year==9999?"":x.Ende.ToString(UiText.Pick("dd.MM.yyyy", "yyyy-MM-dd"));
   Get<Button>("Today").Click+=delegate{DatumSetzen(datum,DateTime.Today);};
   Get<Button>("Tomorrow").Click+=delegate{DatumSetzen(datum,DateTime.Today.AddDays(1));};
   Get<Button>("Pick").Click+=delegate{KalenderAuf(datum);};
   Get<Button>("PickUntil").Click+=delegate{KalenderAuf(ende);};
   ganz=Get<ToggleButton>("All");ganz.IsChecked=x.Ganztag;
   minuten=x.Dauer;von.Text=x.Start.ToString("HH:mm");
   dauer=Get<ComboBox>("Duration");DauerZeigen();
   dauer.SelectionChanged+=delegate{
    if(update||dauer.SelectedIndex<0||dauer.SelectedIndex>=standard.Length)return;
    minuten=standard[dauer.SelectedIndex];EndeZeigen();
   };
   von.TextChanged+=delegate{EndeZeigen();};
   bis.TextChanged+=delegate{if(!update)DauerLesen();};
   foreach(var f in new[]{von,bis}){
    f.ToolTip=UiText.Pick("z. B. 9, 930 oder 09:30 · Pfeiltasten ändern die Zeit um 15 Minuten", "Enter 9, 930 or 09:30 · Arrow keys adjust the time by 15 minutes");
    f.GotKeyboardFocus+=delegate{f.SelectAll();};
    f.LostKeyboardFocus+=delegate{int u;if(Uhrzeit(f.Text,out u))f.Text=Zeit(u);};
    f.PreviewKeyDown+=(sender,key)=>{
     int u;if((key.Key==Key.Up||key.Key==Key.Down)&&Uhrzeit(f.Text,out u)){
      f.Text=Zeit(u+(key.Key==Key.Up?15:1425));key.Handled=true;f.SelectAll();
     }
    };
   }
   EndeZeigen();
   serie=Get<ComboBox>("Repeat");serie.ItemsSource=new[]{UiText.Pick("Einmalig", "Once"),UiText.Pick("Täglich", "Daily"),UiText.Pick("Wöchentlich", "Weekly"),UiText.Pick("Monatlich", "Monthly"),UiText.Pick("Jährlich", "Yearly")};serie.SelectedIndex=x.Serie;
   serie.SelectionChanged+=delegate{Details();};ganz.Click+=delegate{Details();};
   datum.TextChanged+=delegate{Details();};
   Details();
   desk=Get<ToggleButton>("Desktop");mail=Get<ToggleButton>("Mail");
   desk.IsChecked=x.Desktop;mail.IsChecked=x.Mail;
   mail.IsEnabled=app.db.Smtp.Bereit||x.Mail;mail.Opacity=mail.IsEnabled?1:.5;
   Get<TextBlock>("MailHint").Visibility=Sicht(!app.db.Smtp.Bereit);
   desk.Click+=delegate{Kanaele();};mail.Click+=delegate{Kanaele();};Kanaele();
   foreach(int m in x.Zeiten()){vorlauf.Add(m);optionen.Add(m);}
   Get<StackPanel>("CustomRow").Visibility=Visibility.Collapsed;
   var unit=Get<ComboBox>("Unit");unit.ItemsSource=new[]{UiText.Pick("Minuten", "Minutes"),UiText.Pick("Stunden", "Hours"),UiText.Pick("Tage", "Days"),UiText.Pick("Wochen", "Weeks")};unit.SelectedIndex=0;
   Get<Button>("Add").Click+=delegate{EigeneZeit();};
   Feld("Amount").PreviewKeyDown+=(sender,key)=>{if(key.Key==Key.Enter){key.Handled=true;EigeneZeit();}};
   Auswahl();
   var del=Get<Button>("Delete");del.Visibility=Sicht(old!=null);del.Content=x.Serie>0?UiText.Pick("Serie löschen", "Delete series"):UiText.Pick("Löschen", "Delete");
   del.Click+=delegate{
    if(MessageBox.Show(w,x.Serie>0?UiText.Pick("Gesamte Serie löschen?", "Delete the entire series?"):UiText.Pick("Termin löschen?", "Delete this event?"),"Taskbar Calendar",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes)
     try{Commit(null);}catch(Exception ex){Fehler(w,ex);}
   };
   Get<Button>("Save").Click+=delegate{Speichern();};
   Get<Button>("Cancel").Click+=delegate{w.Close();};
   w.PreviewKeyDown+=(sender,key)=>{
    if(key.Key==Key.Escape){
     if(popup!=null&&popup.IsOpen){popup.IsOpen=false;key.Handled=true;return;}
     if(!serie.IsDropDownOpen&&!dauer.IsDropDownOpen&&!unit.IsDropDownOpen)w.Close();
    }
    if(key.Key==Key.Enter&&Keyboard.Modifiers==ModifierKeys.Control){key.Handled=true;Speichern();}
   };
   w.Closed+=delegate{if(popup!=null)popup.IsOpen=false;};
  }
  void FarbenZeigen(){
   var p=Get<StackPanel>("Colors");p.Children.Clear();
   var namen=new[]{UiText.Pick("Blau", "Blue"),UiText.Pick("Türkis", "Teal"),"Orange",UiText.Pick("Violett", "Purple"),UiText.Pick("Rot", "Red")};
   for(int i=0;i<5;i++){
    int n=i;var element=new Border{Width=27,Height=27,CornerRadius=new CornerRadius(14),Background=B(app.farben[n])};
    var glyph=T("\uE73E",14,Brushes.Black);glyph.FontFamily=new FontFamily("Segoe MDL2 Assets");glyph.HorizontalAlignment=HorizontalAlignment.Center;glyph.Visibility=Sicht(n==farbe);element.Child=glyph;
    var b=app.Flat(element,()=>{farbe=n;FarbenZeigen();Get<StackPanel>("Colors").Children[n].Focus();},namen[n]);
    b.Width=34;b.Height=34;b.MinWidth=0;b.Margin=M(1);b.BorderThickness=new Thickness(1);
    System.Windows.Automation.AutomationProperties.SetName(b,namen[n]+(n==farbe?UiText.Pick(" ausgewählt", " selected"):""));p.Children.Add(b);
   }
  }
  static string Zeit(int m){return (m%1440/60).ToString("00")+":"+(m%60).ToString("00");}
  public static bool Uhrzeit(string s,out int result){
   result=0;s=s.Trim().Replace('.',':');
   if(s.Length<=2)s+=":00";
   else if(!s.Contains(":")&&s.Length<=4)s=s.Insert(s.Length-2,":");
   DateTime u;
   if(!DateTime.TryParseExact(s,new[]{"H:mm","HH:mm"},CultureInfo.InvariantCulture,DateTimeStyles.None,out u))return false;
   result=u.Hour*60+u.Minute;return true;
  }
  static string Abstand(int m){
   if(m==0)return UiText.Pick("Zum Beginn", "At start");
   if(m%10080==0)return m/10080+(m==10080?UiText.Pick(" Woche", " week"):UiText.Pick(" Wochen", " weeks"));
   if(m%1440==0)return m/1440+(m==1440?UiText.Pick(" Tag", " day"):UiText.Pick(" Tage", " days"));
   if(m%60==0)return m/60+UiText.Pick(" Std.", " hr");
   return m+UiText.Pick(" Min.", " min");
  }
  void DauerZeigen(){
   update=true;
   var ls=standard.Select(m=>m==90?UiText.Pick("1 Std. 30 Min.", "1 hr 30 min"):Abstand(m)).ToList();
   int idx=Array.IndexOf(standard,minuten);
   if(idx<0){idx=ls.Count;ls.Add(Abstand(minuten));}
   dauer.ItemsSource=ls;dauer.SelectedIndex=idx;update=false;
  }
  void EndeZeigen(){
   int start;if(!Uhrzeit(von.Text,out start))return;
   update=true;bis.Text=Zeit(start+minuten);update=false;
   VorlaufHinweis();
   Get<TextBlock>("EndLabel").Text=start+minuten>=1440?UiText.Pick("Ende (+1 Tag)", "End (+1 day)"):UiText.Pick("Ende", "End");
  }
  void DauerLesen(){
   int start,stop;if(!Uhrzeit(von.Text,out start)||!Uhrzeit(bis.Text,out stop))return;
   minuten=stop-start;if(minuten<=0)minuten+=1440;
   Get<TextBlock>("EndLabel").Text=stop<=start?UiText.Pick("Ende (+1 Tag)", "End (+1 day)"):UiText.Pick("Ende", "End");
   DauerZeigen();
  }
  static bool Datum(string s,out DateTime d){
   return DateTime.TryParseExact(s.Trim(),new[]{"d.M.yyyy","dd.MM.yyyy","d.M.yy","yyyy-MM-dd"},CultureInfo.InvariantCulture,DateTimeStyles.None,out d)&&d.Year>=2&&d.Year<=9998;
  }
  void DatumSetzen(TextBox f,DateTime d){f.Text=d.ToString(UiText.Pick("dd.MM.yyyy", "yyyy-MM-dd"));}
  void Details(){
   bool all=ganz.IsChecked==true;
   Get<Grid>("Times").Visibility=Sicht(!all);Get<TextBlock>("AllHint").Visibility=Sicht(all);
   DateTime d;
   Get<TextBlock>("Weekday").Text=Datum(datum.Text,out d)?d.ToString("dddd"):UiText.Pick("TT.MM.JJJJ", "YYYY-MM-DD");
   Get<StackPanel>("UntilGroup").Visibility=Sicht(serie.SelectedIndex>0);
   var hint=Get<TextBlock>("SeriesHint");
   hint.Text=alt!=null&&alt.Serie>0?UiText.Pick("Änderungen gelten für die gesamte Serie.", "Changes apply to the entire series."):"";
   if(serie.SelectedIndex==3&&d.Day>28||serie.SelectedIndex==4&&d.Month==2&&d.Day==29)
    hint.Text+=(hint.Text==""?"":" ")+UiText.Pick("Fehlende Kalendertage werden übersprungen.", "Dates that do not exist are skipped.");
   hint.Visibility=Sicht(hint.Text!="");VorlaufHinweis();
  }
  void KalenderAuf(TextBox ziel){
   if(popup!=null)popup.IsOpen=false;
   DateTime mark;if(!Datum(ziel.Text,out mark)&&!Datum(datum.Text,out mark))mark=DateTime.Today;
   var monat=new DateTime(mark.Year,mark.Month,1);
   var p=new StackPanel{Width=280,Margin=new Thickness(9)};
   var pop=popup=new Popup{PlacementTarget=ziel,Placement=PlacementMode.Bottom,StaysOpen=false,AllowsTransparency=true,
    Child=new Border{BorderBrush=Farbe("Edge"),BorderThickness=new Thickness(1),Background=Farbe("Page"),Child=p}};
   TextBlock.SetForeground(p,Farbe("Ink"));
   Action render=null;
   render=()=>{
    p.Children.Clear();var nav=new DockPanel();
    foreach(int n in new[]{1,-1}){
     var b=app.IconBtn(n>0?"\uE70D":"\uE70E",n>0?UiText.Pick("Nächster Monat", "Next month"):UiText.Pick("Voriger Monat", "Previous month"),()=>{
      var next=monat.AddMonths(n);if(next.Year<2||next.Year>9998)return;monat=next;render();
     });b.MinWidth=0;DockPanel.SetDock(b,Dock.Right);nav.Children.Add(b);
    }
    var name=T(monat.ToString("MMMM yyyy"),16,Farbe("Ink"));name.Margin=M(10);nav.Children.Add(name);p.Children.Add(nav);
    var grid=new UniformGrid{Columns=7,Rows=7};
    foreach(string tag in new[]{"Mo",UiText.Pick("Di", "Tu"),UiText.Pick("Mi", "We"),UiText.Pick("Do", "Th"),"Fr","Sa",UiText.Pick("So", "Su")}){
     var t=T(tag,12,Farbe("Secondary"));t.HorizontalAlignment=HorizontalAlignment.Center;grid.Children.Add(t);
    }
    var first=monat.AddDays(-(((int)monat.DayOfWeek+6)%7));
    for(int i=0;i<42;i++){
     var d=first.AddDays(i);
     var b=app.Flat(T(d.Day.ToString(),14,d==mark?Brushes.White:d.Month==monat.Month?Farbe("Ink"):Farbe("Secondary")),()=>{
      DatumSetzen(ziel,d);pop.IsOpen=false;ziel.Focus();
     },d.ToLongDateString(),d==mark?app.akzent:null,d==DateTime.Today?app.akzent:null);
     b.MinWidth=0;b.Height=32;grid.Children.Add(b);
    }
    p.Children.Add(grid);
    var reset=app.Flat(T(ziel==ende?UiText.Pick("Ohne Enddatum", "No end date"):UiText.Pick("Heute", "Today"),14,app.link),()=>{
     if(ziel==ende)ziel.Clear();else DatumSetzen(ziel,DateTime.Today);pop.IsOpen=false;
    });reset.Height=32;p.Children.Add(reset);
   };
   render();pop.IsOpen=true;
  }
  void VorlaufHinweis(){
   if(serie==null)return;
   var msg=Get<TextBlock>("LeadHint");
   DateTime d;int start=0;
   msg.Visibility=Visibility.Collapsed;
   if(serie.SelectedIndex!=0||vorlauf.Count==0||!Datum(datum.Text,out d)||
    (ganz.IsChecked!=true&&!Uhrzeit(von.Text,out start)))return;
   var now=DateTime.Now;
   int vorbei=vorlauf.Count(m=>d.AddMinutes(start-m)<=now);
   if(vorbei==0)return;
   msg.Text=vorbei==vorlauf.Count?UiText.Pick("Alle gewählten Erinnerungszeiten sind bereits vorbei.", "All selected reminder times have passed."):UiText.Pick("Bereits verstrichene Erinnerungszeiten werden übersprungen.", "Reminder times that have already passed will be skipped.");
   msg.Foreground=B(app.hell?"#884900":"#FFCA80");msg.Visibility=Visibility.Visible;
  }
  void Kanaele(){Get<StackPanel>("Leads").Visibility=Sicht(desk.IsChecked==true||mail.IsChecked==true);}
  void Auswahl(){
   VorlaufHinweis();
   var p=Get<WrapPanel>("Choices");p.Children.Clear();
   foreach(int m in optionen){
    int n=m;bool on=vorlauf.Contains(m);
    var b=app.Flat(T((on?"✓ ":"")+Abstand(m),13,on?Brushes.White:Farbe("Ink")),()=>{
     if(!vorlauf.Remove(n))vorlauf.Add(n);Auswahl();
     p.Children[optionen.ToList().IndexOf(n)].Focus();
    },m==0?UiText.Pick("Beim Start des Termins", "When the event starts"):Abstand(m)+UiText.Pick(" vorher", " before"),on?app.akzent:Farbe("ButtonFill"));
    b.MinWidth=0;b.Width=m==0?100:Math.Max(65,Abstand(m).Length*7+27);b.Height=32;
    b.Margin=new Thickness(0,0,6,5);b.BorderThickness=new Thickness(1);p.Children.Add(b);
   }
   var custom=app.Flat(T("\uE710",14,Farbe("Ink")),()=>{
    var r=Get<StackPanel>("CustomRow");r.Visibility=Sicht(r.Visibility!=Visibility.Visible);
    if(r.Visibility==Visibility.Visible)Feld("Amount").Focus();
   },UiText.Pick("Eigene Erinnerungszeit hinzufügen", "Add a custom reminder"),Farbe("ButtonFill"));
   ((TextBlock)custom.Content).FontFamily=new FontFamily("Segoe MDL2 Assets");
   custom.Width=36;custom.MinWidth=0;custom.Height=32;custom.Margin=new Thickness(0,0,0,5);
   System.Windows.Automation.AutomationProperties.SetName(custom,UiText.Pick("Eigene Erinnerungszeit hinzufügen", "Add a custom reminder"));p.Children.Add(custom);
  }
  void EigeneZeit(){
   int n;int faktor=new[]{1,60,1440,10080}[Get<ComboBox>("Unit").SelectedIndex];
   if(!int.TryParse(Feld("Amount").Text,out n)||n<1||n>525600/faktor){
    Meldung(UiText.Pick("Bitte einen Vorlauf zwischen einer Minute und 365 Tagen eingeben.", "Choose a time between one minute and 365 days before the event."),Feld("Amount"));return;
   }
   n*=faktor;
   if(vorlauf.Count>=12&&!vorlauf.Contains(n)){Meldung(UiText.Pick("Bis zu zwölf Zeiten pro Termin sind möglich.", "You can set up to 12 reminders per event."),null);return;}
   optionen.Add(n);vorlauf.Add(n);Auswahl();Feld("Amount").Clear();
   Get<StackPanel>("CustomRow").Visibility=Visibility.Collapsed;
   Get<TextBlock>("Error").Visibility=Visibility.Collapsed;
  }
  void Meldung(string text,Control feld){
   var msg=Get<TextBlock>("Error");msg.Text=text;msg.Foreground=B(app.hell?"#A4262C":"#FFB0AA");msg.Visibility=Visibility.Visible;
   if(feld!=null){feld.BringIntoView();feld.Focus();}
  }
  public Termin Lesen(){
   DateTime d,last=DateTime.MaxValue.Date;int start=0,stop;
   if(Feld("Title").Text.Trim()==""){Meldung(UiText.Pick("Gib dem Termin einen Titel.", "Enter an event title."),Feld("Title"));return null;}
   if(!Datum(datum.Text,out d)){Meldung(UiText.Pick("Bitte ein gültiges Datum im Format TT.MM.JJJJ eingeben.", "Enter a valid date in YYYY-MM-DD format."),datum);return null;}
   if(ganz.IsChecked!=true){
    if(!Uhrzeit(von.Text,out start)){Meldung(UiText.Pick("Prüfe den Beginn, z. B. 09:30.", "Check the start time, e.g. 09:30."),von);return null;}
    if(!Uhrzeit(bis.Text,out stop)){Meldung(UiText.Pick("Prüfe die Endzeit, z. B. 10:30.", "Check the end time, e.g. 10:30."),bis);return null;}
    DauerLesen();
   }
   if(serie.SelectedIndex>0&&ende.Text.Trim()!=""&&(!Datum(ende.Text,out last)||last<d)){
    Meldung(UiText.Pick("Das Serienende muss am oder nach dem ersten Termin liegen.", "The series cannot end before the first event."),ende);return null;
   }
   if(mail.IsChecked==true&&!app.db.Smtp.Bereit){Meldung(UiText.Pick("Bitte zuerst den SMTP-Zugang einrichten.", "Set up SMTP first."),mail);return null;}
   if(desk.IsChecked==true||mail.IsChecked==true){
    if(Get<StackPanel>("CustomRow").Visibility==Visibility.Visible&&Feld("Amount").Text.Trim()!=""){
     EigeneZeit();if(Feld("Amount").Text.Trim()!="")return null;
    }
    if(vorlauf.Count<1||vorlauf.Count>12){Meldung(UiText.Pick("Wähle eine bis zwölf Erinnerungszeiten oder schalte die Erinnerungen aus.", "Select 1 to 12 reminder times or turn off reminders."),desk);return null;}
   }
   var t=new Termin{Id=vorlage.Id,Titel=Feld("Title").Text.Trim(),Ort=Feld("Place").Text.Trim(),Notiz=Feld("Notes").Text,
     Start=d.AddMinutes(start),Ende=last,Serie=serie.SelectedIndex,Farbe=farbe,Dauer=minuten,Ganztag=ganz.IsChecked==true,
     Desktop=desk.IsChecked==true,Mail=mail.IsChecked==true,Minuten=vorlauf.Count==0||vorlauf.Count>12?vorlage.Minuten:string.Join(",",vorlauf.Reverse())};
   return t;
  }
  void Speichern(){
   try{
    var t=Lesen();if(t==null)return;
    if(alt!=null&&alt.Serie>0&&t.Serie==0&&MessageBox.Show(w,UiText.Pick("Die gesamte Serie durch einen einzelnen Termin ersetzen?", "Replace the entire series with a single event?"),"Taskbar Calendar",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
    Commit(t);
   }catch(Exception e){Fehler(w,e);}
  }
  void Commit(Termin t){
   var db=app.db;var prev=db.Liste.ToList();var alarms=db.Historie.ToList();
   db.Liste.Remove(alt);if(t!=null)db.Liste.Add(t);
   db.Historie.RemoveAll(h=>h.Id==vorlage.Id&&!h.Fertig);
   try{db.Speichern();}catch{db.Liste=prev;db.Historie=alarms;throw;}
   foreach(var a in alarms.Where(h=>h.Id==vorlage.Id&&!h.Email)){
    Meldungen.Entfernen(a.Marke);
   }
   if(t!=null)app.tag=alt!=null&&t.Am(auswahl)?auswahl:t.Start.Date;
   w.Close();
  }
 }
 void Edit(Termin old){
  Farben();var editor=new Editor(this,old);Modal(editor.w);
 }
 const string Run=@"Software\Microsoft\Windows\CurrentVersion\Run";
 static DockPanel DialogSeite(string file,bool light,Brush accent){
  DockPanel page;
  using(var stream=typeof(Kalender).Assembly.GetManifestResourceStream(file))
   page=(DockPanel)UiText.Load(stream);
  using(var stream=typeof(Kalender).Assembly.GetManifestResourceStream("Dialog.xaml"))
   page.Resources=(ResourceDictionary)UiText.Load(stream);
  var r=page.Resources;
  r["Page"]=light?Brushes.White:B("#202020");
  r["Ink"]=light?B("#161616"):Brushes.White;
  r["Secondary"]=light?B("#555555"):B("#C5C5C5");
  r["Rule"]=light?B("#DEDEDE"):B("#454545");
  r["Edge"]=light?B("#999999"):B("#888888");
  r["Bar"]=light?B("#F3F3F3"):B("#292929");
  r["ButtonFill"]=light?B("#DDDDDD"):B("#484848");
  r["Accent"]=accent;
  return page;
 }
 static DockPanel EinstellungenAnsicht(Post smtp,bool uhr,bool start,bool light,Brush accent){
  var page=DialogSeite("Einstellungen.xaml",light,accent);
  ((ToggleButton)page.FindName("Clock")).IsChecked=uhr;
  ((ToggleButton)page.FindName("Auto")).IsChecked=start;
  ((TextBox)page.FindName("Host")).Text=smtp.Host;
  ((TextBox)page.FindName("Port")).Text=smtp.Port.ToString();
  ((TextBox)page.FindName("User")).Text=smtp.User;
  ((TextBox)page.FindName("From")).Text=smtp.Von;
  ((TextBox)page.FindName("To")).Text=smtp.An;
  if(smtp.Bereit)((TextBlock)page.FindName("PassHelp")).Text=UiText.Pick("Leer lassen, um das gespeicherte Passwort beizubehalten.", "Leave blank to keep the saved password.");
  return page;
 }
 [DllImport("dwmapi.dll")]
 static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int size);
 static void Titelleiste(Window w,bool light){
  var hwnd=new WindowInteropHelper(w).Handle;
  int dark=light?0:1;
  if(DwmSetWindowAttribute(hwnd,20,ref dark,sizeof(int))!=0)
   DwmSetWindowAttribute(hwnd,19,ref dark,sizeof(int));
 }
 void Settings(){
  if(dialog)return;
  var s=db.Smtp;
  bool autorun=Registry.GetValue(@"HKEY_CURRENT_USER\"+Run,"Tageskalender",null)!=null;
  Farben();
  bool light=hell;
  var p=EinstellungenAnsicht(s,db.Uhr,autorun,light,akzent);
  var w=new Window{Title="Taskbar Calendar",Width=570,MinWidth=510,MinHeight=340,MaxHeight=SystemParameters.WorkArea.Height-8,
   SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterScreen,UseLayoutRounding=true,
   Background=(Brush)p.Resources["Page"],ShowInTaskbar=false,Topmost=true,ResizeMode=ResizeMode.CanResize,Content=p};
  if(IsVisible)w.Owner=this;
  w.SourceInitialized+=delegate{Titelleiste(w,light);};
  w.PreviewKeyDown+=(sender,key)=>{if(key.Key==Key.Escape)w.Close();};
  var clock=(ToggleButton)p.FindName("Clock");var auto=(ToggleButton)p.FindName("Auto");
  var host=(TextBox)p.FindName("Host");var port=(TextBox)p.FindName("Port");
  var user=(TextBox)p.FindName("User");var pw=(PasswordBox)p.FindName("Password");
  var from=(TextBox)p.FindName("From");var to=(TextBox)p.FindName("To");
  Func<Post> read=()=>{
   if(host.Text.Trim()==""&&user.Text==""&&to.Text==""&&from.Text==""&&pw.Password=="")return new Post();
   int n;if(!int.TryParse(port.Text,out n)||n<1||n>65535||n==465||host.Text.Trim()==""||user.Text.Trim()=="")throw new Exception(UiText.Pick("SMTP-Server, Benutzer und STARTTLS-Port prüfen.", "Check the SMTP server, username and STARTTLS port."));
   if(pw.Password==""&&(!s.Bereit||host.Text.Trim()!=s.Host||user.Text.Trim()!=s.User||n!=s.Port))throw new Exception(UiText.Pick("Bitte das Passwort für diesen Zugang eingeben.", "Enter the password for this account."));
   return new Post{Host=host.Text.Trim(),Port=n,User=user.Text.Trim(),Geheim=pw.Password==""?s.Geheim:Post.Schutz(pw.Password),
    Von=new MailAddress(from.Text.Trim()).Address,An=new MailAddress(to.Text.Trim()).Address};
  };
  ((Button)p.FindName("Save")).Click+=delegate{
   bool active=db.Uhr;
   try{
    var neu=read();if(!neu.Bereit&&db.Liste.Any(x=>x.Mail))throw new Exception(UiText.Pick("Zuerst E-Mail-Erinnerungen in den Terminen deaktivieren.", "Turn off email reminders for all events first."));
    db.Smtp=neu;db.Uhr=clock.IsChecked==true;db.Speichern();
    if(autorun!=auto.IsChecked.Value)using(var k=Registry.CurrentUser.CreateSubKey(Run)){
     if(auto.IsChecked==true)k.SetValue("Tageskalender","\""+F.Application.ExecutablePath+"\" /still");else k.DeleteValue("Tageskalender",false);
    }
    hook.Aktiv=db.Uhr;w.Close();
   }catch(Exception e){db.Smtp=s;db.Uhr=active;Fehler(w,e);}
  };
  ((Button)p.FindName("Test")).Click+=delegate{
   try{
    var post=read();if(!post.Bereit)throw new Exception(UiText.Pick("SMTP-Daten fehlen.", "Enter your SMTP settings first."));
    if(MessageBox.Show(w,UiText.Pick("Testmail an ", "Send a test email to ")+post.An+UiText.Pick(" senden?", "?"),"Taskbar Calendar",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
    w.IsEnabled=false;ThreadPool.QueueUserWorkItem(delegate{
     string msg=UiText.Pick("Testmail an den SMTP-Server übergeben.", "Test email submitted to the SMTP server.");
     try{post.Senden(TerminMail.Beispiel());}catch(Exception e){msg=Post.Fehlertext(e);}
     Dispatcher.BeginInvoke(new Action(()=>{w.IsEnabled=true;if(w.IsVisible)MessageBox.Show(w,msg);}));
    });
   }catch(Exception e){Fehler(w,e);}
  };
  ((Button)p.FindName("Cancel")).Click+=delegate{w.Close();};
  Modal(w);
 }

 bool aus,sending,dirty,warn;
 bool systemFehler;DateTime gespeichert=DateTime.MinValue;
 void Save(){
  try{db.Speichern();dirty=warn=false;gespeichert=DateTime.Now;}
  catch(Exception e){dirty=true;if(!warn){warn=true;MessageBox.Show(UiText.Pick("Speichern fehlgeschlagen. ", "Could not save. ")+e.Message);}}
 }
 void WindowsStart(){
  try{
   Meldungen.Registrieren(id=>Dispatcher.BeginInvoke(new Action(()=>{
    if(aus)return;
    var h=db.Historie.FirstOrDefault(x=>!x.Email&&x.Marke==id);
    if(dialog){Direkt();return;}
    if(!IsVisible)Toggle();else Activate();
    if(h!=null){tag=h.Terminzeit.Date;klein=false;ebene=0;Zeigen();}
   })));
  }catch(Exception e){SystemHinweis(e);}
 }
 void SystemHinweis(Exception e){
  if(systemFehler)return;
  systemFehler=true;
  MessageBox.Show(UiText.Pick("Windows kann derzeit keine Kalendererinnerung anzeigen.\n", "Windows cannot display a calendar reminder right now.\n")+Post.Fehlertext(e)+
    UiText.Pick("\n\nBitte unter Einstellungen → System → Benachrichtigungen und Aktionen prüfen.", "\n\nCheck Settings → System → Notifications & actions."),"Taskbar Calendar",MessageBoxButton.OK,MessageBoxImage.Warning);
 }
 void Erinnern(Alarm h){
  try{
   Meldungen.Anzeigen(h);h.Fertig=true;systemFehler=false;
  }catch(Exception e){
   h.Versuche++;h.Wann=DateTime.Now.AddMinutes(5);
   SystemHinweis(e);
  }
  Save();
 }
 void Tick(){
  var now=DateTime.Now;
  if(IsVisible&&zeit!=null)zeit.Text=now.ToString("HH:mm:ss");
  if(heute!=now.Date){if(tag==heute)tag=now.Date;heute=now.Date;if(IsVisible)Zeigen();}
  if(db.Sammeln(now)||dirty||(now-gespeichert).TotalMinutes>=5)Save();

  var due=db.Historie.Where(x=>!x.Fertig&&x.Wann<=now).OrderBy(x=>x.Wann).ToList();
  var desk=due.FirstOrDefault(x=>!x.Email);if(desk!=null)Erinnern(desk);
  var mail=due.FirstOrDefault(x=>x.Email);
  if(!sending&&mail!=null&&db.Smtp.Bereit){
   sending=true;var smtp=db.Smtp;
   var eintrag=db.Liste.FirstOrDefault(t=>t.Id==mail.Id);
   ThreadPool.QueueUserWorkItem(delegate{
    string error=null;
    try{smtp.Senden(new TerminMail(mail,eintrag));}
    catch(Exception e){error=Post.Fehlertext(e);}
    Dispatcher.BeginInvoke(new Action(()=>{
     sending=false;
     if(error==null)mail.Fertig=true;
     else{
      mail.Versuche++;mail.Wann=DateTime.Now.AddMinutes(5);
      if(mail.Versuche>=5)mail.Fertig=true;
      if(mail.Versuche==1||mail.Fertig)MessageBox.Show((mail.Fertig?UiText.Pick("Versand nach 5 Versuchen beendet. ", "Stopped after 5 attempts. "):UiText.Pick("Neuer Versuch in 5 Minuten. ", "Retrying in 5 minutes. "))+error,UiText.Pick("Taskbar Calendar · E-Mail fehlgeschlagen", "Taskbar Calendar · Email failed"),MessageBoxButton.OK,MessageBoxImage.Warning);
     }
     Save();
    }));
   });
  }
 }
 Window verwaltung;
 readonly List<EventWaitHandle> befehle=new List<EventWaitHandle>();
 readonly List<RegisteredWaitHandle> listener=new List<RegisteredWaitHandle>();
 void Verbinden(int index, Action aktion){
  var e=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\Tageskalender_9DE7B021_Aktion_"+index);
  befehle.Add(e);
  listener.Add(ThreadPool.RegisterWaitForSingleObject(e,(o,t)=>Dispatcher.BeginInvoke(new Action(()=>{
   if(aus)return;
   if(dialog){Direkt();return;}
   Schliessen();aktion();
  })),null,Timeout.Infinite,false));
 }
 EventWaitHandle aufruf;
 RegisteredWaitHandle empfang;

 void Schliessen(){

  if(verwaltung!=null)verwaltung.Hide();
 }
 void Beenden(){
  if(dialog||aus)return;
  aus=true;Schliessen();hook.Stop();
  if(empfang!=null)empfang.Unregister(null);
  foreach(var l in listener)l.Unregister(null);
  foreach(var h in befehle)h.Dispose();
  Save();Meldungen.Ende();Application.Current.Shutdown();
 }
 StackPanel MenueInhalt(){
  var p=new StackPanel{Margin=M(4,4)};
  var titel=T("Taskbar Calendar",13,muted);titel.Margin=new Thickness(13,5,0,8);p.Children.Add(titel);
  Action<string,string,Action> punkt=(zeichen,name,aktion)=>{
   var r=Row();r.Width=198;
   var icon=T(zeichen,15);icon.FontFamily=new FontFamily("Segoe MDL2 Assets");icon.Width=30;
   r.Children.Add(icon);r.Children.Add(T(name,13));
   var b=Flat(r,()=>{Schliessen();Dispatcher.BeginInvoke(aktion);});
   b.Height=32;b.BorderThickness=new Thickness(0);
   b.MouseEnter+=delegate{b.Background=linie;};b.MouseLeave+=delegate{b.Background=Brushes.Transparent;};
   b.GotKeyboardFocus+=delegate{b.Background=linie;};b.LostKeyboardFocus+=delegate{b.Background=Brushes.Transparent;};
   System.Windows.Automation.AutomationProperties.SetName(b,name);p.Children.Add(b);
  };
  punkt("\uE787",UiText.Pick("Kalender öffnen", "Open calendar"),()=>{if(!IsVisible)Toggle();else Activate();});
  punkt("\uE710",UiText.Pick("Neuer Termin", "New event"),()=>{if(!dialog){tag=DateTime.Today;Edit(null);}});
  punkt("\uE713",UiText.Pick("Einstellungen", "Settings"),Settings);
  p.Children.Add(new Border{Height=1,Background=linie,Margin=M(7,4)});
  punkt("\uE7E8",UiText.Pick("Kalender beenden", "Quit calendar"),Beenden);
  return p;
 }
 void Verwaltung(){
  if(aus)return;
  if(dialog){foreach(Window w in Application.Current.Windows)if(w.IsVisible&&w.Title!=UiText.Pick("Erinnerung", "Reminder")&&w!=this)w.Activate();return;}
  if(IsVisible)Hide();
  Farben();
  if(verwaltung==null){
   verwaltung=new Window{Title=UiText.Pick("Taskbar Calendar verwalten", "Manage Taskbar Calendar"),WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,
    ShowInTaskbar=false,Topmost=true,Width=232,Height=190,FontFamily=FontFamily,UseLayoutRounding=true};
   verwaltung.Deactivated+=delegate{Schliessen();};
   verwaltung.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape)Schliessen();};
   verwaltung.Closing+=(s,e)=>{if(!aus){e.Cancel=true;Schliessen();}};
  }
  var p=MenueInhalt();
  verwaltung.Foreground=fg;verwaltung.Background=bg;
  verwaltung.Content=new Border{Child=p,BorderThickness=new Thickness(1),BorderBrush=hover};
  double k=Skalierung(verwaltung);
  var a=F.Screen.FromPoint(F.Cursor.Position).WorkingArea;
  verwaltung.Left=a.Right*k-verwaltung.Width;verwaltung.Top=a.Bottom*k-verwaltung.Height;
  verwaltung.Show();verwaltung.Activate();p.Children[1].Focus();
 }
 void Direkt(){Schliessen();Verwaltung();}
 static void MenueDienst(){
  // Nur die für diese Anwendung eingerichtete portable Installation berücksichtigen.
  var dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Windhawk");
  var exe=Path.Combine(dir,"windhawk.exe");
  var config=Path.Combine(dir,"AppData","Engine","Mods","local@tageskalender.ini");
  if(!File.Exists(exe)||!File.Exists(config))return;
  try{
   var identity=System.Security.Principal.WindowsIdentity.GetCurrent();
   if(new System.Security.Principal.WindowsPrincipal(identity).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator))return;
   if(System.Diagnostics.Process.GetProcessesByName("windhawk").Any(p=>p.SessionId==System.Diagnostics.Process.GetCurrentProcess().SessionId))return;
   if(File.ReadAllLines(config).Any(l=>l.Trim()=="Disabled=1"))return;
   System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe,"-tray-only"){
    WorkingDirectory=dir,UseShellExecute=false,WindowStyle=System.Diagnostics.ProcessWindowStyle.Hidden});
  }catch(Exception e){MessageBox.Show(UiText.Pick("Windhawk konnte nicht gestartet werden. Verwaltung über TaskbarCalendar.exe öffnen.\n", "Could not start Windhawk. Open TaskbarCalendar.exe to manage the calendar.\n")+e.Message);}
 }
 public void Start(bool still,EventWaitHandle signal){
  WindowsStart();
  aufruf=signal;
  empfang=ThreadPool.RegisterWaitForSingleObject(aufruf,(o,timeout)=>Dispatcher.BeginInvoke(new Action(Direkt)),null,Timeout.Infinite,false);
  hook.Aktiv=db.Uhr;hook.Umschalten=()=>Dispatcher.BeginInvoke(new Action(Toggle));
  Verbinden(0,()=>{if(!IsVisible)Toggle();else Activate();});
  Verbinden(1,()=>{tag=DateTime.Today;Edit(null);});
  Verbinden(2,Settings);
  Verbinden(3,Beenden);
  MenueDienst();
  hook.Fehler=()=>Dispatcher.BeginInvoke(new Action(()=>{MessageBox.Show(UiText.Pick("Uhr nicht erreichbar. Zum Verwalten TaskbarCalendar.exe erneut öffnen.", "Clock unavailable. Run TaskbarCalendar.exe again to manage the calendar."));Direkt();}));
  hook.Start();
  var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};timer.Tick+=delegate{Tick();};timer.Start();
  if(!still)Toggle();
 }
 static void Test(){
  foreach(bool direkt in new[]{true,false}){
   var probe=new Kalender(new Daten());
   for(int i=0;i<4;i++){
    probe.Direkt();
    if(!probe.verwaltung.IsVisible)throw new Exception("Verwaltung nicht sichtbar");
    probe.Schliessen();
   }
   probe.Toggle();probe.Hide();probe.aus=true;probe.verwaltung.Close();probe.Close();
  }
  if(ServicePointManager.SecurityProtocol!=SecurityProtocolType.SystemDefault)throw new Exception("TLS-Systemstandard fehlt");
  if(!Post.Fehlertext(new Exception("SMTP",new Exception("TLS"))).Contains("TLS"))throw new Exception("Fehlerdetails fehlen");
  Daten.Datei=Path.Combine(Environment.CurrentDirectory,"testdaten.xml");
  var now=new DateTime(2026,12,19,13,0,0);
  var d=new Daten{Zuletzt=now.AddMinutes(-5)};
  var x=new Termin{Start=now.AddMinutes(15),Serie=2,Titel=UiText.Pick("Prüfung", "Exam"),Minuten="15, 0",Mail=true};
  d.Liste.Add(x);d.Sammeln(now);d.Sammeln(now);
  if(d.Historie.Count!=2||!x.Am(now.AddDays(7))||x.Am(now.AddDays(1)))throw new Exception("Serie");
  d.Speichern();d=Daten.Lesen();d.Sammeln(now.AddHours(1));d.Speichern();
  if(d.Historie.Count!=4||d.Liste[0].Titel!=UiText.Pick("Prüfung", "Exam"))throw new Exception("Speicherung");
  d.Sammeln(now.AddDays(7).AddHours(1));if(d.Historie.Count!=8)throw new Exception("Nachholen");
  var win=new Kalender(d);win.tag=now.Date;
  Action<string,int> render=(file,height)=>{
   win.Zeigen();
   if(win.Height!=height)throw new Exception("Fensterhöhe "+file);
   var size=new Size(362,height);
   win.Measure(size);win.Arrange(new Rect(size));win.UpdateLayout();
   var root=(FrameworkElement)win.Content;root.Measure(size);root.Arrange(new Rect(size));root.UpdateLayout();
   var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap(362,height,96,96,PixelFormats.Pbgra32);
   bmp.Render(root);var png=new System.Windows.Media.Imaging.PngBitmapEncoder();png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
   using(var stream=File.Create(file+".png"))png.Save(stream);
  };
  var leer=new Daten();var gespeichert=win.db;win.db=leer;win.tag=DateTime.Today;render("standard",518);win.db=gespeichert;win.tag=now.Date;
  render("termin",576);
  win.tag=now.Date.AddDays(1);render("leer",518);
  win.tag=now.Date;
  for(int n=0;n<4;n++)d.Liste.Add(new Termin{Titel=UiText.Pick("Beispiel", "Example"),Start=now.AddHours(n+1),Farbe=n+1});
  render("viele",680);win.klein=true;render("kompakt",518);
  win.ebene=1;win.Zeigen();win.ebene=2;win.Zeigen();
  var panel=win.MenueInhalt();
  var rahmen=new Border{Child=panel,Background=win.bg,BorderThickness=new Thickness(1),BorderBrush=win.hover};
  TextBlock.SetForeground(rahmen,win.fg);
  rahmen.Measure(new Size(232,190));rahmen.Arrange(new Rect(0,0,232,190));rahmen.UpdateLayout();
  var bild=new System.Windows.Media.Imaging.RenderTargetBitmap(232,190,96,96,PixelFormats.Pbgra32);
  bild.Render(rahmen);var enc=new System.Windows.Media.Imaging.PngBitmapEncoder();enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bild));
  using(var f=File.Create("menue.png"))enc.Save(f);
  var z=new Termin{Start=new DateTime(2024,2,29),Serie=4};
  if(z.Am(new DateTime(2025,2,28))||!z.Am(new DateTime(2028,2,29)))throw new Exception("Schaltjahr");
  if(!File.Exists(Daten.Datei+".bak"))throw new Exception("Backup");
  foreach(bool light in new[]{true,false}){
   var smtp=new Post{Host="smtp.example.org",User="name@example.org",Von="name@example.org",An="privat@example.org",Geheim="test"};
   var page=EinstellungenAnsicht(smtp,true,false,light,B("#00858A"));
   page.Measure(new Size(554,900));
   int h=(int)Math.Ceiling(page.DesiredSize.Height);
   page.Arrange(new Rect(0,0,554,h));page.UpdateLayout();
   var shot=new System.Windows.Media.Imaging.RenderTargetBitmap(554,h,96,96,PixelFormats.Pbgra32);
   shot.Render(page);var png=new System.Windows.Media.Imaging.PngBitmapEncoder();png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(shot));
   using(var f=File.Create(light?"hell.png":"dunkel.png"))png.Save(f);
   page.Measure(new Size(500,400));page.Arrange(new Rect(0,0,500,400));page.UpdateLayout();
   if(((Button)page.FindName("Save")).ActualHeight<30||((TextBox)page.FindName("Host")).Text!=smtp.Host)throw new Exception(UiText.Pick("Einstellungen", "Settings"));
  }
  var testApp=new Kalender(new Daten());testApp.db.Smtp=new Post{Host="example.org",Geheim="test"};
  var sample=new Termin{Start=now.Date.AddHours(23.5),Dauer=90,Serie=2,Ende=now.Date.AddDays(42),Titel=UiText.Pick("Projektbesprechung", "Project meeting"),Ort=UiText.Pick("Konferenzraum", "Conference room"),Farbe=1,Minuten="60,15",Mail=true,Notiz=UiText.Pick("Tagesordnung und offene Fragen besprechen.", "Review the agenda and discuss open questions.")};
  foreach(bool light in new[]{true,false}){
   testApp.hell=light;testApp.fg=light?Brushes.Black:Brushes.White;
   foreach(var old in new Termin[]{null,sample}){
    var editor=new Editor(testApp,old);
    var page=editor.page;
    if(old!=null)editor.Get<StackPanel>("CustomRow").Visibility=Visibility.Visible;
    page.Measure(new Size(628,900));int h=(int)Math.Ceiling(page.DesiredSize.Height);
    page.Arrange(new Rect(0,0,628,h));page.UpdateLayout();
    var shot=new System.Windows.Media.Imaging.RenderTargetBitmap(628,h,96,96,PixelFormats.Pbgra32);
    shot.Render(page);var png=new System.Windows.Media.Imaging.PngBitmapEncoder();png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(shot));
    using(var f=File.Create((light?"licht":"nacht")+(old==null?"neu":"serie")+".png"))png.Save(f);
    if(old!=null){
     foreach(var name in new[]{"Duration","Repeat","Unit"}){
      var combo=editor.Get<ComboBox>(name);
      var toggle=(ToggleButton)VisualTreeHelper.GetChild(VisualTreeHelper.GetChild(combo,0),0);
      var arrow=(FrameworkElement)toggle.Template.FindName("Chevron",toggle);
      var mid=arrow.TranslatePoint(new Point(arrow.ActualWidth/2,arrow.ActualHeight/2),combo);
      if(Math.Abs(mid.Y-combo.ActualHeight/2)>0.6||Math.Abs(combo.ActualWidth-mid.X-17)>0.6)throw new Exception("Pfeil "+name+" "+mid);
     }
     var t=editor.Lesen();
     if(t==null||t.Start!=old.Start||t.Dauer!=90||t.Ende!=old.Ende||t.Serie!=2||t.Minuten!="60,15"||t.Farbe!=1||!t.Mail||t.Id!=old.Id)throw new Exception("Serie bearbeitet");
    }else{
     if(editor.Lesen()!=null)throw new Exception("Titel");
     editor.Get<TextBox>("Title").Text="Test";
     editor.Get<TextBox>("Start").Text="930";
     if(editor.Get<TextBox>("Finish").Text!="10:30")throw new Exception("Kurzzeit");
     editor.Get<TextBox>("Finish").Text="1115";
     if(editor.Lesen().Dauer!=105)throw new Exception("Dauer");
     editor.Get<ComboBox>("Duration").SelectedIndex=0;
     if(editor.Lesen().Dauer!=15)throw new Exception("Schnellauswahl");
     editor.Get<TextBox>("Amount").Text="2";editor.Get<ComboBox>("Unit").SelectedIndex=2;
     editor.Get<Button>("Add").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
     if(editor.Lesen().Minuten!="2880,15")throw new Exception("Vorlauf");
     editor.Get<ToggleButton>("All").IsChecked=true;
     if(editor.Lesen().Start.TimeOfDay!=TimeSpan.Zero)throw new Exception("Ganztag");
    }
    if(!light&&old==null){
     editor.w.Show();editor.w.UpdateLayout();
     editor.Get<Button>("Pick").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
     editor.w.UpdateLayout();
     editor.Get<ComboBox>("Repeat").SelectedIndex=2;
     editor.Get<TextBox>("Until").Text="2000-01-01";editor.Get<TextBox>("Date").Text="2026-01-01";
     if(editor.Lesen()!=null)throw new Exception("Serienende");
     editor.Get<ComboBox>("Duration").IsDropDownOpen=true;editor.w.UpdateLayout();
     editor.Get<ComboBox>("Duration").IsDropDownOpen=false;
    }
    editor.w.Close();
   }
  }
  var alarm=new Alarm{Titel="Tag <A> & B",Text="Köln & Bonn"};
  var xml=new System.Xml.XmlDocument();xml.LoadXml(Meldungen.Vorlage(alarm));
  if(xml.SelectSingleNode("//text").InnerText!=alarm.Titel||xml.SelectNodes("//action").Count!=2||alarm.Marke.Length!=16)throw new Exception("Benachrichtigung");
  if(!xml.InnerText.Contains("Köln & Bonn") || !xml.OuterXml.Contains(UiText.Pick("Später erinnern","Snooze")))throw new Exception("Toast language");
  TerminMail.Test();
  File.WriteAllText("test.log","OK");
 }
 [STAThread]public static void Main(string[] args){
  UiText.Initialize(args.Contains("/test") ? (args.Contains("/en") ? "en-US" : args.Contains("/de") ? "de-DE" : null) : null);
  bool test=args.Contains("/test");
  try{
   var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
   if(test){Test();return;}
   if(args.Length==1&&args[0]=="/infotest"){
    var probe=new Alarm{Titel="Taskbar Calendar",Text=UiText.Pick("Test der Windows-Benachrichtigungen", "Windows notification test")};
    try{
     Meldungen.Anzeigen(probe,true);
     for(int i=0;i<30&&!Meldungen.ImCenter(probe.Marke);i++)Thread.Sleep(200);
     Environment.ExitCode=Meldungen.ImCenter(probe.Marke)?0:3;
    }catch(Exception e){Environment.ExitCode=e.HResult;}
    finally{Meldungen.Entfernen(probe.Marke);}
    return;
   }
   bool first;
   using(var mutex=new Mutex(true,@"Local\Tageskalender_9DE7B021",out first)){
    using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\Tageskalender_Menue_9DE7B021")){
     if(!first){if(!args.Contains("/still")&&!args.Contains("/benachrichtigung"))signal.Set();return;}
     var win=new Kalender(Daten.Lesen());win.Start(args.Contains("/still")||args.Contains("/benachrichtigung"),signal);app.Run();GC.KeepAlive(mutex);
    }
   }
  }catch(Exception e){if(test)File.WriteAllText("test.log",e.ToString());else MessageBox.Show(Post.Fehlertext(e)+"\n\n"+e.TargetSite,"Taskbar Calendar");}
 }
}










