using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
internal static class LocalClientSettingRules {
 internal static bool Sensitive(string section,string key,string description){
  // Exclude credential/identity/path values before reading them, even when a
  // plugin declares such values as numeric or boolean.
  string label=(section??"")+" "+(key??"")+" "+(description??"");
  label=Regex.Replace(label,@"([a-z0-9])([A-Z])","$1 $2").ToLowerInvariant();
  string flat=Regex.Replace(label,@"[^a-z0-9]","");
  return new[]{"password","passphrase","credential","secret","apikey","authtoken","privatekey","sessiontoken","accesstoken","refreshtoken","authorization","cookie","bearertoken","steamid","userid","emailaddress","filepath","folderpath","downloadurl","webhook","connectionstring"}.Any(x=>flat.Contains(x))
   || Regex.IsMatch(label,@"\b(token|auth|login|email|keyfile|path|directory|url|ip address|account)\b");
 }
 internal static bool Numeric(Type type){return new[]{typeof(byte),typeof(sbyte),typeof(short),typeof(ushort),typeof(int),typeof(uint),typeof(long),typeof(ulong),typeof(float),typeof(double),typeof(decimal)}.Contains(type);}
 internal static bool Supported(Type type,bool hasAcceptableList){return type!=null&&(type==typeof(bool)||type.IsEnum||Numeric(type)||type==typeof(string)&&hasAcceptableList);}
 internal static bool TryValue(Type type,string text,out object value){
  value=null;
  if(type==null||text==null||text.Length>256)return false;
  if(type==typeof(string)){value=text;return true;}
  if(type==typeof(bool)){bool b;if(!bool.TryParse(text,out b))return false;value=b;return true;}
  if(type.IsEnum){
   if(!Enum.GetNames(type).Contains(text,StringComparer.Ordinal))return false;
   value=Enum.Parse(type,text,false);return true;
  }
  if(!Numeric(type))return false;
  try{
   var candidate=Convert.ChangeType(text.Trim(),type,CultureInfo.InvariantCulture);
   if(candidate is float&&(float.IsNaN((float)candidate)||float.IsInfinity((float)candidate)))return false;
   if(candidate is double&&(double.IsNaN((double)candidate)||double.IsInfinity((double)candidate)))return false;
   value=candidate;return true;
  }catch{return false;}
 }
 internal static string Format(object value){return Convert.ToString(value,CultureInfo.InvariantCulture)??"";}
}
