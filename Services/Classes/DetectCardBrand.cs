namespace abibas_back.Services.Classes
{
    /// <summary>
    /// Определение бренда карты
    /// </summary>
    public static class DetectCardBrand
    {
        /// <summary>
        /// определить бренд карты
        /// </summary>
        /// <param name="digits"></param>
        /// <returns></returns>
        public static string DetectBrand(string digits)
        {
            if (digits.Length < 4) return "Unknown";

            if (digits[0] == '4') return "Visa";

            var p2 = int.Parse(digits[..2]);
            if (p2 is >= 51 and <= 55) return "MasterCard";

            var p4 = int.Parse(digits[..4]);
            if (p4 is >= 2221 and <= 2720) return "MasterCard";
            if (p4 is >= 2200 and <= 2204) return "Mir";

            return "Unknown";
        }
    }
}
