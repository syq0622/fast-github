using System;
using System.Collections.Generic;

namespace FastGet
{
    // 仓库体检：只用公开字段给一句人话结论 + 可核对的依据。
    // 目的：别让人从榜单点进去，结果是个两年没提交、作者已归档的仓库。
    static class Health
    {
        public const int OK = 0;
        public const int WARN = 1;
        public const int BAD = 2;

        public static readonly string[] QualityOptions = { "全部", "隐藏停更", "隐藏归档", "只看健康" };

        public static int Days(Repo r)
        {
            if (r == null || r.Pushed == DateTime.MinValue) return -1;
            double d = (DateTime.UtcNow - r.Pushed.ToUniversalTime()).TotalDays;
            if (d < 0) d = 0;
            return (int)d;
        }

        public static int Level(Repo r)
        {
            if (r == null) return OK;
            if (r.Archived) return BAD;
            int d = Days(r);
            if (d < 0) return WARN;
            if (d > 730) return BAD;
            if (d > 365) return WARN;
            return OK;
        }

        public static string LevelName(int level)
        {
            return level == BAD ? "红" : (level == WARN ? "黄" : "绿");
        }

        public static string Verdict(Repo r)
        {
            if (r == null) return "";
            int d = Days(r);
            if (r.Archived) return "作者已归档：不再维护，别当新项目用";
            if (d < 0) return "更新时间未知，自己点开看看最后提交";
            if (d > 730) return d / 365 + " 年没更新，基本停更";
            if (d > 365) return "一年多没提交，节奏明显放缓";
            if (d > 90) return d + " 天没提交，还在维护但不算活跃";
            if (d > 30) return d + " 天前有提交，正常节奏";
            return d + " 天前就提交过，很活跃";
        }

        public static List<string> Facts(Repo r)
        {
            List<string> f = new List<string>();
            if (r == null) return f;
            int d = Days(r);
            f.Add(d < 0 ? "最近提交：未知" : ("最近提交：" + r.Ago()));
            f.Add(r.Archived ? "状态：已归档" : "状态：正常");
            if (r.Stars > 0 && r.Forks > 0)
            {
                double ratio = (double)r.Forks / r.Stars;
                f.Add("fork / star = " + ratio.ToString("0.00"));
            }
            if (r.License.Length == 0) f.Add("没有写许可证，商用要小心");
            return f;
        }

        // 质量控制：把明显不该用的挡在外面（客户端过滤，不改查询语法）
        public static bool Pass(Repo r, string quality)
        {
            if (r == null) return false;
            if (quality == "隐藏停更")
            {
                int d = Days(r);
                return d < 0 || d <= 365;
            }
            if (quality == "隐藏归档") return !r.Archived;
            if (quality == "只看健康") return Level(r) == OK;
            return true;
        }
    }
}
