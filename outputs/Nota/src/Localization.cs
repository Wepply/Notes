using System;using System.Collections.Generic;using System.Globalization;using System.IO;using System.Reflection;using System.Web.Script.Serialization;using System.Xml;
namespace Nota {
 public static class L {
  static string language="it";static readonly Dictionary<string,string> italian=Load();
  public static string Language{get{return language;}set{language=value=="en"?"en":"it";}}
  public static CultureInfo Culture{get{return CultureInfo.GetCultureInfo(Language=="en"?"en-GB":"it-IT");}}
  static Dictionary<string,string> Load(){using(var stream=typeof(L).Assembly.GetManifestResourceStream("Strings.it.json")){if(stream==null)return new Dictionary<string,string>();using(var reader=new StreamReader(stream))return new JavaScriptSerializer().Deserialize<Dictionary<string,string>>(reader.ReadToEnd());}}
  public static string T(string key){string translated;return Language=="it"&&italian.TryGetValue(key,out translated)?translated:key;}
  public static string F(string key,params object[] values){return string.Format(Culture,T(key),values);}
  public static string Key(string text){foreach(var pair in italian)if(pair.Value==text)return pair.Key;return text;}
  public static string Xaml(string markup){if(Language=="en")return markup;var xml=new XmlDocument{XmlResolver=null};xml.LoadXml(markup);foreach(XmlElement e in xml.SelectNodes("//*"))foreach(XmlAttribute a in e.Attributes)if((a.LocalName=="Text"||a.LocalName=="Content"||a.LocalName=="Header"||a.LocalName=="ToolTip"||a.LocalName=="AutomationProperties.Name"||(a.LocalName=="Value"&&e.LocalName=="Setter"&&(e.GetAttribute("Property")=="Text"||e.GetAttribute("Property")=="ToolTip")))&&!a.Value.StartsWith("{"))a.Value=T(a.Value);return xml.OuterXml;}
 }
}
