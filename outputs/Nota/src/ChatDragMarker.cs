using System.Windows;using System.Windows.Controls;using System.Windows.Documents;using System.Windows.Media;
namespace Nota {
 class ChatDropMarker:Adorner {
  public bool After;Brush color;
  public ChatDropMarker(ListBoxItem item,bool after,Brush brush):base(item){After=after;color=brush;IsHitTestVisible=false;}
  protected override void OnRender(DrawingContext dc){double y=After?AdornedElement.RenderSize.Height:0;var pen=new Pen(color,2){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};dc.DrawLine(pen,new Point(6,y),new Point(AdornedElement.RenderSize.Width-6,y));}
 }
 public partial class MainWindow {
  ChatDropMarker chatMarker;AdornerLayer chatMarkerLayer;
  void ClearChatMarker(){if(chatMarker!=null&&chatMarkerLayer!=null)chatMarkerLayer.Remove(chatMarker);chatMarker=null;chatMarkerLayer=null;}
  void ShowChatMarker(ListBoxItem target,bool after){if(chatMarker!=null&&chatMarker.AdornedElement==target&&chatMarker.After==after)return;ClearChatMarker();if(target==null)return;chatMarkerLayer=AdornerLayer.GetAdornerLayer(target);if(chatMarkerLayer!=null){chatMarker=new ChatDropMarker(target,after,(Brush)root.Resources["Accent"]);chatMarkerLayer.Add(chatMarker);}}
 }
}
