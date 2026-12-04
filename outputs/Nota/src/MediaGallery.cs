using System;using System.Collections.Generic;using System.IO;using System.Linq;using System.Text.RegularExpressions;using System.Windows;using System.Windows.Controls;using System.Windows.Media;using System.Windows.Media.Imaging;
namespace Nota {
 public static class ClipboardMedia {
  static BitmapSource Decode(byte[] bytes){if(bytes==null||bytes.Length>32*1024*1024)return null;using(var stream=new MemoryStream(bytes)){var frame=BitmapDecoder.Create(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad).Frames[0];frame.Freeze();return frame;}}
  static byte[] Bytes(object value){var bytes=value as byte[];if(bytes!=null)return bytes;var stream=value as Stream;if(stream==null)return null;long before=stream.CanSeek?stream.Position:0;if(stream.CanSeek)stream.Position=0;try{using(var output=new MemoryStream()){byte[] buffer=new byte[8192];int count;while((count=stream.Read(buffer,0,buffer.Length))>0){if(output.Length+count>32*1024*1024)return null;output.Write(buffer,0,count);}return output.ToArray();}}finally{if(stream.CanSeek)stream.Position=before;}}
  public static BitmapSource Read(IDataObject data){
   foreach(string format in new[]{"PNG","image/png","JFIF","image/jpeg",DataFormats.Bitmap,"DeviceIndependentBitmap","HTML Format"})try{
    if(!data.GetDataPresent(format))continue;object value=data.GetData(format);var source=value as BitmapSource;if(source!=null){var copy=source.Clone();copy.Freeze();return copy;}
    var bitmap=value as System.Drawing.Image;if(bitmap!=null){using(var output=new MemoryStream()){bitmap.Save(output,System.Drawing.Imaging.ImageFormat.Png);return Decode(output.ToArray());}}
    if(format=="HTML Format"){var html=value as string;if(html==null)continue;var match=Regex.Match(html,"src=[\"']data:image/(?:png|jpeg|gif|webp);base64,([^\"']+)",RegexOptions.IgnoreCase);if(match.Success&&match.Groups[1].Length<32*1024*1024)return Decode(Convert.FromBase64String(match.Groups[1].Value));continue;}
    byte[] bytes=Bytes(value);if(format=="DeviceIndependentBitmap"&&bytes!=null&&bytes.Length>=40){int header=BitConverter.ToInt32(bytes,0);if(header<40||header>bytes.Length)continue;int bits=BitConverter.ToUInt16(bytes,14),colors=BitConverter.ToInt32(bytes,32),compression=BitConverter.ToInt32(bytes,16);long palette=colors>0?colors:bits<=8?1L<<bits:0;long offset=14L+header+4*palette+(header==40&&compression==3?12:0);if(offset>bytes.Length+14)continue;using(var output=new MemoryStream())using(var writer=new BinaryWriter(output)){writer.Write((ushort)0x4d42);writer.Write(bytes.Length+14);writer.Write(0);writer.Write((int)offset);writer.Write(bytes);bytes=output.ToArray();}}
    if(bytes!=null)return Decode(bytes);
   }catch(ArgumentException){}catch(NotSupportedException){}catch(FileFormatException){}catch(FormatException){}catch(System.Runtime.InteropServices.COMException){}
   return null;
  }
 }
 public class MessageGallery:Grid {
  public static readonly DependencyProperty FilesProperty=DependencyProperty.Register("Files",typeof(IEnumerable<string>),typeof(MessageGallery),new PropertyMetadata(null,delegate(DependencyObject d,DependencyPropertyChangedEventArgs e){((MessageGallery)d).Build();}));
  public IEnumerable<string> Files{get{return (IEnumerable<string>)GetValue(FilesProperty);}set{SetValue(FilesProperty,value);}}
  public MessageGallery(){HorizontalAlignment=HorizontalAlignment.Left;Width=280;SizeChanged+=delegate{Height=ActualWidth*(Children.Count==1?.72:Children.Count==2?.5:1);};}
  void Build(){Children.Clear();RowDefinitions.Clear();ColumnDefinitions.Clear();var files=(Files??new string[0]).ToList();Visibility=files.Count==0?Visibility.Collapsed:Visibility.Visible;if(files.Count==0)return;int count=Math.Min(4,files.Count),columns=count==1?1:2,rows=count>2?2:1;for(int i=0;i<columns;i++)ColumnDefinitions.Add(new ColumnDefinition());for(int i=0;i<rows;i++)RowDefinitions.Add(new RowDefinition());
   for(int i=0;i<count;i++){bool extra=i==3&&files.Count>4;string name=files[i];var tile=new Grid{Margin=new Thickness(1)};var photo=new Image{Stretch=Stretch.UniformToFill};try{photo.Source=Thumbnail.Load(Thumbnail.Store.ImagePath(name),600);}catch{}tile.Children.Add(photo);if(extra){tile.Children.Add(new Border{Background=new SolidColorBrush(Color.FromArgb(130,0,0,0))});tile.Children.Add(new TextBlock{Text="+"+(files.Count-4),FontSize=26,FontWeight=FontWeights.SemiBold,Foreground=Brushes.White,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center});}
    tile.SizeChanged+=delegate(object sender,SizeChangedEventArgs e){var item=(Grid)sender;item.Clip=new RectangleGeometry(new Rect(0,0,item.ActualWidth,item.ActualHeight),8,8);};
    var button=new Button{Content=tile,Tag=extra?"gallery":"image",CommandParameter=extra?(object)files:name,Padding=new Thickness(0),BorderThickness=new Thickness(0),Background=Brushes.Transparent,HorizontalContentAlignment=HorizontalAlignment.Stretch,VerticalContentAlignment=VerticalAlignment.Stretch,ToolTip=extra?L.T("View all ")+files.Count+L.T(" images"):L.T("Open image")};System.Windows.Automation.AutomationProperties.SetName(button,button.ToolTip.ToString());Grid.SetRow(button,i/columns);Grid.SetColumn(button,i%columns);Children.Add(button);
   }
   Height=280*(count==1?.72:count==2?.5:1);
  }
 }
 public partial class MainWindow {
  ImageSource GalleryThumbnail(string file,int width){try{return Thumbnail.Load(store.ImagePath(file),width);}catch{return null;}}
  NotaDialog BuildGalleryDialog(IList<string> files){var w=CreateDialog(L.T("Images · ")+files.Count,720,620,true);var grid=new WrapPanel{Margin=new Thickness(12)};foreach(string name in files){string file=name;var photo=new Image{Source=GalleryThumbnail(file,380),Stretch=Stretch.UniformToFill};var clip=new Grid{Width=195,Height=155};clip.Clip=new RectangleGeometry(new Rect(0,0,195,155),10,10);clip.Children.Add(photo);var button=new Button{Content=clip,Padding=new Thickness(0),Margin=new Thickness(5),ToolTip=L.T("Open image")};System.Windows.Automation.AutomationProperties.SetName(button,L.T("Open image ")+(grid.Children.Count+1));button.Click+=delegate{var view=CreateDialog(L.T("Image"),800,610,true);view.Body=new Image{Source=GalleryThumbnail(file,1600),Stretch=Stretch.Uniform,Margin=new Thickness(16)};OpenDialog(view,w);};grid.Children.Add(button);}w.Body=new ScrollViewer{Content=grid,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};return w;}
  void ViewGallery(IList<string> files){try{OpenDialog(BuildGalleryDialog(files));}catch(Exception error){ShowShareStatus(L.T("Image unavailable: ")+error.Message);}}

 }
}
