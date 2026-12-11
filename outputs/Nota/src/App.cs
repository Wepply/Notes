using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Shell;
using Forms = System.Windows.Forms;

namespace Nota {
 public class MessageWidth : IValueConverter {
  public object Convert(object value,Type type,object parameter,System.Globalization.CultureInfo culture) {
   var parts=((string)parameter).Split(',');double maximum=double.Parse(parts[0],System.Globalization.CultureInfo.InvariantCulture),padding=double.Parse(parts[1],System.Globalization.CultureInfo.InvariantCulture);
   return Math.Max(60,Math.Min(maximum,(double)value-padding));
  }
  public object ConvertBack(object value,Type type,object parameter,System.Globalization.CultureInfo culture){throw new NotSupportedException();}
 }
 public class Thumbnail : IValueConverter {
  public static Store Store;
  public object Convert(object v, Type t, object p, System.Globalization.CultureInfo c) {
   try { return Load(Store.ImagePath((string)v), 520); } catch { return null; }
  }
  public object ConvertBack(object v, Type t, object p, System.Globalization.CultureInfo c) { throw new NotSupportedException(); }
  public static BitmapImage Load(string path, int width) {
   var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.DecodePixelWidth = width;
   b.UriSource = new Uri(path); b.EndInit(); b.Freeze(); return b;
  }
 }
 public partial class MainWindow : Window {
  readonly Store store;
  Grid root;
  ListBox chats, entries;
  TextBox composer, search;
  TextBlock title;
  WrapPanel pendingPanel;
  Button undoButton, send;
  Chat chat;
  Entry editing;
  List<string> pending = new List<string>();
  string undoSnapshot;
  bool loading, quitting;
  Forms.NotifyIcon tray;
  System.Drawing.Icon brandOnDarkIcon, brandOnLightIcon;
  DispatcherTimer draftTimer;
  KeyboardHook hook;
  HwndSource source;
  IntPtr handle;
  WindowState restoreState=WindowState.Normal;
  readonly QuickSend quickSend = new QuickSend();
  readonly Stopwatch inputClock = Stopwatch.StartNew();
  public MainWindow(Store s) {
   store = s; Thumbnail.Store = s; L.Language=s.Data.Preferences.Language;
   Title = "Nota"; Width = 800; Height = 640; MinWidth = 490; MinHeight = 390;
   WindowStartupLocation = WindowStartupLocation.CenterScreen;
   WindowStyle = WindowStyle.None;
   WindowChrome.SetWindowChrome(this,new WindowChrome { CaptionHeight=46, ResizeBorderThickness=new Thickness(6), GlassFrameThickness=new Thickness(0), CornerRadius=new CornerRadius(8), UseAeroCaptionButtons=false });
   WindowSupport.Attach(this);
   FontFamily = new FontFamily("Segoe UI"); FontSize = 13;
   using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Main.xaml"))
   using (var reader = new StreamReader(stream)) root = (Grid)XamlReader.Parse(L.Xaml(reader.ReadToEnd().Replace("_ASSEMBLY_",Assembly.GetExecutingAssembly().GetName().Name)));
   Content = root;
   using(var brand=Assembly.GetExecutingAssembly().GetManifestResourceStream("Brand.xaml")) root.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Load(brand));
   brandOnDarkIcon=LoadBrandIcon("Nota.ico"); brandOnLightIcon=LoadBrandIcon("Nota-light.ico");
   ApplyAppearance();
   chats = Find<ListBox>("Chats"); entries = Find<ListBox>("Entries"); composer = Find<TextBox>("Composer"); search = Find<TextBox>("Search");
   title = Find<TextBlock>("ChatTitle");
   pendingPanel = Find<WrapPanel>("PendingImages"); undoButton = Find<Button>("Undo"); send = Find<Button>("Send");
   root.Resources["Thumb"] = new Thumbnail();
   entries.ItemTemplate = MakeEntryTemplate();
   Find<Button>("NewChat").Click += delegate { NewConversation(); };
   Find<Button>("ToggleSidebar").Click += delegate { ToggleSidebar(); };
   Find<Button>("ToggleSearch").Click += delegate { ToggleSearch(); };
   Find<Button>("AppearanceButton").Click += delegate { ShowAppearance(); };
   Find<Button>("Minimize").Click += delegate { WindowState=WindowState.Minimized; };
   Find<Button>("Maximize").Click += delegate { WindowState=WindowState==WindowState.Maximized ? WindowState.Normal : WindowState.Maximized; };
   Find<Button>("CloseWindow").Click += delegate { Close(); };
   Find<Button>("CancelEdit").Click += delegate { StopEditing(); };
   Find<Button>("Attach").Click += delegate { Attach(); };
   send.Click += delegate { quickSend.Clear(); Submit(); };
   undoButton.Click += delegate { UndoDelete(); };
   chats.SelectionChanged += delegate { if (!loading && chats.SelectedItem is Chat) Switch((Chat)chats.SelectedItem); };
   search.TextChanged += delegate { if (chat != null) RenderEntries(false); };
   draftTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(650) };
   draftTimer.Tick += delegate { draftTimer.Stop(); if (editing == null) SafeSaveDraft(); };
   composer.TextChanged += delegate { UpdateSendState();if (!loading) { quickSend.Clear(); draftTimer.Stop(); draftTimer.Start(); } };
   composer.LostKeyboardFocus += delegate { quickSend.Clear(); };
   composer.PreviewKeyDown += ComposerKey;DataObject.AddPastingHandler(composer,PasteMedia);
   root.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(EntryAction));
   PreviewKeyDown += WindowKey;
   AllowDrop = true;
   PreviewDragOver += ImageDragOver;
   Drop += ImageDrop;
   Closing += delegate(object sender, System.ComponentModel.CancelEventArgs e) { if (!quitting) { e.Cancel = true; HideWindow(); } };
   StateChanged += delegate { if(chatLocked&&WindowState==WindowState.Minimized){WindowState=WindowState.Normal;return;} if (WindowState != WindowState.Minimized) restoreState=WindowState; Find<Button>("Maximize").Content=WindowState==WindowState.Maximized ? "\uE923" : "\uE922"; };
   SourceInitialized += delegate { InitNative(); };
   Loaded += delegate { AnimateWindowEntry();composer.Focus(); if (s.Warning != null) Notice(L.T("Archive recovery"), s.Warning); };
   ReloadChats(store.Data.Selected); ApplySidebar();
   InitializeMessageActions();
   InitializeChatOrganization();
   InitializeLayout();
   InitializeMotion();
   InitializeConversationFlow();
   InitializeDesktopMode();InitializeIntegrations();InitializeExperience();InitializeRetention();InitializeUpdates();InitializeWeSuite();
   Microsoft.Win32.SystemEvents.UserPreferenceChanged += SystemThemeChanged;
  }
  T Find<T>(string name) where T : FrameworkElement { return (T)root.FindName(name); }
  void ImageDragOver(object sender,DragEventArgs e){if(e.Data.GetDataPresent(DataFormats.FileDrop)){e.Effects=DragDropEffects.Copy;e.Handled=true;if(desktopMode)SetDesktopRevealed(true);}}
  void ImageDrop(object sender,DragEventArgs e){if(e.Data.GetDataPresent(DataFormats.FileDrop)){AddFiles((string[])e.Data.GetData(DataFormats.FileDrop));e.Handled=true;}}
  DataTemplate MakeEntryTemplate() {
   using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Entry.xaml"))
   using(var reader=new StreamReader(stream)){
    var xml=new System.Xml.XmlDocument{XmlResolver=null};xml.LoadXml(L.Xaml(reader.ReadToEnd().Replace("_ASSEMBLY_",Assembly.GetExecutingAssembly().GetName().Name)));var ns=new System.Xml.XmlNamespaceManager(xml.NameTable);ns.AddNamespace("x","http://schemas.microsoft.com/winfx/2006/xaml");var panel=xml.SelectSingleNode("//*[@x:Name='HoverActions']",ns);
    var children=panel.ChildNodes.Cast<System.Xml.XmlNode>().OfType<System.Xml.XmlElement>().ToDictionary(e=>e.GetAttribute("Tag"));foreach(string action in store.Data.Preferences.HoverActions.Concat(children.Keys.Except(store.Data.Preferences.HoverActions)).ToList()){System.Xml.XmlElement element;if(children.TryGetValue(action,out element)){element.SetAttribute("Visibility",action=="edit"&&store.Data.Preferences.HoverActions.Contains("edit")?"{Binding CanEdit,Converter={StaticResource BoolVisible}}":"{DynamicResource Action:"+action+"}");panel.AppendChild(element);}}return (DataTemplate)XamlReader.Parse(xml.OuterXml);
   }
  }
  void ReloadChats(string selected) {
   foreach(string id in readingPositions.Keys.Where(id=>!store.Data.Chats.Any(c=>c.Id==id)).ToList())readingPositions.Remove(id);
   EndSelection();
   loading = true; chats.ItemsSource = null; chats.ItemsSource = store.Data.Chats;
   chat = store.Data.Chats.FirstOrDefault(c => c.Id == selected) ?? store.Data.Chats[0];BeginUnreadVisit(); RefreshChatList();
   editing = null; composer.Text = chat.Draft ?? ""; pending = new List<string>(chat.DraftImages);
   loading = false; UpdateEditMode(); Refresh(false); RenderPending();
  }
  void Switch(Chat next) {
   if(next==chat)return;
   RememberConversation();
   EndSelection();
   if (chat != null) { if (editing != null) { if (!CommitEdit()) { loading = true; chats.SelectedItem = chat; loading = false; return; } } else if (!SafeSaveDraft()) return; }
   StopTyping();chat = next; store.Data.Selected = chat.Id;BeginUnreadVisit();
   loading = true; search.Text = ""; composer.Text = chat.Draft ?? ""; pending = new List<string>(chat.DraftImages); loading = false;
   UpdateEditMode(); Refresh(false); RenderPending(); Save(); composer.Focus();RestoreComposerSelection();
  }
  bool Save() {
   try { store.Save(); return true; }
   catch (Exception e) { Notice(L.T("Could not save"), L.T("Could not save: ") + e.Message + L.T("\nYour data is still open. Do not quit the app.")); return false; }
  }
  bool SafeSaveDraft() {
   if (loading || chat == null || editing != null) return true;
   chat.Draft = composer.Text; chat.DraftImages = new List<string>(pending); return Save();
  }
  void Refresh(bool bottom) {
   title.Text = chat.Name;RenderReply();UpdatePinned();UpdateTitleFade();
   chat.RefreshPreview();RenderEntries(bottom);
  }
  void RenderEntries(bool bottom) {
   if (loading) return;
   string q = search.Text.Trim();
   var view = chat.Entries.Where(n => q.Length == 0 || n.Text.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0).ToList();
   ReconcileEntries(view,q,bottom);Find<StackPanel>("Empty").Visibility = view.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
   Find<TextBlock>("EmptyCaption").Text = chat.Entries.Count == 0 ? L.T("No notes yet.") : L.T("No results.");
  }
  void NewChat() {
   var name = Ask(L.T("New chat"), L.T("What would you like to call this space?"), ""); if (name == null) return;
   if (editing != null && !CommitEdit()) return; if (!SafeSaveDraft()) return;
   try { var c = store.AddChat(name); ReloadChats(c.Id); composer.Focus(); } catch (Exception e) { Error(e); }
  }
  readonly Dictionary<Button,ContextMenu> activeMenus=new Dictionary<Button,ContextMenu>();
  ContextMenu CreateMenu() {
   var menu = new ContextMenu();
   menu.Resources.MergedDictionaries.Add(root.Resources);
   menu.Style = (Style)root.Resources[typeof(ContextMenu)];
   menu.Opened += delegate {HoldDesktop(true);if(UiMotion.Allowed(menu))UiMotion.Enter(menu,0,-3,.97,120); var button=menu.PlacementTarget as Button;if(button!=null){activeMenus[button]=menu;SetButtonActive(button,true);} };
   menu.Closed += delegate {HoldDesktop(false);var button=menu.PlacementTarget as Button;ContextMenu current;if(button!=null&&activeMenus.TryGetValue(button,out current)&&current==menu){activeMenus.Remove(button);SetButtonActive(button,false);} };
   return menu;
  }
  void SetButtonActive(Button button,bool active) {
   if(active) {button.SetResourceReference(Button.BackgroundProperty,"Selection");button.SetResourceReference(Button.ForegroundProperty,"Text");}
   else {button.ClearValue(Button.BackgroundProperty);button.ClearValue(Button.ForegroundProperty);}
   UiMotion.ResetHover(button);
  }
  ContextMenu BuildChatMenu(){return BuildSidebarChatMenu(chat);}
  void DeleteChat(Chat target){if(!Confirm(L.T("Delete chat"),L.T("Delete “")+target.Name+L.T("” and its messages on this PC? You can undo the last deletion."),L.T("Delete")))return;if(editing!=null&&!CommitEdit())return;if(!SafeSaveDraft())return;RememberDelete();store.Data.Chats.Remove(target);store.Data.Network.Outbox.RemoveAll(p=>p.ChatId==target.Id);if(target.IsPerson){foreach(var peer in store.Data.Network.Peers.Where(p=>target.Members.Contains(p.Id)))peer.Hidden=true;}if(store.Data.Chats.Count==0)store.Data.Chats.Add(new Chat());store.Data.Selected=chat==target?store.Data.Chats[0].Id:chat.Id;Save();ReloadChats(store.Data.Selected);}
  string Ask(string heading, string caption, string initial) {
   var w=CreateDialog(heading,390,235);
   var panel=new StackPanel {Margin=new Thickness(23,12,23,23)};w.Body=panel;
   panel.Children.Add(new TextBlock {Text=caption,Margin=new Thickness(0,0,0,12)});
   var box=new TextBox {Text=initial,Padding=new Thickness(9),MaxLength=70};panel.Children.Add(box);
   var actions=new StackPanel {Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,20,0,0)};panel.Children.Add(actions);
   var cancel=DialogButton(L.T("Cancel"));cancel.IsCancel=true;cancel.Click+=delegate{w.Close();};actions.Children.Add(cancel);
   var save=DialogButton(L.T("Save"),true);save.IsDefault=true;save.IsEnabled=!string.IsNullOrWhiteSpace(initial);actions.Children.Add(save);
   box.TextChanged+=delegate{save.IsEnabled=!string.IsNullOrWhiteSpace(box.Text);};save.Click+=delegate{if(save.IsEnabled)w.Accept(box.Text.Trim());};
   w.Loaded+=delegate{box.Focus();box.SelectAll();};return OpenDialog(w)?(string)w.Result:null;
  }
  Entry Submit() {
   if(selecting)EndSelection();
   Entry created = null;
   bool wasEditing=editing!=null;
   draftTimer.Stop();
   if (string.IsNullOrWhiteSpace(composer.Text) && pending.Count == 0) return null;
   StopTyping();
   if (editing != null) { if (!CommitEdit()) return null; StopEditing(); }
   else {
    try { if(chat.IsNetwork&&(composer.Text.Length>100000||pending.Concat(chat.DraftQuote==null?new List<string>():chat.DraftQuote.Images).Distinct().Sum(f=>new FileInfo(store.ImagePath(f)).Length)>16*1024*1024))throw new IOException(L.T("Local chats support up to 100,000 characters and 16 MB of images per message."));created = store.AddEntry(chat, composer.Text, pending); }
    catch(Exception e) { Error(e); return null; }
    loading = true; composer.Clear(); pending.Clear(); loading = false; RenderPending();
   }
   search.Clear(); Save(); Refresh(!wasEditing); composer.Focus();
   if(created!=null)AnimateMessage(created,null,true);
   return created;
  }
  bool CommitEdit() {
   if (editing == null) return true;
   if(chat.IsNetwork&&editing.SenderId!=store.Data.Profile.Id){StopEditing();return false;}
   if (string.IsNullOrWhiteSpace(composer.Text) && pending.Count == 0) { Notice(L.T("Empty note"),L.T("Add something or cancel editing.")); return false; }
   editing.Text = composer.Text.Trim(); editing.Images = new List<string>(pending);
   if (!Save()) return false; StopEditing(); return true;
  }
  void StopEditing() {
   editing = null; loading = true; composer.Text = chat.Draft ?? ""; pending = new List<string>(chat.DraftImages); loading = false;
   UpdateEditMode(); RenderPending(); composer.Focus();
  }
  void UpdateEditMode() { RenderReply(); Find<Grid>("EditBanner").Visibility = editing == null ? Visibility.Collapsed : Visibility.Visible; Find<System.Windows.Shapes.Path>("SendIcon").Data=Geometry.Parse(editing==null?"M12,21 V3 M5,10 L12,3 L19,10":"M3,12 L9,18 L21,5"); }
  void EntryAction(object sender, RoutedEventArgs ev) {
   var b = ev.OriginalSource as ButtonBase; if (b == null || b.Tag == null) return;
   string action = b.Tag as string;
   if (action == "image") { ViewImage((string)((Button)b).CommandParameter); return; }
   if(action=="gallery"){ViewGallery((System.Collections.Generic.IList<string>)((Button)b).CommandParameter);return;}
   var n = b.DataContext as Entry; if (n == null) return;
   if(action=="more"){ShowEntryMenu(b,n);return;}
   ActOnEntry(action,n);
  }
  void ActOnEntry(string action, Entry n) {
   quickSend.Clear();
   if(action=="side"&&chat.IsNetwork)return;
   if(action=="edit"&&chat.IsNetwork&&n.SenderId!=store.Data.Profile.Id)return;
   if(action=="retry"){foreach(var item in store.Data.Network.Outbox.Where(q=>q.EntryId==n.Id))item.RetryAfter=DateTime.MinValue;NetworkTick();ShowShareStatus(L.T("Retrying delivery"));return;}
   if(action=="quote"){QuoteEntry(n);return;}
   if(action=="codex"||action=="claude"){ShareEntries(new List<Entry>{n},action);return;}
   if(action=="share"){ShareEntries(new List<Entry>{n});return;}
   if(action=="share-many"){StartSelection(n);return;}
   if(action=="goquote"){if(n.Quote!=null)GoToEntry(n.Quote.EntryId);return;}
   if(action=="keep"){n.SavedInChat=!n.SavedInChat;Save();Refresh(false);ShowShareStatus(n.SavedInChat?L.T("Message kept in chat"):L.T("Protection removed"));return;}
   if(action=="pin"){if(chat.IsNetwork)SetSharedPin(n,!n.Pinned);else n.Pinned=!n.Pinned;Save();Refresh(false);AnimateMessage(n,null,false,true);return;}
   if(action=="select-start"){StartSelection(n);return;}
   if(action=="select"){n.IsSelected=!n.IsSelected;UpdateSelection();return;}
   if (action == "edit") {
    if (editing != null && !CommitEdit()) return;
    if (!SafeSaveDraft()) return; editing = n; loading = true; composer.Text = n.Text; pending = new List<string>(n.Images); loading = false;
    UpdateEditMode(); RenderPending(); composer.Focus(); composer.CaretIndex = composer.Text.Length;
   } else if (action == "toggle") { n.Done = !n.Done; Save(); Refresh(false);AnimateMessage(n,null,false,true); }
   else if (action == "side") {var before=MessagePosition(n); n.IsLeft = !n.IsLeft; Save(); Refresh(false);AnimateMessage(n,before); }
   else if (action == "delete") { DeleteEntries(new List<Entry>{n}); }
   else if (action == "copy") { try { if (n.Text.Length > 0) Clipboard.SetText(n.Text); else if (n.Images.Count > 0) Clipboard.SetImage(Thumbnail.Load(store.ImagePath(n.Images[0]),1600));ShowShareStatus("Copiato"); } catch(Exception e) { Error(e); } }
  }
  void RememberDelete() { undoSnapshot = store.Snapshot();ScheduleUndoFeedback(); undoButton.Visibility = Visibility.Visible;if(MotionActive)UiMotion.Enter(undoButton,0,5,.98,140); }
  void UndoDelete() {
   if (undoSnapshot == null) return;
   if (editing != null && !CommitEdit()) return;
   // Merge missing notes/chats from the deletion snapshot so subsequent additions and edits survive.
   var serializer = new System.Web.Script.Serialization.JavaScriptSerializer { MaxJsonLength = 64000000 };
   var previous = serializer.Deserialize<Document>(undoSnapshot);
   foreach (var oldChat in previous.Chats) {
    var current = store.Data.Chats.FirstOrDefault(c => c.Id == oldChat.Id);
    if (current == null) store.Data.Chats.Add(oldChat);
    else for (int i = 0; i < oldChat.Entries.Count; i++) {
     var n = oldChat.Entries[i]; if (!current.Entries.Any(x => x.Id == n.Id)) current.Entries.Insert(Math.Min(i,current.Entries.Count), n);
    }
   }
   foreach(var restored in store.Data.Chats.Where(c=>c.IsNetwork))foreach(var note in restored.Entries.Where(n=>n.SenderId==store.Data.Profile.Id&&n.Recipients!=null))foreach(var peer in note.Recipients.Where(p=>note.DeliveredTo==null||!note.DeliveredTo.Contains(p)))if(!store.Data.Network.Outbox.Any(q=>q.Kind=="message"&&q.EntryId==note.Id&&q.PeerId==peer))store.Data.Network.Outbox.Add(new OutgoingEvent{Kind="message",ChatId=restored.Id,EntryId=note.Id,PeerId=peer});
   SafeSaveDraft(); Save(); undoSnapshot = null; undoButton.Visibility = Visibility.Collapsed; ReloadChats(chat.Id);
  }
  void ComposerKey(object sender, KeyEventArgs e) {
   if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.None) {
    e.Handled=true; if (e.IsRepeat) return;
    if (editing==null && composer.Text.Length==0 && pending.Count==0) {
     string id=quickSend.Take(chat.Id,inputClock.ElapsedMilliseconds);
     var previous=chat.Entries.LastOrDefault();
     if (!chat.IsNetwork && id!=null && previous!=null && previous.Id==id) {var before=MessagePosition(previous); previous.IsLeft=true; Save(); Refresh(true);AnimateMessage(previous,before); }
    } else {
     quickSend.Clear(); var n=Submit(); if (n!=null&&!chat.IsNetwork) quickSend.Arm(chat.Id,n.Id,inputClock.ElapsedMilliseconds);
    }
    return;
   }
   quickSend.Clear();
   if((e.Key==Key.V&&(Keyboard.Modifiers&ModifierKeys.Control)!=0)||(e.Key==Key.Insert&&(Keyboard.Modifiers&ModifierKeys.Shift)!=0)){try{if(TryPasteMedia(Clipboard.GetDataObject()))e.Handled=true;}catch(Exception error){ShowShareStatus(L.T("Could not paste the image: ")+error.Message);e.Handled=true;}}
  }
  bool TryPasteMedia(IDataObject data){if(data==null)return false;var image=ClipboardMedia.Read(data);if(image!=null){string name=Guid.NewGuid().ToString("N")+".png";var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(image));using(var file=File.Create(store.ImagePath(name)))encoder.Save(file);pending.Add(name);RenderPending();SafeSaveDraft();ShowShareStatus(L.T("Image attached"));return true;}if(data.GetDataPresent(DataFormats.FileDrop)){AddFiles((string[])data.GetData(DataFormats.FileDrop));return true;}return false;}
  void PasteMedia(object sender,DataObjectPastingEventArgs e){try{if(TryPasteMedia(e.DataObject))e.CancelCommand();}catch(Exception error){ShowShareStatus(L.T("Could not paste the image: ")+error.Message);e.CancelCommand();}}

  void WindowKey(object sender, KeyEventArgs e) {
   if (e.Key == Key.Escape) { if(selecting) EndSelection(); else if (editing != null) StopEditing(); else if (search.Visibility == Visibility.Visible) SetSearchVisible(false); else HideWindow(); e.Handled = true; }
   if ((Keyboard.Modifiers & ModifierKeys.Control) != 0) {
    if (e.Key == Key.N) { NewChat(); e.Handled = true; }
    if (e.Key == Key.F) { SetSearchVisible(true); search.SelectAll(); e.Handled = true; }
    if (e.Key == Key.B) { ToggleSidebar(); e.Handled = true; }
   }
  }
  void ToggleSidebar() {if(desktopMode){OpenDesktopMenu(BuildDesktopChats());return;} if(chatLocked)return;AnimateSidebarToggle(); }
  void SetSearchVisible(bool visible) {search.Visibility=visible?Visibility.Visible:Visibility.Collapsed;SetButtonActive(Find<Button>("ToggleSearch"),visible);if(visible)search.Focus();else{search.Clear();composer.Focus();}}
  void ToggleSearch() {SetSearchVisible(search.Visibility!=Visibility.Visible);}
  void Attach() {
   var d=BuildImagePicker(imageFolder??Environment.GetFolderPath(Environment.SpecialFolder.MyPictures));
   if(OpenDialog(d))AddFiles((string[])d.Result);
  }
  void AddFiles(IEnumerable<string> paths) {
   foreach (var path in paths) {
    try {
     if (!File.Exists(path)) continue;
     if (new FileInfo(path).Length > 25L * 1024 * 1024) throw new IOException(L.T("Image exceeds 25 MB: ") + Path.GetFileName(path));
     string ext = Path.GetExtension(path).ToLowerInvariant();
     if (!new[] { ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".tif", ".tiff" }.Contains(ext)) throw new IOException(L.T("Unsupported format: ") + Path.GetFileName(path));
     Thumbnail.Load(Path.GetFullPath(path), 100);
     string name = Guid.NewGuid().ToString("N") + ext; File.Copy(path, store.ImagePath(name)); pending.Add(name);
    } catch(Exception e) { Error(e); }
   }
   RenderPending(); SafeSaveDraft(); composer.Focus();
  }
  void RenderPending() {
   UpdateSendState();
   pendingPanel.Children.Clear();
   foreach (string item in pending.ToList()) {
    var panel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0,0,8,4) };
    try { panel.Children.Add(new Image { Source = Thumbnail.Load(store.ImagePath(item),100), Width = 48, Height = 38, Stretch = Stretch.UniformToFill }); } catch { panel.Children.Add(new TextBlock { Text = L.T("Missing image") }); }
    var remove = new Button { Content = "×", ToolTip = L.T("Remove attachment"), Padding = new Thickness(7,0,7,0), BorderThickness = new Thickness(0) };
    string name = item; remove.Click += delegate { pending.Remove(name); RenderPending(); SafeSaveDraft(); }; panel.Children.Add(remove); pendingPanel.Children.Add(panel);
   }
  }
  void UpdateSendState(){if(send==null||composer==null)return;bool enabled=!string.IsNullOrWhiteSpace(composer.Text)||pending.Count>0;if(send.IsEnabled==enabled&&Math.Abs(send.Opacity-(enabled?1:.35))<.01)return;send.IsEnabled=enabled;if(MotionActive)UiMotion.Animate(send,UIElement.OpacityProperty,send.Opacity,enabled?1:.35,110);else send.Opacity=enabled?1:.35;}
  void ViewImage(string name) {
   try {
    var w=CreateDialog(L.T("Image"),800,610,true);
    w.Body=new Image {Source=Thumbnail.Load(store.ImagePath(name),1600),Stretch=Stretch.Uniform,Margin=new Thickness(16)};
    OpenDialog(w);
   } catch(Exception e) { Error(e); }
  }
  void ShowSettings() {
   var w=CreateDialog(L.T("Shortcuts and data"),470,435);
   var panel=new StackPanel {Margin=new Thickness(24,10,24,24)};w.Body=panel;
   panel.Children.Add(new TextBlock { Text = L.T("Show / hide: double-tap right Ctrl\nAlternative: Ctrl + Alt + Space\nEnter: right · double Enter: left\nShift+Enter: new line · Ctrl+B: sidebar\nCtrl+N: new chat · Ctrl+F: search\nCtrl+V: paste text or images\nEsc / ×: hide in the notification area"), FontSize = 13, LineHeight = 22 });
   var data = new Button { Content = L.T("Open data folder"), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0,20,0,10), Padding = new Thickness(10,7,10,7) };
   data.Click += delegate { Process.Start("explorer.exe", "\"" + store.Root + "\""); }; panel.Children.Add(data);
   var locations=new Button {Content=L.T("Folders and data…"),HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,0,0,12)};locations.Click+=delegate{ShowLocations();};panel.Children.Add(locations);
   panel.Children.Add(new TextBlock { Text = L.T("Everything stays local. Back up the entire data folder.\nTo quit: right-click the Nota tray icon → Quit."), FontSize = 11, Foreground = Brushes.Gray });
   OpenDialog(w);
  }
  void Error(Exception e) { Notice(L.T("Operation failed"), e.Message); }
  void InitNative() {
   handle = new WindowInteropHelper(this).Handle; source = HwndSource.FromHwnd(handle); source.AddHook(WndProc);
   int dark = IsLightMode()?0:1; try { DwmSetWindowAttribute(handle,20,ref dark,4); } catch { }
   bool altHotkey = RegisterHotKey(handle,1,0x4000 | 0x2 | 0x1,0x20);
   InitializeNetworkRecovery();ApplyNearbyPreference();
   hook = new KeyboardHook(() => Dispatcher.BeginInvoke(new Action(Toggle)));
   tray = new Forms.NotifyIcon { Text = L.T("Nota · double-tap right Ctrl"), Icon = customLogoIcon, Visible = true };
   tray.MouseUp+=delegate(object sender,Forms.MouseEventArgs e){if(e.Button==Forms.MouseButtons.Right)Dispatcher.BeginInvoke(new Action(ShowTrayMenu));};
   tray.DoubleClick += delegate { ShowWindow(); };
   if (!hook.Active) Dispatcher.BeginInvoke(new Action(()=>Notice(L.T("Shortcut unavailable"),L.T("Use the tray icon or Ctrl+Alt+Space."))),DispatcherPriority.Loaded);
   else if (!altHotkey) tray.Text = L.T("Nota · double-tap right Ctrl (alternative unavailable)");
  }
  IntPtr WndProc(IntPtr hwnd,int msg,IntPtr w,IntPtr l,ref bool handled) {
   if(chatLocked&&msg==0x112&&(w.ToInt64()&0xfff0)==0xf020){handled=true;return IntPtr.Zero;}
   if (msg == 0x312 && w.ToInt32() == 1) { Toggle(); handled = true; }
   if (Program.ShowMessage!=0 && msg == Program.ShowMessage) { ShowWindow(); handled = true; }
   return IntPtr.Zero;
  }
  public void ShowWindow() {if(desktopMode){FocusDesktop(true);return;} var dialog=OwnedWindows.Cast<Window>().FirstOrDefault(w=>w.IsVisible);if(dialog!=null){WindowSupport.Foreground(dialog);return;} if(WindowState==WindowState.Minimized)WindowState=restoreState; bool entering=!IsVisible;Show();if(entering||root.Opacity<1)AnimateWindowEntry(); WindowSupport.Foreground(this); composer.Focus(); }
  void HideWindow() {if(desktopMode){RestDesktop();return;} if(chatLocked)return;draftTimer.Stop(); if (editing != null) { if (!CommitEdit()) return; StopEditing(); } if (!SafeSaveDraft()) return;StopTyping();AnimateWindowExit(); }
  void Toggle() {if(desktopMode){FocusDesktop(true);return;} if (!chatLocked&&IsVisible && IsActive && WindowState!=WindowState.Minimized) HideWindow(); else ShowWindow(); }
  void Quit() {
   draftTimer.Stop(); if (editing != null && !CommitEdit()) return; if (!SafeSaveDraft()) return;
   RememberConversation();if(!Save())return;FinishQuit();
  }
  void FinishQuit(bool updating=false) {
   if(!updating)CancelUpdateRestart();
   quitting = true;StopNetworkRecovery();if(shareCancellation!=null)shareCancellation.Cancel();updateCancellation.Cancel();if(updateRestartTimer!=null)updateRestartTimer.Stop();if(retentionTimer!=null)retentionTimer.Stop();store.ClearCache();StopNearby();if(desktopFadeTimer!=null)desktopFadeTimer.Stop();ReleaseShareManager(); Microsoft.Win32.SystemEvents.UserPreferenceChanged -= SystemThemeChanged; if (hook != null) hook.Dispose(); UnregisterHotKey(handle,1); if (tray != null) tray.Dispose(); brandOnDarkIcon.Dispose(); brandOnLightIcon.Dispose();if(customLogoIcon!=null)customLogoIcon.Dispose(); Application.Current.Shutdown();
  }
  [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,uint modifiers,uint key);
  [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
  [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h,int attr,ref int value,int size);
 }
 public sealed class KeyboardHook : IDisposable {
  delegate IntPtr HookProc(int n,IntPtr w,IntPtr l);
  readonly HookProc callback;
  readonly Action toggle;
  readonly TapDetector detector = new TapDetector();
  readonly Stopwatch clock = Stopwatch.StartNew();
  readonly Thread thread;
  readonly ManualResetEvent ready=new ManualResetEvent(false);
  Forms.Control dispatcher;
  IntPtr hook;
  public bool Active { get { return hook != IntPtr.Zero; } }
  public KeyboardHook(Action action) {
   toggle=action;callback=Callback;
   thread=new Thread(delegate() {
    using(dispatcher=new Forms.Control()) {
     var hwnd=dispatcher.Handle;
     hook=SetWindowsHookEx(13,callback,GetModuleHandle(null),0);ready.Set();
     if(hook!=IntPtr.Zero)Forms.Application.Run();
     if(hook!=IntPtr.Zero){UnhookWindowsHookEx(hook);hook=IntPtr.Zero;}
    }
   }) {IsBackground=true,Name="Nota shortcut"};
   thread.SetApartmentState(ApartmentState.STA);thread.Start();ready.WaitOne();ready.Dispose();
  }
  IntPtr Callback(int n,IntPtr w,IntPtr l) {
   if (n >= 0) {
    if ((Marshal.ReadInt32(l,8) & 0x10) != 0) return CallNextHookEx(hook,n,w,l);
    int msg = w.ToInt32(); bool down = msg == 0x100 || msg == 0x104;
    if (down || msg == 0x101 || msg == 0x105) {
     int vk = Marshal.ReadInt32(l);
     bool mod = Held(0xA2) || Held(0x10) || Held(0x12) || Held(0x5B) || Held(0x5C);
     if (detector.Key(vk,down,clock.ElapsedMilliseconds,mod)) toggle();
    }
   }
   return CallNextHookEx(hook,n,w,l);
  }
  static bool Held(int vk) { return (GetAsyncKeyState(vk) & 0x8000) != 0; }
  public void Dispose() { if(thread.IsAlive && dispatcher!=null) {try{dispatcher.BeginInvoke(new Action(Forms.Application.ExitThread));}catch(InvalidOperationException){}thread.Join(1000);} }
  [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int id,HookProc cb,IntPtr mod,uint thread);
  [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
  [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h,int n,IntPtr w,IntPtr l);
  [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
  [DllImport("kernel32.dll",CharSet=CharSet.Auto)] static extern IntPtr GetModuleHandle(string name);
 }
 public static class Program {
  public static int ShowMessage;
  static Mutex instance;
  [STAThread] public static void Main(string[] args) {
   try {
    if(UpdateInstaller.Handle(args))return;
    if(Installation.Handle(args))return;
    int wait=Array.IndexOf(args,"--wait-for");int previous;
    if(wait>=0&&wait+1<args.Length&&int.TryParse(args[wait+1],out previous)) {
     try {using(var process=Process.GetProcessById(previous))if(!process.WaitForExit(10000))throw new IOException(L.T("The previous Nota instance is still running."));}catch(ArgumentException){}
    }
    string root = AppLocationSettings.DataPath(AppDomain.CurrentDomain.BaseDirectory);
    int suiteAt=Array.IndexOf(args,"--wesuite"); string suiteRoot=suiteAt>=0&&suiteAt+1<args.Length?args[suiteAt+1]:SuiteLocation.Root;
    if(!args.Contains("--data"))root=SuiteLocation.Prepare(root,suiteRoot,AppDomain.CurrentDomain.BaseDirectory);
    int at = Array.IndexOf(args,"--data"); if (at >= 0 && at + 1 < args.Length) root = Path.GetFullPath(args[at+1]);
    string hash; using(var sha = System.Security.Cryptography.SHA256.Create()) hash = BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(LocationTransfer.Full(root).ToUpperInvariant()))).Replace("-","").Substring(0,24);
    ShowMessage=RegisterWindowMessage("Nota.Show.2026."+hash);
    bool created; instance = new Mutex(false,"Local\\Nota-" + hash);
    try{created=instance.WaitOne(0,false);}catch(AbandonedMutexException){created=true;}
    if (!created) { AllowSetForegroundWindow(-1);PostMessage(new IntPtr(0xffff),ShowMessage,IntPtr.Zero,IntPtr.Zero);instance.Dispose();return; }
    RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
    var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
    var store = new Store(root); store.EnableSuite(suiteRoot); var window = new MainWindow(store); app.MainWindow = window;
    app.SessionEnding += delegate { store.Save(); };
    app.Exit += delegate { instance.ReleaseMutex(); instance.Dispose(); };
    int resume=Array.IndexOf(args,"--resume-mode");bool desktopResume=resume>=0&&resume+1<args.Length&&(args[resume+1]=="bar"||args[resume+1]=="orb");
    if(Array.IndexOf(args,"--background")>=0||desktopResume)new WindowInteropHelper(window).EnsureHandle();else window.Show();
    window.RestoreUpdateMode(args);
    window.Dispatcher.BeginInvoke(new Action(()=>window.StartUpdates(args)),DispatcherPriority.ApplicationIdle);
    app.Run();
   } catch(Exception e) {
    try { File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"errore-avvio.txt"),e.ToString()); } catch { }
    if(args.Contains("--install-silent")||args.Contains("--after-update")){Environment.ExitCode=1;return;}
    StartupNotice.Show(L.T("Nota could not start.\n") + e.Message);
   }
  }
  [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int RegisterWindowMessage(string s);
  [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h,int m,IntPtr w,IntPtr l);
  [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid);
 }
}
