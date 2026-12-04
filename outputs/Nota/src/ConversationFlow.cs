using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Nota {
 public partial class MainWindow {
  sealed class ReadingPosition {
   public double Offset,AnchorY;public bool Bottom;public string Anchor;
   public int Caret,SelectionLength;
  }
  readonly Dictionary<string,ReadingPosition> readingPositions=new Dictionary<string,ReadingPosition>();
  ObservableCollection<Entry> visibleEntries;
  ReadingPosition unfilteredPosition;
  string visibleChat,visibleQuery;
  int timelineRevision;bool restoringTimeline,followLatest=true;
  ScrollViewer TimelineScroll {get{return VisualChildren(entries).OfType<ScrollViewer>().FirstOrDefault();}}

  void InitializeConversationFlow(){
   Find<Button>("LatestMessage").Click+=delegate{QueueReadingPosition(new ReadingPosition{Bottom=true},true);composer.Focus();};
   // Cancel queued navigation if the reader starts interacting before the next layout.
   entries.PreviewMouseWheel+=delegate{timelineRevision++;};
   entries.PreviewMouseDown+=delegate{timelineRevision++;};
   entries.AddHandler(ScrollViewer.ScrollChangedEvent,new ScrollChangedEventHandler(delegate(object sender,ScrollChangedEventArgs e){
    var scroll=TimelineScroll;if(scroll==null||e.OriginalSource!=scroll)return;
    if(!restoringTimeline){
     if(e.ViewportHeightChange!=0&&followLatest){scroll.ScrollToEnd();}
     else if(e.VerticalChange!=0)followLatest=scroll.ScrollableHeight-scroll.VerticalOffset<24;
    }
    UpdateLatestButton();
   }));
  }
  ReadingPosition CaptureReadingPosition(){
   var scroll=TimelineScroll;var position=new ReadingPosition{Bottom=true,Caret=composer.SelectionStart,SelectionLength=composer.SelectionLength};
   if(scroll==null)return position;
   position.Offset=scroll.VerticalOffset;position.Bottom=scroll.ScrollableHeight-scroll.VerticalOffset<24;
   foreach(var row in VisualChildren(entries).OfType<ListBoxItem>()){
    var note=row.DataContext as Entry;if(note==null)continue;var at=row.TranslatePoint(new Point(),entries);
    if(at.Y+row.ActualHeight<=0||at.Y>=entries.ActualHeight)continue;
    if(position.Anchor==null||at.Y<position.AnchorY){position.Anchor=note.Id;position.AnchorY=at.Y;}
   }
   return position;
  }
  void RememberConversation(){
   if(chat==null)return;var position=CaptureReadingPosition();
   if(!string.IsNullOrEmpty(visibleQuery)&&unfilteredPosition!=null){unfilteredPosition.Caret=position.Caret;unfilteredPosition.SelectionLength=position.SelectionLength;position=unfilteredPosition;}
   readingPositions[chat.Id]=position;chat.Reading=new SavedReadingPosition{Anchor=position.Anchor,AnchorY=position.AnchorY,Offset=position.Offset,Bottom=position.Bottom};
  }
  void RestoreComposerSelection(){
   ReadingPosition position;if(!readingPositions.TryGetValue(chat.Id,out position)){composer.CaretIndex=composer.Text.Length;return;}
   int start=Math.Min(position.Caret,composer.Text.Length);composer.Select(start,Math.Min(position.SelectionLength,composer.Text.Length-start));
  }
  void QueueReadingPosition(ReadingPosition position,bool reveal=false){
   int revision=++timelineRevision;string chatId=chat.Id;
   Dispatcher.BeginInvoke(new Action(delegate{
    if(revision!=timelineRevision||chat.Id!=chatId){if(chat.Id==chatId)entries.Opacity=1;return;}
    restoringTimeline=true;
    try{
     entries.UpdateLayout();var scroll=TimelineScroll;if(scroll==null)return;
     followLatest=position.Bottom;
     if(position.Bottom){if(entries.Items.Count>0)entries.ScrollIntoView(entries.Items[entries.Items.Count-1]);scroll.ScrollToEnd();}
     else {
      var anchor=visibleEntries.FirstOrDefault(n=>n.Id==position.Anchor);
      if(anchor!=null){entries.ScrollIntoView(anchor);entries.UpdateLayout();var row=entries.ItemContainerGenerator.ContainerFromItem(anchor) as ListBoxItem;
       if(row!=null)scroll.ScrollToVerticalOffset(scroll.VerticalOffset+row.TranslatePoint(new Point(),entries).Y-position.AnchorY);
       else scroll.ScrollToVerticalOffset(position.Offset);
      }else scroll.ScrollToVerticalOffset(position.Offset);
     }
     entries.UpdateLayout();if(position.Bottom){scroll.ScrollToEnd();entries.UpdateLayout();}UpdateLatestButton();
     entries.BeginAnimation(UIElement.OpacityProperty,null);entries.Opacity=1;
    }finally{restoringTimeline=false;entries.Opacity=1;}
   }),DispatcherPriority.Render);
  }
  void UpdateLatestButton(){
   var scroll=TimelineScroll;var button=Find<Button>("LatestMessage");if(button==null)return;
   int unread=chat==null?0:chat.UnreadCount;if(!Equals(button.Tag,unread)){button.Tag=unread;if(unread>0){button.Width=double.NaN;button.Padding=new Thickness(12,7,12,7);button.Content=new TextBlock{Text=unread+L.T(" new ↓"),FontSize=11};}else{button.Width=32;button.Padding=new Thickness(8);button.Content=MenuIcon("down");}}
   bool show=scroll!=null&&scroll.ScrollableHeight-scroll.VerticalOffset>Math.Max(80,scroll.ViewportHeight*.2);
   if(show==(button.Visibility==Visibility.Visible))return;
   button.Visibility=show?Visibility.Visible:Visibility.Collapsed;
   if(show&&MotionActive)UiMotion.Enter(button,0,4,.96,130);
  }
  void ReconcileEntries(List<Entry> view,string query,bool bottom){
   bool changedChat=visibleChat!=chat.Id,changedQuery=visibleQuery!=query;
   ReadingPosition position;
   if(changedChat){if(store.Data.Preferences.OpenAtLatest)position=new ReadingPosition{Bottom=true};else if(!readingPositions.TryGetValue(chat.Id,out position)){var saved=chat.Reading;position=saved==null?new ReadingPosition{Bottom=true}:new ReadingPosition{Bottom=saved.Bottom,Offset=saved.Offset,Anchor=saved.Anchor,AnchorY=saved.AnchorY};}unfilteredPosition=null;entries.BeginAnimation(UIElement.OpacityProperty,null);entries.Opacity=0;}
   else position=CaptureReadingPosition();
   if(bottom){position=new ReadingPosition{Bottom=true};unfilteredPosition=null;}
   else if(changedQuery&&!changedChat){
    if(query.Length>0){if(string.IsNullOrEmpty(visibleQuery))unfilteredPosition=position;position=new ReadingPosition{Bottom=false};}
    else {position=unfilteredPosition??position;unfilteredPosition=null;}
   }
   // Ordinary edits keep the existing containers, thumbnails and hover state alive.
   if(visibleEntries==null||changedChat||changedQuery){visibleEntries=new ObservableCollection<Entry>(view);entries.ItemsSource=visibleEntries;}
   else {
    var wanted=new HashSet<Entry>(view);
    for(int i=visibleEntries.Count-1;i>=0;i--)if(!wanted.Contains(visibleEntries[i]))visibleEntries.RemoveAt(i);
    for(int i=0;i<view.Count;i++){
     if(i<visibleEntries.Count&&visibleEntries[i]==view[i])continue;
     int previous=visibleEntries.IndexOf(view[i]);if(previous>=0)visibleEntries.Move(previous,i);else visibleEntries.Insert(i,view[i]);
    }
   }
   MessageLayout.Prepare(view);visibleChat=chat.Id;visibleQuery=query;
   QueueReadingPosition(position,changedChat&&MotionActive);
  }
  void RevealEntry(Entry note){
   timelineRevision++;entries.ScrollIntoView(note);entries.UpdateLayout();followLatest=false;
   var host=MessageHost(note);if(host!=null&&MotionActive)UiMotion.Enter(host,0,0,.99,180,.55);
   UpdateLatestButton();
  }
 }
}
