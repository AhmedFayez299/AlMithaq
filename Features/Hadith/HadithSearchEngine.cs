using System.Text.RegularExpressions;
using AlMithaq.Core.Logic;
namespace AlMithaq.Features.Hadith;

// Searches only the publisher's existing corpus; no generated hadith text.
public sealed class HadithSearchEngine
{
    private static readonly Regex Words = new(@"[\p{L}\p{Nd}]+", RegexOptions.Compiled);
    private static readonly Dictionary<string,string> Concepts = BuildConcepts();
    private static readonly HashSet<string> StopWords = new("حديث احاديث نبوي نبويه موضوع مواضيع بحث ابحث اريد حول عن في من الي علي ما هو هي هل لي لنا الذي التي ان انه او و ف ب".Split(' '));
    private readonly Dictionary<string,int> _vocabulary = new(StringComparer.Ordinal);
    private readonly Dictionary<int,Document> _documents = [];
    private readonly record struct Document(HashSet<int> Title, HashSet<int> Topics, HashSet<int> Text, HashSet<int> Notes, HashSet<int>[] TopicTitles);

    public HadithSearchEngine(HadithCorpus corpus)
    {
        var categories=corpus.Categories.ToDictionary(c=>c.Id);
        var topicWords=categories.ToDictionary(c=>c.Key,c=>Index(c.Value.Title));
        foreach(var h in corpus.Entries)
        {
            var topicIds=new HashSet<int>();
            foreach(var category in h.Categories)
            {
                var current=category;
                while(categories.TryGetValue(current,out var item) && topicIds.Add(current)) current=item.ParentId;
            }
            var titles=topicIds.Select(id=>topicWords[id]).ToArray();
            var topics=new HashSet<int>();foreach(var title in titles) topics.UnionWith(title);
            _documents[h.Id]=new(Index(h.Title),topics,Index(h.Text+" "+h.Attribution),
                Index(h.Explanation+" "+string.Join(' ',HadithRepository.TextLines(h.Hints))),titles);
        }
    }
    public HadithEntry[] Find(IEnumerable<HadithEntry> candidates,string query)
    {
        if(string.IsNullOrWhiteSpace(query))return candidates.ToArray();
        var tokens=Tokens(query).Distinct().ToArray();
        if(tokens.Length==0 || tokens.Any(t=>!_vocabulary.ContainsKey(t)))return [];
        var ids=tokens.Select(t=>_vocabulary[t]).ToArray();
        return candidates.Select(h=>(Entry:h,Score:Score(h.Id,ids))).Where(x=>x.Score>0)
            .OrderByDescending(x=>x.Score).ThenBy(x=>x.Entry.Id).Select(x=>x.Entry).ToArray();
    }
    private int Score(int id,int[] query)
    {
        if(!_documents.TryGetValue(id,out var d))return 0;
        var score=0;
        // Require every topic in the query: generic "virtue" cannot match alone.
        foreach(var word in query)
        {
            var match=0;
            if(d.Title.Contains(word))match+=90;
            if(d.Topics.Contains(word))match+=70;
            if(d.Text.Contains(word))match+=30;
            if(d.Notes.Contains(word))match+=8;
            if(match==0)return 0;
            score+=match;
        }
        // Prefer the source's precise subject, e.g. "فضل الصيام", over incidental mentions.
        if(d.TopicTitles.Any(t=>query.All(t.Contains)))score+=200;
        if(d.Title.IsSupersetOf(query))score+=120;
        return score;
    }
    private HashSet<int> Index(string text)
    {
        var result=new HashSet<int>();
        foreach(var token in Tokens(text))
        {
            if(!_vocabulary.TryGetValue(token,out var id))_vocabulary[token]=id=_vocabulary.Count;
            result.Add(id);
        }
        return result;
    }
    private static IEnumerable<string> Tokens(string text)
    {
        foreach(Match match in Words.Matches(ArabicSearch.Normalize(text).ToLowerInvariant()))
        {
            var token=WordForm(match.Value);
            if(!StopWords.Contains(token))yield return Concepts.GetValueOrDefault(token,token);
        }
    }
    private static string WordForm(string token)
    {
        if(token.StartsWith("والد",StringComparison.Ordinal))return token.Replace('ة','ه');
        if(token.Length>4 && (token.StartsWith("وال",StringComparison.Ordinal)||token.StartsWith("فال",StringComparison.Ordinal)))token=token[1..];
        if(token.Length>4 && (token.StartsWith("بال",StringComparison.Ordinal)||token.StartsWith("كال",StringComparison.Ordinal)))token=token[1..];
        if(token.Length>3 && token.StartsWith("لل",StringComparison.Ordinal))token=token[1..];
        if(token.Length>3 && token.StartsWith("ال",StringComparison.Ordinal))token=token[2..];
        return token.Replace('ة','ه');
    }
    private static Dictionary<string,string> BuildConcepts()
    {
        var result=new Dictionary<string,string>(StringComparer.Ordinal);
        void Family(string canonical,string forms){foreach(var form in (canonical+" "+forms).Split(' ',StringSplitOptions.RemoveEmptyEntries))result[WordForm(ArabicSearch.Normalize(form))]=canonical;}
        Family("صوم","صيام صائم صائمة صائما صائمون صائمين صام يصوم تصوم نصوم صوما صياما صيامه صومه صيامكم بصيام كصيام");
        Family("فضل","فضائل فضيلة فضله ثواب اجر اجور اجرا اجره اجرك اجركم حسنات حسنة");
        Family("عفو","صفح تسامح مسامحة سامح سماح عفا يعفو تعفو اعف عفوا عفوه عافين عافون متسامح متسامحين");
        Family("صدق","صادق صادقا صادقون صادقين صادقة صدوق يصدق صدقا صدقهم صادقهم");
        Family("كذب","كاذب كاذبا كاذبون كاذبين يكذب كذبا كذاب");
        Family("صلاه","صلاة صلوات صلاته صلاتكم صلاتك يصلي تصلي مصلي مصلين مصلون");
        Family("زكاه","زكاة زكاته زكاتك");
        Family("صدقه","صدقة صدقات تصدق يتصدق صدقتها صدقته");
        Family("وضوء","وضوءه وضوئه وضوئك توضأ يتوضأ وضوؤه");
        Family("دعاء","دعائه دعاؤه دعا يدعو ادعية دعوات دعوة دعائه");
        Family("ذكر","اذكار اذكارا ذكره تذكرون يذكر اذكروا ذاكر ذاكرين");
        Family("والدين","والدان والدان والدين الوالدين ابوين ام اب امه اباه ابوه ابويه");
        Family("رحمه","رحمة رحيم رحيما يرحم رحما رحماء تراحم");
        Family("رفق","رفيق رفيقا ارفق رفقا لين لينا حليم حلم حلما");
        Family("صبر","صابرا صابر صابرون صابرين صبرا يصبر");
        Family("شكر","شاكرا شاكر شاكرون شاكرين شكرا يشكر");
        Family("توبه","توبة تاب يتوب تائب تائبون تائبين توبته");
        Family("استغفار","استغفر يستغفر استغفروا استغفارا");
        Family("غفران","مغفرة غفر يغفر غفور غفرانا");
        Family("جنه","جنة جنات الجنة");
        Family("نار","جهنم النار");
        Family("اخلاق","اخلاقا اخلاقه اخلاقك الاخلاق");
        Family("امانه","أمانة امين امناء امانات الامانة");
        Family("تواضع","متواضع متواضعا التواضع");
        Family("تكبر","كبر متكبر متكبرين الكبرياء");
        Family("يتيم","ايتام يتيما اليتامى يتامي");
        Family("جار","جيران جاره جارك الجار");
        Family("قران","قرآن قرانا قرآنا القرآن");
        Family("حفظ","حافظ حفاظ حفظه يحفظ تحفظ");
        Family("علم","علوم عالم علماء تعلّم تعلم تعليما تعليم");
        Family("رمضان","رمضانا رمضان");
        Family("قيام","قياما يقوم قيامه التهجد تهجد");
        Family("نوم","ينام نام نوما نومه");
        Family("سفر","مسافر مسافرا مسافرين السفر");
        Family("مرض","مريض مريضا مرضي المرضى");
        Family("صحه","صحة عافية العافية");
        Family("موت","وفاة وفاة ميت ميتا مات يموت");
        Family("رزق","ارزاق رزقه الرزق");
        Family("ربا","ربوي الربا");
        Family("غيبه","غيبة اغتاب يغتاب الغيبة");
        Family("حسد","حسدا حاسد الحسد");
        Family("غضب","غضبا غاضب يغضب الغضب");
        Family("سلام","سلاما السلام");
        Family("حج","حجة حجاج حاج الحاج");
        Family("عمره","عمرة العمرة");
        return result;
    }
}
