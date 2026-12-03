using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Nota {
 public partial class MainWindow {
  bool selecting;
  void InitializeMessageActions() {
   Find<Button>("CancelReply").Click+=delegate{chat.DraftQuote=null;RenderReply();Save();composer.Focus();};
   Find<Button>("PinnedMessages").Click+=delegate{ShowPinned();};
   Find<Button>("CancelSelection").Click+=delegate{EndSelection();};
   Find<Button>("SelectAll").Click+=delegate{var visible=entries.Items.Cast<Entry>().ToList();bool all=visible.All(n=>n.IsSelected);foreach(var n in visible)n.IsSelected=!all;UpdateSelection();};
   Find<Button>("SelectedDone").Click+=delegate{SetSelectedDone(true);};
   Find<Button>("SelectedTodo").Click+=delegate{SetSelectedDone(false);};
   Find<Button>("SelectedDelete").Click+=delegate{DeleteSelected();};
   Find<Button>("SelectedShare").Click+=delegate{ShareEntries(Selected());};
   Find<Button>("SelectedCodex").Click+=delegate{ShareEntries(Selected(),"codex");};
   entries.PreviewMouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e) {
    if(!selecting)return;var element=e.OriginalSource as DependencyObject;bool button=false;
    while(element!=null && !(element is ListBoxItem)) {if(element is ButtonBase)button=true;element=VisualTreeHelper.GetParent(element);}
    var item=element as ListBoxItem;var n=item==null?null:item.DataContext as Entry;
    if(n!=null&&!button){n.IsSelected=!n.IsSelected;UpdateSelection();e.Handled=true;}
   };
  }
  void RenderReply() {if(root==null||chat==null)return;var panel=Find<Grid>("ReplyBanner");panel.Visibility=editing==null&&chat.DraftQuote!=null?Visibility.Visible:Visibility.Collapsed;Find<TextBlock>("ReplyPreview").Text=chat.DraftQuote==null?"":chat.DraftQuote.Preview;}
  void QuoteEntry(Entry n) {
   if(editing!=null&&!CommitEdit())return;if(!SafeSaveDraft())return;
   chat.DraftQuote=Quote.From(n);RenderReply();Save();composer.Focus();
  }
  void GoToEntry(string id) {
   var target=chat.Entries.FirstOrDefault(n=>n.Id==id);if(target==null){Notice("Citazione","Il messaggio originale non è più presente. La citazione è stata conservata.");return;}
   search.Clear();RenderEntries(false);RevealEntry(target);var item=entries.ItemContainerGenerator.ContainerFromItem(target) as ListBoxItem;if(item!=null)item.Focus();
  }
  void UpdatePinned() {
   if(root==null||chat==null)return;var count=chat.Entries.Count(n=>n.Pinned);var button=Find<Button>("PinnedMessages");button.Visibility=count==0?Visibility.Collapsed:Visibility.Visible;
   button.Content=new TextBlock {Text="⌖  "+count+(count==1?" messaggio fissato":" messaggi fissati"),TextTrimming=TextTrimming.CharacterEllipsis,FontSize=12};
  }
  void ShowPinned() {
   var w=CreateDialog("Messaggi fissati",470,380,true);var list=new ListBox {Margin=new Thickness(18,8,18,18),ItemsSource=chat.Entries.Where(n=>n.Pinned).ToList(),DisplayMemberPath="Preview"};w.Body=list;
   list.MouseDoubleClick+=delegate{var n=list.SelectedItem as Entry;if(n!=null){w.Close();GoToEntry(n.Id);}};
   list.PreviewKeyDown+=delegate(object sender,KeyEventArgs e){if(e.Key==Key.Enter&&list.SelectedItem is Entry){e.Handled=true;var id=((Entry)list.SelectedItem).Id;w.Close();GoToEntry(id);}};
   list.ToolTip="Doppio clic o Invio per andare al messaggio";OpenDialog(w);
  }
  void KeepActionsOpen(ContextMenu menu,Entry n) {n.ActionsOpen=true;menu.Closed+=delegate{n.ActionsOpen=false;};}
  void ShowEntryMenu(ButtonBase button,Entry n) {
   var menu=BuildEntryMenu(n);KeepActionsOpen(menu,n);menu.PlacementTarget=button;menu.IsOpen=true;
  }
  ContextMenu BuildEntryMenu(Entry n) {
   var menu=CreateMenu();
   foreach(string key in new[]{"quote","share","codex","claude","edit","toggle"})if(!store.Data.Preferences.HoverActions.Contains(key)&&((key!="codex"&&key!="claude")||store.Data.Preferences.Connected(key))){string action=key;string label=key=="quote"?"Rispondi con citazione":key=="share"?"Condividi":key=="edit"?"Modifica":key=="toggle"?(n.Done?"Segna da fare":"Segna come fatto"):"Invia a "+IntegrationDiscovery.Name(key);var item=new MenuItem{Header=label,Icon=key=="codex"||key=="claude"?IntegrationIcon(key,16):MenuIcon(key)};item.Click+=delegate{ActOnEntry(action,n);};menu.Items.Add(item);}
   if(menu.Items.Count>0)menu.Items.Add(new Separator());
   foreach(var pair in new[]{new[]{n.Pinned?"Rimuovi dai fissati":"Fissa messaggio","pin"},new[]{n.SavedInChat?"Non salvare in chat":"Salva in chat","keep"},new[]{"Elimina","delete"},new[]{"Seleziona messaggi","select-start"},new[]{"Copia","copy"},new[]{n.IsLeft?"Sposta a destra":"Sposta a sinistra","side"}}) {
    string action=pair[1];if(action=="side"&&chat.IsNetwork)continue;var item=new MenuItem {Header=pair[0],Icon=MenuIcon(action=="pin"&&n.Pinned?"unpin":action=="side"?(n.IsLeft?"right":"left"):action)};item.Click+=delegate{ActOnEntry(action,n);};menu.Items.Add(item);
   }
   return menu;
  }
  UIElement MenuIcon(string action) {
   string data;
   switch(action) {
    case "quote":data="M9,4 H3 V11 H8 C8,15 6,17 3,18 M20,4 H14 V11 H19 C19,15 17,17 14,18";break;
    case "share":data="M13,3 L21,10 L13,17 V12 C7,12 4,14 2,19 C2,10 6,7 13,7 Z";break;
    case "toggle":data="M3,12 L9,18 L21,5";break;
    case "search":data="M17,10 A7,7 0 1 1 3,10 A7,7 0 1 1 17,10 M15,15 L21,21";break;
    case "person":data="M12,3 A4,4 0 1 1 12,11 A4,4 0 1 1 12,3 M4,21 V19 A8,7 0 0 1 20,19 V21 Z";break;
    case "people":data="M9,3 A4,4 0 1 1 9,11 A4,4 0 1 1 9,3 M1,21 V19 A8,7 0 0 1 17,19 V21 Z M17,4 A4,4 0 0 1 17,11 M20,15 Q23,16 23,21";break;
    case "appearance":data="M12,3 A9,9 0 1 1 12,21 A9,9 0 1 1 12,3 Z M12,3 V21";break;
    case "integrations":data="M8,3 V8 M16,3 V8 M5,8 H19 V11 A7,7 0 0 1 5,11 Z M12,18 V22";break;
    case "folder":data="M3,7 V4 H10 L13,7 H21 V20 H3 Z M3,10 H21";break;
    case "more":data="M3,12 H5 M11,12 H13 M19,12 H21";break;
    case "chat":data="M4,4 H20 V17 H9 L4,21 Z";break;
    case "restore":data="M3,9 V3 H9 M3,3 L10,10 M15,21 H21 V15 M14,14 L21,21";break;
    case "keep":data="M6,3 H18 V22 L12,17 L6,22 Z";break;
    case "pin":data="M8,3 H16 M9,3 V10 L6,14 V15 H18 V14 L15,10 V3 M12,15 V22";break;
    case "unpin":data="M8,3 H16 M9,3 V7 M15,3 V10 L18,14 V15 H12 M9,11 L6,14 V15 H8 M12,15 V22 M3,3 L21,21";break;
    case "delete":data="M3,6 H21 M9,6 V3 H15 V6 M6,6 L7,21 H17 L18,6 M10,10 V17 M14,10 V17";break;
    case "select-start":data="M4,4 H20 V20 H4 Z M8,12 L11,15 L17,9";break;
    case "copy":data="M8,8 H21 V21 H8 Z M16,8 V3 H3 V16 H8";break;
    case "left":data="M20,12 H4 M10,6 L4,12 L10,18";break;
    case "right":data="M4,12 H20 M14,6 L20,12 L14,18";break;
    case "tag":data="M3,3 H12 L22,13 L13,22 L3,12 Z M7,7 H7.1";break;
    default:data="M4,15 L15,4 L20,9 L9,20 L3,21 Z M13,6 L18,11";break;
   }
   var icon=new System.Windows.Shapes.Path {Data=Geometry.Parse(data),Width=16,Height=16,Stretch=Stretch.Uniform,StrokeThickness=1.5,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round};
   icon.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty,"Text");return icon;
  }
  void StartSelection(Entry first) {
   if(editing!=null&&!CommitEdit())return;if(!SafeSaveDraft())return;
   quickSend.Clear();selecting=true;foreach(var n in chat.Entries){n.IsSelecting=true;n.IsSelected=n==first;}
   Find<Border>("ComposerArea").Visibility=desktopMode?Visibility.Visible:Visibility.Collapsed;Find<Border>("SelectionArea").Visibility=Visibility.Visible;UpdateSelection();
  }
  void EndSelection() {if(!selecting)return;selecting=false;foreach(var n in chat.Entries){n.IsSelecting=false;n.IsSelected=false;}Find<Border>("SelectionArea").Visibility=Visibility.Collapsed;Find<Border>("ComposerArea").Visibility=Visibility.Visible;composer.Focus();}
  List<Entry> Selected(){return chat.Entries.Where(n=>n.IsSelected).ToList();}
  void UpdateSelection() {int count=Selected().Count;Find<TextBlock>("SelectedCount").Text=count+(count==1?" messaggio selezionato":" messaggi selezionati");foreach(string name in new[]{"SelectedDone","SelectedTodo","SelectedDelete","SelectedShare","SelectedCodex"})Find<Button>(name).IsEnabled=count>0;}
  void SetSelectedDone(bool done) {foreach(var n in Selected())n.Done=done;if(Save()){EndSelection();Refresh(false);}}
  void DeleteSelected() {
   var selected=Selected();if(selected.Count==0)return;
   if(!Confirm("Elimina messaggi","Eliminare "+selected.Count+" messaggi selezionati?\nPuoi annullare l'ultima eliminazione.","Elimina"))return;
   DeleteEntries(selected);
  }
  void DeleteEntries(List<Entry> selected) {
   if(selected.Count==0||!SafeSaveDraft())return;
   RememberDelete();if(selected.Contains(editing))StopEditing();
   foreach(var n in selected)chat.Entries.Remove(n);if(Save()){EndSelection();Refresh(false);}
  }
 }
}
