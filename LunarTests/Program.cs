using System.Globalization;
using WinCal.Core.Helpers;
int fail=0;
void Check(string name, DateTime d, int ld, int lm, int ly, bool leap){
  var r=VietnameseLunarCalendar.FromSolar(d);
  bool ok=r==new LunarDate(ld,lm,ly,leap);
  if(!ok) fail++;
  Console.WriteLine($"{(ok?"PASS":"FAIL")} {name}: {d:dd/MM/yyyy} -> {r.Day}/{r.Month}{(r.IsLeapMonth?"N":"")}/{r.Year}");
}
Check("Tết 2024", new(2024,2,10),1,1,2024,false);
Check("Tết 2025", new(2025,1,29),1,1,2025,false);
Check("Tết 2026", new(2026,2,17),1,1,2026,false);
Check("Tết 2027", new(2027,2,6),1,1,2027,false);
Check("Tết 2028", new(2028,1,26),1,1,2028,false);
Check("Tết 2007 VN (TQ 18/2)", new(2007,2,17),1,1,2007,false);
Check("Tết 1985 VN (TQ 20/2)", new(1985,1,21),1,1,1985,false);
Check("Tết 1968 VN (TQ 30/1)", new(1968,1,29),1,1,1968,false);
Check("Mùng 1 tháng 6 nhuận 2025", new(2025,7,25),1,6,2025,true);
Check("Mùng 1 tháng 2 nhuận 2023", new(2023,3,22),1,2,2023,true);
Check("Trung thu 2026", new(2026,9,25),15,8,2026,false);
Check("Hôm nay 14/12/2026", new(2026,12,14),6,11,2026,false);
Console.WriteLine();
foreach(var d in new DateTime[]{new(2026,2,16),new(2026,2,17),new(2026,4,26),new(2025,7,25),new(2026,2,10),new(2026,12,14)})
  Console.WriteLine($"{d:dd/MM/yyyy}: cell=\"{LunarCalendarHelper.GetLunarDateText(d)}\" | {LunarCalendarHelper.GetLunarTooltipText(d).Replace(Environment.NewLine," / ")}");
// So sánh với ChineseLunisolarCalendar
var cn=new ChineseLunisolarCalendar(); int diffDays=0; var diffTet=new List<string>();
for(var d=new DateTime(1901,3,1); d<=new DateTime(2100,12,31); d=d.AddDays(1)){
  var v=VietnameseLunarCalendar.FromSolar(d);
  int y=cn.GetYear(d), m=cn.GetMonth(d), dd=cn.GetDayOfMonth(d), lp=cn.GetLeapMonth(y);
  bool isLeap=lp>0&&m==lp; int nm= lp>0&&m>=lp? m-1:m;
  if(v.Day!=dd||v.Month!=nm||v.IsLeapMonth!=isLeap) diffDays++;
  if(v.Day==1&&v.Month==1&&!v.IsLeapMonth && !(dd==1&&nm==1&&!isLeap)) diffTet.Add($"{d:dd/MM/yyyy}");
}
Console.WriteLine($"\n1901-2100: {diffDays} ngày lệch giữa âm lịch VN và TQ; năm Tết VN khác TQ: {string.Join(", ",diffTet)}");
Console.WriteLine($"FAIL={fail}");
