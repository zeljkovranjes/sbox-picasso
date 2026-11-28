/// <summary>
/// The link check's data (<see cref="PicassoLinks"/>), generated from the cloud workshop server's lists
/// (sbox-picasso-server, src/words.ts) by its `npm run export-words`: do not edit by hand. Engine-free data.
/// - <see cref="Tlds"/>: the top-level domains an address ends in; <see cref="Wordy"/> those that are also ordinary
///   words or code members ("skin.It", "this.is"), an address only with more to show it.
/// - <see cref="Hosts"/>: addresses even with a wordy TLD ("t.me").
/// - <see cref="Dots"/>, <see cref="DotWords"/>: read as a dot ("。", "example dot com", "example[.]com").
/// - <see cref="PathTlds"/>: also caught as "&lt;tld&gt;/&lt;path&gt;" after a space ("discord gg/abc").
/// - <see cref="LookFrom"/>/<see cref="LookTo"/>, <see cref="LeetFrom"/>/<see cref="LeetTo"/>: the fold, as the profanity check's.
/// </summary>
public sealed class PicassoLinkWords
{
	public string[] Tlds = new string[]
	{
		"ac", "ad", "ae", "af", "ag", "ai", "al", "am", "ao", "aq",
		"ar", "as", "at", "au", "aw", "ax", "az", "ba", "bb", "bd",
		"be", "bf", "bg", "bh", "bi", "bj", "bm", "bn", "bo", "bq",
		"br", "bs", "bt", "bw", "by", "bz", "ca", "cc", "cd", "cf",
		"cg", "ch", "ci", "ck", "cl", "cm", "cn", "co", "cr", "cu",
		"cv", "cw", "cx", "cy", "cz", "de", "dj", "dk", "dm", "do",
		"dz", "ec", "ee", "eg", "er", "es", "et", "eu", "fi", "fj",
		"fk", "fm", "fo", "fr", "ga", "gd", "ge", "gf", "gg", "gh",
		"gi", "gl", "gm", "gn", "gp", "gq", "gr", "gs", "gt", "gu",
		"gw", "gy", "hk", "hm", "hn", "hr", "ht", "hu", "id", "ie",
		"il", "im", "in", "io", "iq", "ir", "is", "it", "je", "jm",
		"jo", "jp", "ke", "kg", "kh", "ki", "km", "kn", "kp", "kr",
		"kw", "ky", "kz", "la", "lb", "lc", "li", "lk", "lr", "ls",
		"lt", "lu", "lv", "ly", "ma", "mc", "md", "me", "mg", "mh",
		"mk", "ml", "mm", "mn", "mo", "mp", "mq", "mr", "ms", "mt",
		"mu", "mv", "mw", "mx", "my", "mz", "na", "nc", "ne", "nf",
		"ng", "ni", "nl", "no", "np", "nr", "nu", "nz", "om", "pa",
		"pe", "pf", "pg", "ph", "pk", "pl", "pm", "pn", "pr", "ps",
		"pt", "pw", "py", "qa", "re", "ro", "rs", "ru", "rw", "sa",
		"sb", "sc", "sd", "se", "sg", "sh", "si", "sk", "sl", "sm",
		"sn", "so", "sr", "ss", "st", "su", "sv", "sx", "sy", "sz",
		"tc", "td", "tf", "tg", "th", "tj", "tk", "tl", "tm", "tn",
		"to", "tr", "tt", "tv", "tw", "tz", "ua", "ug", "uk", "us",
		"uy", "uz", "va", "vc", "ve", "vg", "vi", "vn", "vu", "wf",
		"ws", "ye", "yt", "za", "zm", "zw", "com", "net", "org", "edu",
		"gov", "mil", "int", "info", "biz", "mobi", "asia", "xyz", "icu", "onion",
		"porn", "xxx", "sex", "adult", "casino", "name", "pro", "tel", "travel", "jobs",
		"top", "site", "online", "store", "shop", "app", "dev", "page", "link", "click",
		"live", "club", "fun", "art", "game", "games", "space", "tech", "website", "blog",
		"news", "email", "cloud", "vip", "buzz", "monster", "rest", "bar", "cam", "lol",
		"wtf", "stream", "video", "tube", "chat", "social", "one", "win", "best", "life",
		"world", "today", "rocks", "gay", "ink", "wiki", "host", "press", "team", "zone",
		"media", "digital", "network", "studio", "design", "gallery", "photo", "music", "audio", "radio",
		"bet", "poker", "рф", "рус", "укр", "бел", "срб", "中国", "中國", "香港",
		"台湾", "台灣", "한국", "网址", "公司", "网络",
	};

	public string[] Wordy = new string[]
	{
		"ad", "am", "as", "at", "be", "by", "do", "es", "go", "he",
		"hi", "hm", "id", "in", "int", "ir", "is", "it", "la", "ma",
		"me", "mm", "mo", "my", "ne", "no", "pa", "pm", "re", "se",
		"si", "so", "st", "tm", "to", "us", "ve", "name", "pro", "tel",
		"travel", "jobs", "top", "site", "online", "store", "shop", "app", "dev", "page",
		"link", "click", "live", "club", "fun", "art", "game", "games", "space", "tech",
		"website", "blog", "news", "email", "cloud", "vip", "buzz", "monster", "rest", "bar",
		"cam", "lol", "wtf", "stream", "video", "tube", "chat", "social", "one", "win",
		"best", "life", "world", "today", "rocks", "gay", "ink", "wiki", "host", "press",
		"team", "zone", "media", "digital", "network", "studio", "design", "gallery", "photo", "music",
		"audio", "radio", "bet", "poker",
	};

	public string[] Hosts = new string[]
	{
		"t.me", "wa.me", "telegram.me", "discord.me", "youtu.be", "is.gd", "bit.do", "ko.fi", "kick.st", "steam.pm",
	};

	public string Dots = "。｡．․·•‧∙⋅⸱ꓸ٫︒﹒";

	public string[] DotWords = new string[]
	{
		"dot", "d0t", "dawt", "dott", "punto", "punkt", "point",
	};

	public string[] PathTlds = new string[]
	{
		"gg", "com", "net", "org", "io", "ly", "xyz", "ru",
	};

	public string[] LookFrom = new string[]
	{
		"а", "в", "е", "ё", "к", "м", "н", "о", "р", "с",
		"т", "у", "х", "і", "ї", "ј", "ѕ", "ԁ", "ɡ", "ғ",
		"α", "β", "ε", "ι", "κ", "μ", "ν", "ο", "ρ", "τ",
		"υ", "χ", "ս", "օ", "ց", "ɑ", "ı", "ƒ", "ʋ", "ᴀ",
		"ʙ", "ᴄ", "ᴅ", "ᴇ", "ꜰ", "ɢ", "ʜ", "ɪ", "ᴊ", "ᴋ",
		"ʟ", "ᴍ", "ɴ", "ᴏ", "ᴘ", "ʀ", "ꜱ", "ᴛ", "ᴜ", "ᴠ",
		"ᴡ", "ʏ", "ᴢ",
	};

	public string[] LookTo = new string[]
	{
		"a", "b", "e", "e", "k", "m", "h", "o", "p", "c",
		"t", "y", "x", "i", "i", "j", "s", "d", "g", "f",
		"a", "b", "e", "i", "k", "u", "v", "o", "p", "t",
		"u", "x", "u", "o", "g", "a", "i", "f", "u", "a",
		"b", "c", "d", "e", "f", "g", "h", "i", "j", "k",
		"l", "m", "n", "o", "p", "r", "s", "t", "u", "v",
		"w", "y", "z",
	};

	public string LeetFrom = "01345789!¡|€@$+";

	public string LeetTo = "oieastbgiiieast";
}
