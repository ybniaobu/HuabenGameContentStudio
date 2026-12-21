namespace Huaben.Unity.Dialogue.Models
{
    public enum Locale
    {
        ZhCn,
        ZhTw,
        EnUs,
        JaJp,
        KoKr
    }

    public static class LocaleExtensions
    {
        public static string ToStorageValue(this Locale value)
        {
            switch (value)
            {
                case Locale.ZhCn: return "zh_cn";
                case Locale.ZhTw: return "zh_tw";
                case Locale.EnUs: return "en_us";
                case Locale.JaJp: return "ja_jp";
                case Locale.KoKr: return "ko_kr";
                default: return string.Empty;
            }
        }

        public static bool TryParse(string raw, out Locale locale)
        {
            switch (raw)
            {
                case "zh_cn": locale = Locale.ZhCn; return true;
                case "zh_tw": locale = Locale.ZhTw; return true;
                case "en_us": locale = Locale.EnUs; return true;
                case "ja_jp": locale = Locale.JaJp; return true;
                case "ko_kr": locale = Locale.KoKr; return true;
                default: locale = default; return false;
            }
        }
    }
}
