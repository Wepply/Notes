using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Nota {
 public partial class MainWindow {
  void ApplyPreset(string id){var theme=ThemePreset.All().First(t=>t.Id==id);store.Data.Appearance.Dark=theme.Dark;store.Data.Appearance.Light=theme.Light;store.Data.Appearance.ThemeId=id;ApplyAppearance();}
  NotaDialog BuildAppearanceWindow() {
   quickSend.Clear();var json=new System.Web.Script.Serialization.JavaScriptSerializer();string original=json.Serialize(store.Data.Appearance);bool saved=false,advanced=false;
   var w=CreateDialog("Aspetto",480,640,true);w.MinWidth=440;w.MinHeight=500;
   var frame=new Grid{Margin=new Thickness(24,8,24,22)};frame.RowDefinitions.Add(new RowDefinition());frame.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});w.Body=frame;
   var scroll=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};frame.Children.Add(scroll);var body=new StackPanel();scroll.Content=body;
   var footer=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,18,0,0)};Grid.SetRow(footer,1);frame.Children.Add(footer);
   var cancel=DialogButton("Annulla");cancel.IsCancel=true;cancel.Click+=delegate{w.Close();};footer.Children.Add(cancel);
   var save=DialogButton("Salva",true);save.Tag="appearance-save";footer.Children.Add(save);
   var validation=new TextBlock{FontSize=11,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,0)};validation.SetResourceReference(TextBlock.ForegroundProperty,"Muted");
   var saveStyle=new Style(typeof(Button),(Style)root.Resources[typeof(Button)]);saveStyle.Setters.Add(new Setter(Button.IsEnabledProperty,false));saveStyle.Setters.Add(new Setter(Button.OpacityProperty,0.35));var valid=new DataTrigger{Binding=new System.Windows.Data.Binding("Text"){Source=validation},Value=""};valid.Setters.Add(new Setter(Button.IsEnabledProperty,true));valid.Setters.Add(new Setter(Button.OpacityProperty,1.0));saveStyle.Triggers.Add(valid);save.Style=saveStyle;
   Action rebuild=null;
   rebuild=delegate {
    body.Children.Clear();validation.Text="";validation.Tag=new HashSet<TextBox>();w.FontFamily=FontFamily;
    body.Children.Add(new TextBlock{Text="Come vuoi che si presenti Nota?",FontSize=17,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,2,0,16)});
    var segment=new Border{CornerRadius=new CornerRadius(10),Padding=new Thickness(3),Margin=new Thickness(0,0,0,20)};segment.SetResourceReference(Border.BackgroundProperty,"Surface");var modes=new UniformGrid{Columns=3};segment.Child=modes;body.Children.Add(segment);
    foreach(var choice in new[]{new[]{"Sistema","System"},new[]{"Chiaro","Light"},new[]{"Scuro","Dark"}}){string mode=choice[1];var button=new Button{Content=choice[0],Tag="mode:"+mode,Padding=new Thickness(8,8,8,8),FontSize=12};if(store.Data.Appearance.Mode==mode){button.SetResourceReference(Button.BackgroundProperty,"AppBg");button.SetResourceReference(Button.ForegroundProperty,"Text");}button.Click+=delegate{store.Data.Appearance.Mode=mode;ApplyAppearance();rebuild();};modes.Children.Add(button);}
    var themeStatus=new TextBlock{FontSize=11,Margin=new Thickness(0,0,0,10)};themeStatus.SetResourceReference(TextBlock.ForegroundProperty,"Muted");body.Children.Add(themeStatus);
    var tiles=new UniformGrid{Columns=2,Margin=new Thickness(-4,0,-4,12)};body.Children.Add(tiles);var buttons=new List<Button>();
    Action indicators=delegate{themeStatus.Text=store.Data.Appearance.ThemeId=="custom"?"Tema personalizzato":"Scegli un tema";foreach(var tile in buttons){bool active=(string)tile.Tag=="theme:"+store.Data.Appearance.ThemeId;tile.BorderThickness=new Thickness(active?2:1);tile.SetResourceReference(Button.BorderBrushProperty,active?"Accent":"Line");}};
    foreach(var theme in ThemePreset.All()){string id=theme.Id;var tile=new Button{Tag="theme:"+id,Margin=new Thickness(4),Padding=new Thickness(8),HorizontalContentAlignment=HorizontalAlignment.Stretch,ToolTip=theme.Name};System.Windows.Automation.AutomationProperties.SetName(tile,theme.Name);
     var stack=new StackPanel();stack.Children.Add(new Image{Source=ThemeThumbnail(IsLightMode()?theme.Light:theme.Dark),Height=72,Stretch=Stretch.Fill});stack.Children.Add(new TextBlock{Text=theme.Name,FontSize=12,FontWeight=FontWeights.SemiBold,Margin=new Thickness(2,9,0,2)});tile.Content=stack;tile.Click+=delegate{ApplyPreset(id);rebuild();};buttons.Add(tile);tiles.Children.Add(tile);
    }indicators();
    var toggle=new Button{Content=advanced?"⌄  Personalizzazione avanzata":"›  Personalizzazione avanzata",Tag="appearance-advanced",HorizontalAlignment=HorizontalAlignment.Left,Padding=new Thickness(0,9,12,9),FontSize=12};toggle.Click+=delegate{advanced=!advanced;rebuild();};body.Children.Add(toggle);
    if(advanced){
     var reduce=new CheckBox{Content="Riduci animazioni",IsChecked=store.Data.Appearance.ReduceMotion,Margin=new Thickness(0,8,0,12)};System.Windows.Automation.AutomationProperties.SetName(reduce,"Riduci animazioni");reduce.Checked+=delegate{store.Data.Appearance.ReduceMotion=true;ApplyAppearance();};reduce.Unchecked+=delegate{store.Data.Appearance.ReduceMotion=false;ApplyAppearance();};body.Children.Add(reduce);
     var custom=new StackPanel{Tag="advanced-colors",Margin=new Thickness(0,4,0,0)};body.Children.Add(custom);var palette=ActivePalette();
     custom.Children.Add(new TextBlock{Text=IsLightMode()?"Colori del tema chiaro":"Colori del tema scuro",FontSize=11,Margin=new Thickness(0,0,0,3)});
     Action markCustom=delegate{store.Data.Appearance.ThemeId="custom";indicators();};
     foreach(var group in new[]{
      new[]{"Chat","Background|Sfondo|AppBg","Foreground|Testo principale|Text","Muted|Testo secondario|Muted","Border|Linee e separazioni|Line"},
      new[]{"Messaggi","Right|Bubble a destra|RightBubble","RightText|Testo a destra|RightText","Left|Bubble a sinistra|LeftBubble","LeftText|Testo a sinistra|LeftText","Quote|Sfondo citazioni|QuoteTint"},
      new[]{"Barra laterale","Sidebar|Sfondo|SidebarBg","SidebarText|Nomi delle chat|SidebarText","SidebarPreview|Anteprime|SidebarPreview","SidebarSelection|Chat selezionata|SidebarSelection","SidebarHover|Passaggio sulle chat|SidebarHover","Avatar|Cerchi delle iniziali|AvatarBg","AvatarText|Iniziali|AvatarText"},
      new[]{"Barra superiore","Header|Sfondo|ChromeBg","HeaderText|Nome della chat|HeaderText"},
      new[]{"Scrittura","Composer|Sfondo input|ComposerBg","ComposerText|Testo input|ComposerText","Placeholder|Segnaposto|Placeholder","ComposerBorder|Bordo input|ComposerLine","ComposerFocus|Bordo input attivo|ComposerFocus","Send|Pulsante Invio|SendBg","SendText|Freccia Invio|SendText"},
      new[]{"Controlli","Accent|Accento|Accent","Hover|Passaggio sui controlli|Hover","Selection|Selezione del testo|Selection","Surface|Pannelli e menu|Surface","ScrollThumb|Scrollbar|ScrollGrip"}}){
      custom.Children.Add(new TextBlock{Text=group[0],FontSize=12,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,20,0,2)});
      foreach(var spec in group.Skip(1)){var parts=spec.Split('|');var property=typeof(Palette).GetProperty(parts[0]);var color=((SolidColorBrush)root.Resources[parts[2]]).Color;string initial=(string)property.GetValue(palette,null)??("#"+color.R.ToString("X2")+color.G.ToString("X2")+color.B.ToString("X2"));if(property.Name!="Quote"&&property.GetValue(palette,null)==null)property.SetValue(palette,initial,null);AddColorRow(custom,w,parts[1],initial,v=>{property.SetValue(palette,v,null);markCustom();},validation);}
     }
     custom.Children.Add(new TextBlock{Text="Logo",FontSize=13,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,22,0,8)});
     var logoModes=new WrapPanel();custom.Children.Add(logoModes);
     foreach(var option in new[]{new[]{"Originale","Original"},new[]{"Accento","Accent"},new[]{"Personalizzato","Custom"}}){string value=option[1];var button=new Button{Content=option[0],Padding=new Thickness(10,7,10,7),Margin=new Thickness(0,0,5,0)};if(store.Data.Appearance.LogoMode==value)button.SetResourceReference(Button.BackgroundProperty,"Selection");button.Click+=delegate{store.Data.Appearance.LogoMode=value;ApplyAppearance();rebuild();};logoModes.Children.Add(button);}
     if(store.Data.Appearance.LogoMode=="Custom"){AddColorRow(custom,w,"Colore 1",store.Data.Appearance.LogoColor,v=>store.Data.Appearance.LogoColor=v,validation);AddColorRow(custom,w,"Colore 2",store.Data.Appearance.LogoSecondaryColor,v=>store.Data.Appearance.LogoSecondaryColor=v,validation);}
     var logoBg=new Button{Content=store.Data.Appearance.LogoBackground?"Logo con sfondo  ⌄":"Logo trasparente  ⌄",HorizontalAlignment=HorizontalAlignment.Left,Padding=new Thickness(0,10,10,8)};logoBg.Click+=delegate{store.Data.Appearance.LogoBackground=!store.Data.Appearance.LogoBackground;ApplyAppearance();rebuild();};custom.Children.Add(logoBg);
     var fonts=new Button{Content="Carattere · "+store.Data.Appearance.Font+"  ⌄",HorizontalAlignment=HorizontalAlignment.Left,Padding=new Thickness(0,10,10,8)};fonts.Click+=delegate{var menu=CreateMenu();var installed=Fonts.SystemFontFamilies.Select(f=>f.Source).ToList();foreach(string name in new[]{"Segoe UI","Segoe UI Variable","Aptos","Inter","Calibri","Verdana","Consolas"}.Where(installed.Contains)){string font=name;var item=new MenuItem{Header=font};item.Click+=delegate{store.Data.Appearance.Font=font;ApplyAppearance();rebuild();};menu.Items.Add(item);}menu.PlacementTarget=fonts;menu.IsOpen=true;};custom.Children.Add(fonts);
    }
    body.Children.Add(validation);var folders=new Button{Content="Cartelle e dati  →",HorizontalAlignment=HorizontalAlignment.Left,FontSize=11,Padding=new Thickness(0,10,10,4),Margin=new Thickness(0,8,0,0)};folders.Click+=delegate{w.Close();ShowLocations();};body.Children.Add(folders);
   };
   save.Click+=delegate{if(validation.Text.Length>0)return;if(Save()){saved=true;w.Close();}};w.Closed+=delegate{if(!saved){store.Data.Appearance=json.Deserialize<Appearance>(original);ApplyAppearance();}};rebuild();return w;
  }
  static DrawingImage ThemeThumbnail(Palette p){var group=new DrawingGroup();using(var dc=group.Open()){Func<string,Brush> brush=h=>new SolidColorBrush(ParseColor(h));dc.DrawRoundedRectangle(brush(p.Background),null,new Rect(0,0,176,76),7,7);dc.DrawRoundedRectangle(brush(p.Sidebar),null,new Rect(0,0,43,76),7,7);dc.DrawRectangle(brush(p.Sidebar),null,new Rect(35,0,8,76));dc.DrawRoundedRectangle(brush(p.Surface),null,new Rect(5,14,33,15),3,3);dc.DrawEllipse(brush(p.Accent),null,new Point(12,21),3,3);dc.DrawRoundedRectangle(brush(p.Left),null,new Rect(51,21,65,13),6,6);dc.DrawRoundedRectangle(brush(p.Right),null,new Rect(91,39,75,13),6,6);dc.DrawRoundedRectangle(null,new Pen(brush(p.Left),0.7),new Rect(51,61,115,10),5,5);}group.Freeze();return new DrawingImage(group);}
 }
}
