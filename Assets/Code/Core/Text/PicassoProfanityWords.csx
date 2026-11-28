/// <summary>
/// The workshop's profanity list, generated from the cloud workshop server's list (sbox-picasso-server, src/words.ts)
/// by its `npm run export-words`: do not edit by hand. Slurs and curse words of every language the server checks; the
/// server's check decides, this copy lets the game say so before anything is sent. Engine-free data.
/// - <see cref="Words"/>: whole words after folding (look-alikes, leetspeak, accents and invisible characters).
/// - <see cref="Stems"/>: also at the start or end of a longer word ("dogshit").
/// - <see cref="Anywhere"/>: Chinese, Japanese and Korean entries, found inside the text.
/// - <see cref="Allowed"/>: ordinary words that would otherwise match ("shitake").
/// - <see cref="Joined"/>: strong words also caught split into short pieces ("fu ck").
/// - <see cref="Phrases"/>: refused as a whole, word for word.
/// - <see cref="Staff"/>: words a display name may not claim ("admin").
/// - <see cref="LookFrom"/>/<see cref="LookTo"/>, <see cref="LeetFrom"/>/<see cref="LeetTo"/>: the fold, character by character.
/// </summary>
public sealed class PicassoProfanityWords
{
	public string Version = "2026-11-27.3";

	public string[] Words = new string[]
	{
		"nigger", "niggers", "nigga", "niggas", "faggot", "faggots", "fag", "fags", "retard", "retards",
		"retarded", "tranny", "trannies", "spic", "spics", "chink", "chinks", "kike", "kikes", "coon",
		"coons", "wetback", "wetbacks", "gook", "gooks", "raghead", "towelhead", "maricon", "maricones", "marica",
		"sudaca", "sudacas", "mayate", "viado", "viados", "negre", "negres", "bougnoule", "bougnoules", "youpin",
		"youpins", "neger", "kanake", "kanaken", "schwuchtel", "zigeuner", "spast", "spasti", "frocio", "froci",
		"negri", "terrone", "terroni", "пидор", "пидорас", "пидорасы", "жид", "жиды", "чурка", "чурки",
		"хохол", "хачик", "ниггер", "ciota", "cioty", "zyd", "pedzio", "ibne", "ibneler", "zenci",
		"flikker", "flikkers", "mongool", "nikker", "blatte", "blattar", "زنجي", "fuck", "fucks", "fucked",
		"fucker", "fuckers", "fucking", "fuckin", "motherfucker", "motherfuckers", "fck", "fuk", "fuq", "fvck",
		"fvcking", "fvcker", "phuck", "phuk", "phuq", "fcuk", "wtf", "stfu", "kys", "shit",
		"shits", "shitty", "shite", "shyt", "bullshit", "shithead", "dogshit", "horseshit", "batshit", "crap",
		"crappy", "piss", "pissed", "damn", "goddamn", "bollocks", "cunt", "cunts", "twat", "twats",
		"bitch", "bitches", "biatch", "biotch", "bastard", "bastards", "dick", "dicks", "dickhead", "cock",
		"cocks", "cocksucker", "prick", "pricks", "pussy", "pussies", "asshole", "assholes", "arsehole", "arse",
		"wanker", "wankers", "jerkoff", "whore", "whores", "slut", "sluts", "rape", "raped", "rapist",
		"nazi", "hitler", "porn", "porno", "mierda", "mierdas", "puta", "putas", "puto", "putos",
		"cabron", "cabrona", "cabrones", "gilipollas", "joder", "jodido", "pendejo", "pendeja", "pendejos", "culero",
		"verga", "chinga", "chingar", "chingada", "hijoputa", "hijueputa", "malparido", "carajo", "hdp", "ctm",
		"conchetumare", "conchatumadre", "mamaguevo", "mamahuevo", "matate", "suicidate", "merda", "porra", "caralho", "foda",
		"foder", "fodase", "buceta", "cuzao", "arrombado", "filhodaputa", "piranha", "bosta", "cacete", "fdp",
		"vsf", "pqp", "krl", "merde", "putain", "connard", "connards", "connasse", "salope", "salopes",
		"salaud", "encule", "encules", "enculer", "batard", "pute", "putes", "nique", "niquer", "enfoire",
		"foutre", "chiotte", "ntm", "scheisse", "scheiße", "scheiss", "scheiß", "arschloch", "arschlocher", "fotze",
		"wichser", "wixer", "hurensohn", "schlampe", "fick", "ficken", "fickt", "gefickt", "verfickt", "missgeburt",
		"kacke", "verpiss", "cazzo", "cazzi", "vaffanculo", "fanculo", "stronzo", "stronza", "stronzi", "puttana",
		"puttane", "troia", "minchia", "coglione", "coglioni", "bastardo", "porcodio", "diocane", "блять", "бля",
		"блядь", "блядина", "сука", "суки", "хуй", "хуи", "хуйня", "хуёво", "хуево", "пизда",
		"пиздец", "ебать", "ебаный", "ёбаный", "ебал", "говно", "говна", "мудак", "мудаки", "долбоеб",
		"долбоёб", "нахуй", "нахер", "залупа", "шлюха", "срань", "сдохни", "blyat", "blyad", "bljad",
		"cyka", "govno", "pizdec", "pizdets", "nahuy", "nahui", "mudak", "yebat", "ebat", "pidor",
		"pidoras", "huesos", "kurwa", "kurwy", "kurwo", "chuj", "huj", "chuja", "pierdole", "pierdolic",
		"pierdolony", "jebac", "jebany", "jebana", "skurwysyn", "pizda", "cipa", "gowno", "gówno", "dupek",
		"spierdalaj", "amk", "siktir", "sikerim", "sikik", "orospu", "orosbu", "yarrak", "yarak", "gotveren",
		"kahpe", "pezevenk", "kut", "klootzak", "godverdomme", "tering", "hoer", "neuken", "kankerlijer", "teringlijer",
		"kutwijf", "stront", "javla", "jävla", "helvete", "fitta", "kuk", "knulla", "chutiya", "chutiye",
		"madarchod", "bhenchod", "behenchod", "bhosdike", "bhosdiwale", "gandu", "lavda", "kontol", "memek", "ngentot",
		"bangsat", "jancok", "jancuk", "pukimak", "putangina", "tangina", "μαλακας", "μαλακα", "γαμω", "γαμωτο",
		"πουτανα", "זונה", "שרמוטה", "کیر", "کونی", "جنده", "كس", "زب", "شرموطة", "منيوك",
		"قحبة", "يلعن", "خرا", "طيز", "عرص",
	};

	public string[] Stems = new string[]
	{
		"fuck", "shit", "bitch", "wank", "whore", "nigger", "nigga", "faggot", "mierda", "scheiss",
		"scheiß", "merde", "cazzo", "kurwa", "хуй", "пизд", "блять", "говн", "putain",
	};

	public string[] Anywhere = new string[]
	{
		"黑鬼", "支那", "死基佬", "黒んぼ", "チョン", "ガイジ", "니거", "짱깨", "쪽바리", "他妈的",
		"操你", "草泥马", "傻逼", "傻屄", "狗屎", "婊子", "混蛋", "王八蛋", "屌", "鸡巴",
		"我操", "卧槽", "去死", "肏", "屄", "妈逼", "クソ", "糞", "ちくしょう", "畜生",
		"くたばれ", "死ね", "ファック", "ちんこ", "まんこ", "ちんぽ", "やりまん", "クソが", "씨발", "시발",
		"씨팔", "개새끼", "병신", "좆", "존나", "지랄", "미친놈", "엿먹어", "썅",
	};

	public string[] Allowed = new string[]
	{
		"shitake", "shitakes", "snigger", "sniggers", "sniggered", "sniggering", "shittim",
	};

	public string[] Joined = new string[]
	{
		"fuck", "shit", "bitch", "wank", "whore", "nigger", "nigga", "faggot", "mierda", "scheiss",
		"scheiß", "merde", "cazzo", "kurwa", "хуй", "пизд", "блять", "говн", "putain", "cunt",
		"twat", "dick", "cock", "pussy", "slut", "puta", "merda", "fick", "cyka", "blyat",
	};

	public string[] Phrases = new string[]
	{
		"kill yourself", "kill urself", "kill your self", "neck yourself", "hijo de puta", "porco dio", "dio cane", "bring dich um", "убей себя", "vai se matar",
	};

	public string[] Staff = new string[]
	{
		"admin", "administrator", "moderator", "mod", "staff", "official", "owner", "support",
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
