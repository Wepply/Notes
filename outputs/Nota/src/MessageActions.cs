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
   var target=chat.Entries.FirstOrDefault(n=>n.Id==id);if(target==null){Notice("Citazione",L.T("The original message is no longer available. Its quote has been kept."));return;}
   search.Clear();RenderEntries(false);RevealEntry(target);var item=entries.ItemContainerGenerator.ContainerFromItem(target) as ListBoxItem;if(item!=null)item.Focus();
  }
  void UpdatePinned() {
   if(root==null||chat==null)return;var count=chat.Entries.Count(n=>n.Pinned);var button=Find<Button>("PinnedMessages");button.Visibility=count==0?Visibility.Collapsed:Visibility.Visible;
   button.Content=new TextBlock {Text="⌖  "+count+(count==1?L.T(" pinned message"):L.T(" pinned messages")),TextTrimming=TextTrimming.CharacterEllipsis,FontSize=12};
  }
  void ShowPinned() {
   var w=CreateDialog(L.T("Pinned messages"),470,380,true);var list=new ListBox {Margin=new Thickness(18,8,18,18),ItemsSource=chat.Entries.Where(n=>n.Pinned).ToList(),DisplayMemberPath="Preview"};w.Body=list;
   list.MouseDoubleClick+=delegate{var n=list.SelectedItem as Entry;if(n!=null){w.Close();GoToEntry(n.Id);}};
   list.PreviewKeyDown+=delegate(object sender,KeyEventArgs e){if(e.Key==Key.Enter&&list.SelectedItem is Entry){e.Handled=true;var id=((Entry)list.SelectedItem).Id;w.Close();GoToEntry(id);}};
   list.ToolTip=L.T("Double-click or press Enter to go to the message");OpenDialog(w);
  }
  void KeepActionsOpen(ContextMenu menu,Entry n) {n.ActionsOpen=true;menu.Closed+=delegate{n.ActionsOpen=false;};}
  void ShowEntryMenu(ButtonBase button,Entry n) {
   var menu=BuildEntryMenu(n);KeepActionsOpen(menu,n);menu.PlacementTarget=button;menu.IsOpen=true;
  }
  ContextMenu BuildEntryMenu(Entry n){var menu=CreateMenu();if(store.Suite!=null&&!chat.IsNetwork){var maps=new MenuItem{Header=L.T("Add to WeMaps"),Icon=MenuIcon("share")};maps.Click+=delegate{AddToWeMaps(n);};menu.Items.Add(maps);}foreach(string key in store.Data.Preferences.ExtraActions){if((key=="codex"||key=="claude")&&!store.Data.Preferences.Connected(key))continue;if(key=="edit"&&chat.IsNetwork&&n.SenderId!=store.Data.Profile.Id)continue;if(key=="side"&&chat.IsNetwork)continue;string action=key;var item=new MenuItem{Header=ActionLabel(key,n),Icon=ActionIcon(key)};item.Click+=delegate{ActOnEntry(action,n);};menu.Items.Add(item);}if(n.HasReceipt&&n.Delivery=="pending"){var retry=new MenuItem{Header=L.T("Retry sending"),Icon=MenuIcon("share")};retry.Click+=delegate{ActOnEntry("retry",n);};menu.Items.Add(retry);}return menu;}
  UIElement MenuIcon(string action) {
   string data;
   switch(action) {
    case "quote":data="M9,5 L3,11 L9,17 M3,11 H14 Q21,11 21,19";break;
    case "share":data="M13,3 L21,10 L13,17 V12 C7,12 4,14 2,19 C2,10 6,7 13,7 Z";break;
    case "toggle":data="M3,12 L9,18 L21,5";break;
    case "search":data="M17,10 A7,7 0 1 1 3,10 A7,7 0 1 1 17,10 M15,15 L21,21";break;
    case "person":data="M12,3 A4,4 0 1 1 12,11 A4,4 0 1 1 12,3 M4,21 V19 A8,7 0 0 1 20,19 V21 Z";break;
    case "people":data="M9,3 A4,4 0 1 1 9,11 A4,4 0 1 1 9,3 M1,21 V19 A8,7 0 0 1 17,19 V21 Z M17,4 A4,4 0 0 1 17,11 M20,15 Q23,16 23,21";break;
    case "settings":data="M9,3 L9.5,1.5 H14.5 L15,3 L17,4.2 L18.6,3.8 L21.1,8.1 L20,9.3 V12.7 L21.1,13.9 L18.6,18.2 L17,17.8 L15,19 L14.5,20.5 H9.5 L9,19 L7,17.8 L5.4,18.2 L2.9,13.9 L4,12.7 V9.3 L2.9,8.1 L5.4,3.8 L7,4.2 Z M15.5,11 A3.5,3.5 0 1 1 8.5,11 A3.5,3.5 0 1 1 15.5,11";break;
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
    case "down":data="M12,3 V21 M5,14 L12,21 L19,14";break;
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
  void UpdateSelection() {int count=Selected().Count;Find<TextBlock>("SelectedCount").Text=count+(count==1?L.T(" selected message"):L.T(" selected messages"));foreach(string name in new[]{"SelectedDone","SelectedTodo","SelectedDelete","SelectedShare","SelectedCodex"})Find<Button>(name).IsEnabled=count>0;}
  void SetSelectedDone(bool done) {foreach(var n in Selected())n.Done=done;if(Save()){EndSelection();Refresh(false);}}
  void DeleteSelected() {
   var selected=Selected();if(selected.Count==0)return;
   if(!Confirm(L.T("Delete messages"),L.T("Delete ")+selected.Count+L.T(" selected messages?\nYou can undo the last deletion."),L.T("Delete")))return;
   DeleteEntries(selected);
  }
  void DeleteEntries(List<Entry> selected) {
   if(selected.Count==0||!SafeSaveDraft())return;
   RememberDelete();if(selected.Contains(editing))StopEditing();
   foreach(var n in selected)chat.Entries.Remove(n);if(Save()){EndSelection();Refresh(false);}
  }
 }
}
