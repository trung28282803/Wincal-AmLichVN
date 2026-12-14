namespace WinCal.Core.Helpers;

/// <summary>
/// Ngày âm lịch Việt Nam.
/// </summary>
/// <param name="Day">Ngày âm (1–30)</param>
/// <param name="Month">Tháng âm (1–12)</param>
/// <param name="Year">Năm âm lịch (năm dương chứa mùng 1 Tết của năm âm đó)</param>
/// <param name="IsLeapMonth">true nếu là tháng nhuận</param>
public readonly record struct LunarDate(int Day, int Month, int Year, bool IsLeapMonth);

/// <summary>
/// Chuyển đổi dương lịch → âm lịch Việt Nam.
/// Thuật toán thiên văn của Hồ Ngọc Đức (tham khảo Jean Meeus, "Astronomical Algorithms"),
/// tính theo múi giờ UTC+7 (giờ Hà Nội) — khác với ChineseLunisolarCalendar (.NET) tính theo UTC+8.
/// Phạm vi đã kiểm thử: 1900–2199.
/// </summary>
public static class VietnameseLunarCalendar
{
    /// <summary>Múi giờ chuẩn Việt Nam (GMT+7).</summary>
    public const double VietnamTimeZone = 7.0;

    public static readonly DateTime MinSupportedDate = new(1900, 1, 31);
    public static readonly DateTime MaxSupportedDate = new(2199, 12, 31);

    private const double Pi = Math.PI;
    private const double Dr = Math.PI / 180.0;

    private static long Floor(double x) => (long)Math.Floor(x);

    /// <summary>Số ngày Julius (JDN) của một ngày dương lịch (Gregorian).</summary>
    public static long JdFromDate(int dd, int mm, int yy)
    {
        long a = Floor((14 - mm) / 12.0);
        long y = yy + 4800 - a;
        long m = mm + 12 * a - 3;
        long jd = dd + Floor((153 * m + 2) / 5.0) + 365 * y + Floor(y / 4.0) - Floor(y / 100.0) + Floor(y / 400.0) - 32045;
        if (jd < 2299161)
        {
            // Lịch Julius (trước 15/10/1582) — để hàm đầy đủ, ngoài phạm vi sử dụng thực tế
            jd = dd + Floor((153 * m + 2) / 5.0) + 365 * y + Floor(y / 4.0) - 32083;
        }
        return jd;
    }

    /// <summary>Thời điểm Sóc (trăng mới) thứ k, tính bằng ngày Julius (giờ UTC).</summary>
    private static double NewMoon(long k)
    {
        double T = k / 1236.85;
        double T2 = T * T;
        double T3 = T2 * T;
        double jd1 = 2415020.75933 + 29.53058868 * k + 0.0001178 * T2 - 0.000000155 * T3;
        jd1 += 0.00033 * Math.Sin((166.56 + 132.87 * T - 0.009173 * T2) * Dr);
        double M = 359.2242 + 29.10535608 * k - 0.0000333 * T2 - 0.00000347 * T3;
        double Mpr = 306.0253 + 385.81691806 * k + 0.0107306 * T2 + 0.00001236 * T3;
        double F = 21.2964 + 390.67050646 * k - 0.0016528 * T2 - 0.00000239 * T3;

        double c1 = (0.1734 - 0.000393 * T) * Math.Sin(M * Dr) + 0.0021 * Math.Sin(2 * Dr * M);
        c1 = c1 - 0.4068 * Math.Sin(Mpr * Dr) + 0.0161 * Math.Sin(Dr * 2 * Mpr);
        c1 -= 0.0004 * Math.Sin(Dr * 3 * Mpr);
        c1 = c1 + 0.0104 * Math.Sin(Dr * 2 * F) - 0.0051 * Math.Sin(Dr * (M + Mpr));
        c1 = c1 - 0.0074 * Math.Sin(Dr * (M - Mpr)) + 0.0004 * Math.Sin(Dr * (2 * F + M));
        c1 = c1 - 0.0004 * Math.Sin(Dr * (2 * F - M)) - 0.0006 * Math.Sin(Dr * (2 * F + Mpr));
        c1 = c1 + 0.0010 * Math.Sin(Dr * (2 * F - Mpr)) + 0.0005 * Math.Sin(Dr * (2 * Mpr + M));

        double deltaT = T < -11
            ? 0.001 + 0.000839 * T + 0.0002261 * T2 - 0.00000845 * T3 - 0.000000081 * T * T3
            : -0.000278 + 0.000265 * T + 0.000262 * T2;

        return jd1 + c1 - deltaT;
    }

    /// <summary>Kinh độ Mặt Trời (radian, 0..2π) tại thời điểm jdn (ngày Julius, UTC).</summary>
    private static double SunLongitude(double jdn)
    {
        double T = (jdn - 2451545.0) / 36525;
        double T2 = T * T;
        double M = 357.52910 + 35999.05030 * T - 0.0001559 * T2 - 0.00000048 * T * T2;
        double L0 = 280.46645 + 36000.76983 * T + 0.0003032 * T2;
        double DL = (1.914600 - 0.004817 * T - 0.000014 * T2) * Math.Sin(Dr * M);
        DL = DL + (0.019993 - 0.000101 * T) * Math.Sin(Dr * 2 * M) + 0.000290 * Math.Sin(Dr * 3 * M);
        double L = (L0 + DL) * Dr;
        L -= Pi * 2 * Math.Floor(L / (Pi * 2));
        return L;
    }

    /// <summary>Ngày (JDN, theo giờ địa phương) chứa điểm Sóc thứ k.</summary>
    private static long GetNewMoonDay(long k, double timeZone)
        => Floor(NewMoon(k) + 0.5 + timeZone / 24);

    /// <summary>Cung kinh độ Mặt Trời (0..11, mỗi cung 30°) vào đầu ngày dayNumber (giờ địa phương).</summary>
    private static int GetSunLongitude(long dayNumber, double timeZone)
        => (int)Floor(SunLongitude(dayNumber - 0.5 - timeZone / 24) / Pi * 6);

    /// <summary>Ngày bắt đầu tháng 11 âm lịch (tháng chứa Đông chí) của năm yy.</summary>
    private static long GetLunarMonth11(int yy, double timeZone)
    {
        long off = JdFromDate(31, 12, yy) - 2415021;
        long k = Floor(off / 29.530588853);
        long nm = GetNewMoonDay(k, timeZone);
        int sunLong = GetSunLongitude(nm, timeZone);
        if (sunLong >= 9)
            nm = GetNewMoonDay(k - 1, timeZone);
        return nm;
    }

    /// <summary>Vị trí tháng nhuận (tính từ tháng 11 âm năm trước): tháng đầu tiên không chứa Trung khí.</summary>
    private static int GetLeapMonthOffset(long a11, double timeZone)
    {
        long k = Floor((a11 - 2415021.076998695) / 29.530588853 + 0.5);
        int last;
        int i = 1;
        int arc = GetSunLongitude(GetNewMoonDay(k + i, timeZone), timeZone);
        do
        {
            last = arc;
            i++;
            arc = GetSunLongitude(GetNewMoonDay(k + i, timeZone), timeZone);
        } while (arc != last && i < 14);
        return i - 1;
    }

    /// <summary>Đổi ngày dương lịch sang âm lịch Việt Nam (mặc định UTC+7).</summary>
    public static LunarDate FromSolar(DateTime date, double timeZone = VietnamTimeZone)
    {
        int dd = date.Day, mm = date.Month, yy = date.Year;
        long dayNumber = JdFromDate(dd, mm, yy);
        long k = Floor((dayNumber - 2415021.076998695) / 29.530588853);
        long monthStart = GetNewMoonDay(k + 1, timeZone);
        if (monthStart > dayNumber)
            monthStart = GetNewMoonDay(k, timeZone);

        long a11 = GetLunarMonth11(yy, timeZone);
        long b11;
        int lunarYear;
        if (a11 >= monthStart)
        {
            lunarYear = yy;
            b11 = a11;
            a11 = GetLunarMonth11(yy - 1, timeZone);
        }
        else
        {
            lunarYear = yy + 1;
            b11 = GetLunarMonth11(yy + 1, timeZone);
        }

        int lunarDay = (int)(dayNumber - monthStart + 1);
        int diff = (int)Floor((monthStart - a11) / 29.0);
        bool isLeap = false;
        int lunarMonth = diff + 11;

        if (b11 - a11 > 365)
        {
            int leapMonthDiff = GetLeapMonthOffset(a11, timeZone);
            if (diff >= leapMonthDiff)
            {
                lunarMonth = diff + 10;
                if (diff == leapMonthDiff)
                    isLeap = true;
            }
        }

        if (lunarMonth > 12)
            lunarMonth -= 12;
        if (lunarMonth >= 11 && diff < 4)
            lunarYear -= 1;

        return new LunarDate(lunarDay, lunarMonth, lunarYear, isLeap);
    }

    private static readonly string[] Can = { "Giáp", "Ất", "Bính", "Đinh", "Mậu", "Kỷ", "Canh", "Tân", "Nhâm", "Quý" };
    private static readonly string[] Chi = { "Tý", "Sửu", "Dần", "Mão", "Thìn", "Tỵ", "Ngọ", "Mùi", "Thân", "Dậu", "Tuất", "Hợi" };

    /// <summary>Can Chi của năm âm lịch, ví dụ 2026 → "Bính Ngọ".</summary>
    public static string GetYearCanChi(int lunarYear)
        => $"{Can[Mod(lunarYear + 6, 10)]} {Chi[Mod(lunarYear + 8, 12)]}";

    /// <summary>Can Chi của tháng âm lịch (tháng nhuận dùng Can Chi của tháng chính).</summary>
    public static string GetMonthCanChi(int lunarMonth, int lunarYear)
        => $"{Can[Mod(lunarYear * 12 + lunarMonth + 3, 10)]} {Chi[Mod(lunarMonth + 1, 12)]}";

    /// <summary>Can Chi của ngày (theo ngày dương lịch).</summary>
    public static string GetDayCanChi(DateTime date)
    {
        long jd = JdFromDate(date.Day, date.Month, date.Year);
        return $"{Can[Mod(jd + 9, 10)]} {Chi[Mod(jd + 1, 12)]}";
    }

    private static int Mod(long a, int n) => (int)(((a % n) + n) % n);
}
