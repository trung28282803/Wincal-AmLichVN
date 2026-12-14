namespace WinCal.Core.Helpers;

/// <summary>
/// Hiển thị âm lịch Việt Nam trên ô ngày (dựa trên VietnameseLunarCalendar, UTC+7).
/// Thay cho bản gốc dùng ChineseLunisolarCalendar (UTC+8, nhãn chữ Hán).
/// </summary>
public static class LunarCalendarHelper
{
    // Tên tháng âm lịch
    private static readonly string[] _monthNames =
    {
        "", "Giêng", "Hai", "Ba", "Tư", "Năm", "Sáu",
        "Bảy", "Tám", "Chín", "Mười", "Mười Một", "Chạp"
    };

    // Ngày lễ / tết âm lịch (tháng*100 + ngày) -> (nhãn ngắn trên ô, tên đầy đủ trong tooltip).
    // Chỉ áp dụng cho tháng thường, không áp dụng cho tháng nhuận.
    private static readonly Dictionary<int, (string Short, string Full)> _festivals = new()
    {
        { 101, ("Tết", "Tết Nguyên Đán") },
        { 115, ("Rằm Giêng", "Tết Nguyên Tiêu (Rằm tháng Giêng)") },
        { 303, ("Hàn thực", "Tết Hàn Thực") },
        { 310, ("Giỗ Tổ", "Giỗ Tổ Hùng Vương") },
        { 415, ("Phật đản", "Lễ Phật Đản") },
        { 505, ("Đoan ngọ", "Tết Đoan Ngọ") },
        { 715, ("Vu Lan", "Lễ Vu Lan (Rằm tháng Bảy)") },
        { 815, ("Trung thu", "Tết Trung Thu") },
        { 1223, ("Ông Táo", "Ông Công Ông Táo về trời") },
    };

    private static bool IsSupported(DateTime date)
        => date.Date >= VietnameseLunarCalendar.MinSupportedDate
           && date.Date <= VietnameseLunarCalendar.MaxSupportedDate;

    /// <summary>Ngày cuối năm âm lịch (hôm sau là mùng 1 Tết) — tháng Chạp có thể 29 hoặc 30 ngày.</summary>
    private static bool IsNewYearEve(DateTime date)
    {
        var next = VietnameseLunarCalendar.FromSolar(date.AddDays(1));
        return next.Day == 1 && next.Month == 1 && !next.IsLeapMonth;
    }

    private static (string Short, string Full)? GetFestival(DateTime date, LunarDate lunar)
    {
        if (IsNewYearEve(date))
            return ("Giao thừa", "Giao thừa (Tất niên)");
        if (!lunar.IsLeapMonth && _festivals.TryGetValue(lunar.Month * 100 + lunar.Day, out var f))
            return f;
        return null;
    }

    /// <summary>
    /// Nhãn ngắn hiển thị dưới số ngày dương:
    /// ngày lễ → tên lễ; mùng 1 → "1/tháng" (tháng nhuận thêm "N", ví dụ "1/6N"); ngày khác → số ngày âm.
    /// </summary>
    public static string GetLunarDateText(DateTime date)
    {
        try
        {
            if (!IsSupported(date))
                return string.Empty;

            var lunar = VietnameseLunarCalendar.FromSolar(date);

            var festival = GetFestival(date, lunar);
            if (festival is not null)
                return festival.Value.Short;

            if (lunar.Day == 1)
                return $"1/{lunar.Month}{(lunar.IsLeapMonth ? "N" : "")}";

            return lunar.Day.ToString();
        }
        catch
        {
            return string.Empty;
        }
    }

    /// <summary>
    /// Mô tả đầy đủ cho tooltip, ví dụ:
    /// "Mùng 1 tháng Giêng năm Bính Ngọ
    ///  Ngày Canh Thìn · tháng Canh Dần
    ///  Tết Nguyên Đán"
    /// </summary>
    public static string GetLunarTooltipText(DateTime date)
    {
        try
        {
            if (!IsSupported(date))
                return string.Empty;

            var lunar = VietnameseLunarCalendar.FromSolar(date);
            string dayText = lunar.Day <= 10 ? $"Mùng {lunar.Day}" : $"Ngày {lunar.Day}";
            string monthText = _monthNames[lunar.Month] + (lunar.IsLeapMonth ? " (nhuận)" : "");

            var lines = new List<string>
            {
                $"{dayText} tháng {monthText} năm {VietnameseLunarCalendar.GetYearCanChi(lunar.Year)}",
                $"Ngày {VietnameseLunarCalendar.GetDayCanChi(date)} · tháng {VietnameseLunarCalendar.GetMonthCanChi(lunar.Month, lunar.Year)}"
            };

            var festival = GetFestival(date, lunar);
            if (festival is not null)
                lines.Add(festival.Value.Full);

            return string.Join(Environment.NewLine, lines);
        }
        catch
        {
            return string.Empty;
        }
    }
}
