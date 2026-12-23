using System;
internal static class RestrictionFactionIdentity {
 internal static string Key(string mod,string tag,string name,string unit){
  // The installed Uber Engineer has no independent faction registration,
  // requires DYCOM and contributes exactly udl3502 tagged DYCOM. Only this
  // known extension joins the base faction; same display names are not IDs.
  bool dycomTag=string.Equals(tag,"DYCOM",StringComparison.OrdinalIgnoreCase);
  if(dycomTag&&(string.Equals(mod,"com.dycom.faction",StringComparison.Ordinal)||string.Equals(mod,"com.dycom.uber-engineer",StringComparison.Ordinal)&&string.Equals(unit,"udl3502",StringComparison.OrdinalIgnoreCase)))return "com.dycom.faction:DYCOM";
  return mod+":"+(string.IsNullOrWhiteSpace(tag)?name??"Other":tag);
 }
}
