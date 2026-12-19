using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Collections.Generic;

class AppIcon {
 static Color C(string hex){return ColorTranslator.FromHtml("#"+hex);}
 static GraphicsPath Round(float x,float y,float w,float h,float r){
  var p=new GraphicsPath(); float d=2*r;
  p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);
  p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();return p;
 }
 static void Shape(Graphics g,float x,float y,float w,float h,float r,string a,string b,float angle=70){
  using(var p=Round(x,y,w,h,r))
  using(var fill=new LinearGradientBrush(new RectangleF(x-.03f,y-.03f,w+.06f,h+.06f),C(a),C(b),angle))g.FillPath(fill,p);
 }
 static Bitmap Draw(int n){
  int factor=n<96?8:4;int px=n*factor;
  using(var raw=new Bitmap(px,px,PixelFormat.Format32bppArgb))
  using(var g=Graphics.FromImage(raw)){
   g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
   g.ScaleTransform(px/32f,px/32f);
   bool small=n<=24;
   Shape(g,2,4,28,26,3.8f,"137DEE","003A9C");
   Shape(g,2,3.5f,28,25.5f,3.8f,"6BCFFF","0B67DD");
   Shape(g,2,3.5f,28,12,3.8f,"16BEFF","0052CE",27);
   using(var clip=new Region(new RectangleF(2,10,28,18))){
    g.SetClip(clip,CombineMode.Replace);
    Shape(g,2,6,28,22,3.8f,"FFFFFF","A7DFFF",62);
    g.ResetClip();
   }
   foreach(float x in new float[]{8,21}){
    Shape(g,x-.35f,3.4f,3.7f,4.6f,1.8f,"005BC2","0047B8");
    Shape(g,x,1.5f,3,5.5f,1.45f,"30B7FE","074CC2",55);
   }
   if(small){
    for(int row=0;row<2;row++)for(int col=0;col<3;col++){
     bool marked=row==1&&col==2;
     float side=marked?6:4;
     Shape(g,8+8*col-side/2,16+6*row-side/2,side,side,1,marked?"008AFF":"318FE4",marked?"0047BC":"1669C6");
    }
   }else{
    for(int row=0;row<3;row++)for(int col=0;col<4;col++){
     float x=7+6*col,y=14+5*row;
     if(row==1&&col==2){
      Shape(g,x-2.65f,y-2.55f,5.3f,5.3f,1.3f,"149DFF","003DB6",55);
     }else{
      Shape(g,x-1.6f,y-1.35f,3.2f,2.7f,.65f,"419CF1","2477D3");
     }
    }
   }
   var result=new Bitmap(n,n,PixelFormat.Format32bppArgb);
   using(var output=Graphics.FromImage(result)){
    output.InterpolationMode=InterpolationMode.HighQualityBicubic;output.PixelOffsetMode=PixelOffsetMode.HighQuality;
    output.DrawImage(raw,new Rectangle(0,0,n,n),0,0,px,px,GraphicsUnit.Pixel);
   }
   return result;
  }
 }
 static byte[] Frame(Bitmap b){
  int n=b.Width;
  using(var mem=new MemoryStream()){
   if(n==256)b.Save(mem,ImageFormat.Png);
   else using(var w=new BinaryWriter(mem)){
    int stride=(n+31)/32*4;
    w.Write(40);w.Write(n);w.Write(n*2);w.Write((short)1);w.Write((short)32);w.Write(0);w.Write(n*n*4);w.Write(new byte[16]);
    byte[] mask=new byte[stride*n];
    for(int y=0;y<n;y++)for(int x=0;x<n;x++){
     var c=b.GetPixel(x,n-1-y);w.Write(c.ToArgb());
     if(c.A==0)mask[y*stride+x/8]|=(byte)(128>>(x%8));
    }
    w.Write(mask);
   }
   return mem.ToArray();
  }
 }
 public static void Main(){
  int[] sizes={16,20,24,32,40,48,64,96,128,256};
  var frames=new List<byte[]>();
  using(var preview=new Bitmap(512,206))
  using(var g=Graphics.FromImage(preview)){
   g.Clear(C("F2F4F7"));g.FillRectangle(Brushes.Black,0,103,512,103);
   int pos=15;
   foreach(int n in sizes)using(var b=Draw(n)){
    frames.Add(Frame(b));
    if(n==256)b.Save("Kalender.png",ImageFormat.Png);
    if(n<=96){for(int i=0;i<2;i++)g.DrawImageUnscaled(b,pos,103*i+(103-n)/2);pos+=n+18;}
   }
   preview.Save("Testicons.png",ImageFormat.Png);
  }
  using(var w=new BinaryWriter(File.Create("Kalender.ico"))){
   w.Write((short)0);w.Write((short)1);w.Write((short)sizes.Length);
   int offset=6+16*sizes.Length;
   for(int i=0;i<sizes.Length;i++){
    w.Write((byte)sizes[i]);w.Write((byte)sizes[i]);w.Write((short)0);w.Write((short)1);w.Write((short)32);
    w.Write(frames[i].Length);w.Write(offset);offset+=frames[i].Length;
   }
   foreach(var f in frames)w.Write(f);
  }
 }
}
