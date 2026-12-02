using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml;

class BuildBrand {
 [STAThread] static int Main(string[] args) {
  try {
   string folder=args[0];
   string xaml="<ResourceDictionary xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\">";
   xaml+=Drawing(Path.Combine(folder,"logo-on-dark.svg"),"BrandOnDark");
   xaml+=Drawing(Path.Combine(folder,"logo-on-light.svg"),"BrandOnLight");
   xaml+=Drawing(Path.Combine(folder,"logo-bg-dark.svg"),"BrandBgDark");
   xaml+=Drawing(Path.Combine(folder,"logo-bg-light.svg"),"BrandBgLight");
   xaml+=Drawing(Path.Combine(folder,"OAI_OpenAI-Blossom_Black.svg"),"OpenAIBlossomBlack");
   xaml+=Drawing(Path.Combine(folder,"OAI_OpenAI-Blossom_White.svg"),"OpenAIBlossomWhite");
   xaml+="</ResourceDictionary>";
   File.WriteAllText(Path.Combine(folder,"Brand.xaml"),xaml,Encoding.UTF8);
   var resources=(ResourceDictionary)XamlReader.Parse(xaml);
   IconFile((DrawingImage)resources["BrandOnDark"],Path.Combine(folder,"Nota.ico"));
   IconFile((DrawingImage)resources["BrandOnLight"],Path.Combine(folder,"Nota-light.ico"));
   Console.WriteLine("Logo vettoriale e icone multirisoluzione preparati."); return 0;
  } catch(Exception e) {Console.Error.WriteLine(e);return 1;}
 }
 static string Drawing(string file,string key) {
  var doc=new XmlDocument();doc.XmlResolver=null;doc.Load(file);
  var ns=new XmlNamespaceManager(doc.NameTable);ns.AddNamespace("svg","http://www.w3.org/2000/svg");
  var colors=new Dictionary<string,string>();
  var style=doc.SelectSingleNode("//svg:style",ns);
  if(style!=null)foreach(Match match in Regex.Matches(style.InnerText,@"\.(\S+)\s*\{fill:(#[0-9a-fA-F]{6})\}"))colors[match.Groups[1].Value]=match.Groups[2].Value;
  var s=new StringBuilder("<DrawingImage x:Key=\""+key+"\"><DrawingImage.Drawing><DrawingGroup>");
  foreach(XmlElement path in doc.SelectNodes("//svg:path",ns))s.Append("<GeometryDrawing Brush=\"").Append(path.HasAttribute("fill")?path.GetAttribute("fill"):colors[path.GetAttribute("class")]).Append("\" Geometry=\"F1 ").Append(path.GetAttribute("d")).Append("\"/>");
  return s.Append("</DrawingGroup></DrawingImage.Drawing></DrawingImage>").ToString();
 }
 static void IconFile(DrawingImage logo,string file) {
  int[] sizes={16,24,32,48,64,128,256};var frames=new List<byte[]>();
  foreach(int size in sizes) {
   var bounds=logo.Drawing.Bounds;double space=size>=32?2:1;double scale=(size-2*space)/Math.Max(bounds.Width,bounds.Height);
   var v=new DrawingVisual();using(var dc=v.RenderOpen()) {
    dc.PushTransform(new TranslateTransform((size-bounds.Width*scale)/2-bounds.X*scale,(size-bounds.Height*scale)/2-bounds.Y*scale));
    dc.PushTransform(new ScaleTransform(scale,scale));dc.DrawDrawing(logo.Drawing);dc.Pop();dc.Pop();
   }
   var bitmap=new RenderTargetBitmap(size,size,96,96,PixelFormats.Pbgra32);bitmap.Render(v);
   if(size>=64) {var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));using(var ms=new MemoryStream()){encoder.Save(ms);frames.Add(ms.ToArray());}}
   else frames.Add(Dib(bitmap,size));
  }
  using(var writer=new BinaryWriter(File.Create(file))) {
   writer.Write((ushort)0);writer.Write((ushort)1);writer.Write((ushort)sizes.Length);int offset=6+16*sizes.Length;
   for(int i=0;i<sizes.Length;i++){writer.Write((byte)(sizes[i]==256?0:sizes[i]));writer.Write((byte)(sizes[i]==256?0:sizes[i]));writer.Write((byte)0);writer.Write((byte)0);writer.Write((ushort)1);writer.Write((ushort)32);writer.Write(frames[i].Length);writer.Write(offset);offset+=frames[i].Length;}
   foreach(var frame in frames)writer.Write(frame);
  }
 }
 static byte[] Dib(BitmapSource source,int size) {
  var pixels=new byte[size*size*4];new FormatConvertedBitmap(source,PixelFormats.Bgra32,null,0).CopyPixels(pixels,size*4,0);
  int maskStride=((size+31)/32)*4;var mask=new byte[maskStride*size];
  using(var ms=new MemoryStream())using(var w=new BinaryWriter(ms)){
   w.Write(40);w.Write(size);w.Write(size*2);w.Write((ushort)1);w.Write((ushort)32);w.Write(0);w.Write(pixels.Length+mask.Length);w.Write(0);w.Write(0);w.Write(0);w.Write(0);
   for(int y=size-1;y>=0;y--){w.Write(pixels,y*size*4,size*4);for(int x=0;x<size;x++)if(pixels[(y*size+x)*4+3]==0)mask[(size-1-y)*maskStride+x/8]|=(byte)(128>>(x%8));}
   w.Write(mask);w.Flush();return ms.ToArray();
  }
 }
}
