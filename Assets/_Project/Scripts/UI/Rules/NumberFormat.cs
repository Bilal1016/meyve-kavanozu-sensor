using System.Globalization;

namespace MeyveKavanozu.UI
{
    // Skor gösterimi: Türkçe binlik ayırıcı (12.345). Cihaz dilinden bağımsız.
    public static class NumberFormat
    {
        static readonly NumberFormatInfo Tr = new NumberFormatInfo { NumberGroupSeparator = ".", NumberGroupSizes = new[] { 3 } };

        public static string Score(int value) => value.ToString("#,0", Tr);
    }
}
