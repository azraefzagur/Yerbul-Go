using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Caching.Memory;
using Yerbul.Application.Services;
using Yerbul.Infrastructure.Repositories;

namespace Yerbul.Web.Services;

public sealed record YeriConversation(int UserId, YeriRecommendationQuery Query,
    IReadOnlyList<YeriRecommendation> Results);

// Each tab carries an opaque token. Client-supplied result IDs never authorize an action.
public sealed class YeriConversationStore(IMemoryCache cache)
{
    public string Save(int userId, YeriRecommendationQuery query, IReadOnlyList<YeriRecommendation> results)
    {
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        cache.Set("yeri-conversation:" + token, new YeriConversation(userId, query, results.ToArray()),
            TimeSpan.FromMinutes(20));
        return token;
    }

    public YeriConversation? Get(int userId, string? token)
    {
        if (token is null || token.Length != 64) return null;
        return cache.TryGetValue("yeri-conversation:" + token, out YeriConversation? context) &&
            context?.UserId == userId ? context : null;
    }
}

public static class YeriFollowup
{
    public static (string Action, int Index)? Parse(string message)
    {
        var text = message.Trim().ToLower(new System.Globalization.CultureInfo("tr-TR"));
        bool has(string pattern) => Regex.IsMatch(text, pattern, RegexOptions.CultureInvariant);
        var number = Regex.Match(text, @"(?<!\d)([1-9]\d*)(?:\.|\b)");
        var index = number.Success && int.TryParse(number.Groups[1].Value, out var ordinal) ? ordinal - 1 :
            has(@"sekizinci|eighth|الثامن") ? 7 :
            has(@"yedinci|seventh|السابع") ? 6 :
            has(@"altıncı|sixth|السادس") ? 5 :
            has(@"beşinci|fifth|الخامس") ? 4 :
            has(@"ikinci|ikincisi|second|الثاني|(?<!\d)2(?:\.|\b)") ? 1 :
            has(@"üçüncü|üçüncüsü|third|الثالث|(?<!\d)3(?:\.|\b)") ? 2 :
            has(@"dördüncü|fourth|الرابع|(?<!\d)4(?:\.|\b)") ? 3 : 0;
        if (has(@"haritada|on (?:the )?map|على الخريطة")) return ("map_focus", index);
        if (has(@"detay|(?:birinci|ilk|ikinci|üçüncü|dördüncü|beşinci|altıncı|yedinci|sekizinci|\d+\.).*\baç\b|open (?:the )?(?:first|second|third|fourth|fifth|sixth|seventh|eighth|details)|التفاصيل")) return ("open_detail", index);
        if (has(@"kaydet|favori|save (?:it|the|this)|احفظ")) return ("favorite", index);
        if (has(@"karşılaştır|karsilastir|hangisini|hangisi|compare|which one|قارن")) return ("compare", index);
        if (has(@"^(?:daha yakın|en yakın olan|show closer|closer ones|الأقرب|اعرض أماكن أقرب)")) return ("closer", index);
        if (has(@"^(?:başka|diğerlerini|show other|other places|اعرض أماكن أخرى)")) return ("other", index);
        if (has(@"^(?:daha uzağa|biraz daha uzağa|search farther|look farther|ابحث أبعد)")) return ("farther", index);
        if (has(@"^(?:kampanya şartını kaldır|remove (?:the )?campaign|remove (?:the )?offer)")) return ("all", index);
        if (has(@"^(?:kampanyalıları göster|sadece kampanyalıları|show ones with offers|اعرض الأماكن ذات العروض)")) return ("campaign", index);
        return null;
    }

    public static bool HasUnverifiedCriteria(string message) => Regex.IsMatch(message,
        @"sessiz|çalışabilece|çalışmaya uygun|wifi|wi-fi|priz|manzara|yüksek puan|en iyi|iyi bir|quiet|work.?friendly|view|high.?rated|best|هادئ|إطلالة|الأفضل",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static string CriteriaNotice(string? language) => language switch
    {
        "en" => "Quietness, work suitability and views are not verified. Results use Model B; review ratings contribute only when enough analyzed reviews exist. A match score does not guarantee these qualities.",
        "ar" => "الهدوء وملاءمة العمل والإطلالة غير مؤكدة. تُرتب النتائج بنموذج B؛ تُستخدم التقييمات فقط عند توفر تعليقات محللة كافية، ولا تضمن درجة التوافق هذه الصفات.",
        _ => "Sessizlik, çalışmaya uygunluk ve manzara doğrulanamıyor. Sonuçlar Model B ile sıralanır; yorum puanı yalnızca yeterli analiz edilmiş yorum varsa kullanılır. Uyum puanı bu özellikleri garanti etmez."
    };
}
