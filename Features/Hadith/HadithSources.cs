using AlMithaq.Core.Logic;
namespace AlMithaq.Features.Hadith;
public sealed record HadithSource(string Key,string Title){public override string ToString()=>Title;}
public static class HadithSources
{
 public static readonly HadithSource[] All=[new("all","كل المصادر"),new("both","متفق عليه"),new("bukhari","رواه البخاري"),new("muslim","رواه مسلم"),new("abudawud","رواه أبو داود"),new("tirmidhi","رواه الترمذي"),new("nasai","رواه النسائي"),new("ibnmajah","رواه ابن ماجه"),new("ahmad","رواه أحمد"),new("malik","رواه مالك"),new("other","مصادر أخرى")];
 public static bool Matches(string attribution,string key){var text=ArabicSearch.Normalize(attribution);var both=text.Contains(ArabicSearch.Normalize("متفق عليه"),StringComparison.Ordinal) || (text.Contains(ArabicSearch.Normalize("البخاري"),StringComparison.Ordinal) && text.Contains(ArabicSearch.Normalize("مسلم"),StringComparison.Ordinal));
  return key switch{"all"=>true,"both"=>both,"bukhari"=>!both&&text.Contains(ArabicSearch.Normalize("البخاري"),StringComparison.Ordinal),"muslim"=>!both&&text.Contains(ArabicSearch.Normalize("مسلم"),StringComparison.Ordinal),"abudawud"=>text.Contains(ArabicSearch.Normalize("ابو داود"),StringComparison.Ordinal),"tirmidhi"=>text.Contains(ArabicSearch.Normalize("الترمذي"),StringComparison.Ordinal),"nasai"=>text.Contains(ArabicSearch.Normalize("النسائي"),StringComparison.Ordinal),"ibnmajah"=>text.Contains(ArabicSearch.Normalize("ابن ماجه"),StringComparison.Ordinal),"ahmad"=>text.Contains(ArabicSearch.Normalize("احمد"),StringComparison.Ordinal),"malik"=>text.Contains(ArabicSearch.Normalize("مالك"),StringComparison.Ordinal),"other"=>!All.Where(s=>s.Key is not "all" and not "other").Any(s=>Matches(attribution,s.Key)),_=>false};
 }
}
