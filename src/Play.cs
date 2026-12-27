using System;
using System.Collections.Generic;
using System.Text;

namespace FastGet
{
    /// <summary>盲盒档位：三种心态。</summary>
    class BoxTier
    {
        public string Id;
        public string Title;
        public string Sub;
        public BoxTier(string id, string title, string sub) { Id = id; Title = title; Sub = sub; }
    }

    /// <summary>用途目录：和安卓端的 Topics 一一对应，改查询串要两边一起改。</summary>
    class PurposeTopic
    {
        public string Id;
        public string Title;
        public string Sub;
        public string Query;
        public PurposeTopic(string id, string title, string sub, string query)
        {
            Id = id; Title = title; Sub = sub; Query = query;
        }
    }

    /// <summary>
    /// 盲盒 / 猜谜 / 擂台共用的取数与文案。
    /// 铁律：抽出来的东西必须在 GitHub 上能查到来源，所以这里只做「拼真实搜索语句」，
    /// 不编造仓库、不本地随机生成名字。
    /// </summary>
    static class Blind
    {
        public static readonly List<BoxTier> Tiers = new List<BoxTier>
        {
            new BoxTier("safe", "稳妥", "星标高、近半年还推过，装上不踩坑"),
            new BoxTier("hunt", "猎奇", "星标不高但 README 用心，常是小众好东西"),
            new BoxTier("rare", "冷门", "不到 500 星，同用途里少数还活着的")
        };

        public static readonly List<PurposeTopic> Topics = new List<PurposeTopic>
        {
            new PurposeTopic("android", "手机能装的工具", "有成品 APK，装上就能用",
                "topic:android apk stars:200..30000 -topic:framework -topic:sdk"),
            new PurposeTopic("ai", "AI 工具与本地模型", "对话、画图、语音、本地跑模型",
                "topic:llm stars:500..50000"),
            new PurposeTopic("selfhosted", "NAS 与自建服务", "有台机器就能自己托管",
                "topic:self-hosted stars:2000..100000"),
            new PurposeTopic("download", "下载器与网盘", "多线程下载、离线缓存、文件同步",
                "topic:downloader stars:100..30000"),
            new PurposeTopic("terminal", "终端与效率", "命令行、启动器、快捷操作",
                "topic:cli stars:1000..20000"),
            new PurposeTopic("rust", "Rust 写的命令行", "启动快、单文件、好装",
                "language:Rust topic:cli stars:300..30000"),
            new PurposeTopic("devtools", "开发者小工具", "抓包、格式转换、调试辅助",
                "topic:developer-tools stars:1000..50000"),
            new PurposeTopic("media", "影音与图像", "播放器、图床、转码、修图",
                "topic:media-player stars:100..20000")
        };

        // 许愿词表：一句人话 → 该拼进查询的英文关键词
        static readonly string[,] Wishes = new string[,]
        {
            { "录屏", "screen recorder" },
            { "截图", "screenshot tool" },
            { "直播源", "iptv m3u" },
            { "漫画", "manga reader" },
            { "电子书", "ebook reader epub" },
            { "离线地图", "offline maps" },
            { "遥控", "remote control" },
            { "下载", "downloader" },
            { "播放器", "media player" },
            { "剪贴板", "clipboard manager" },
            { "密码", "password manager" },
            { "待办", "todo task manager" },
            { "记账", "expense tracker" },
            { "提醒", "reminder notification" },
            { "输入法", "input method keyboard" },
            { "壁纸", "wallpaper" },
            { "文件传输", "file transfer" },
            { "笔记", "note taking" },
            { "天气", "weather" },
            { "扫描", "document scanner" },
            { "翻译", "translator" },
            { "背单词", "vocabulary flashcards" },
            { "健身", "fitness workout" }
        };

        public static string WishKeywords(string wish)
        {
            string w = (wish ?? "").Trim();
            if (w.Length == 0) return null;
            bool ascii = true;
            for (int i = 0; i < w.Length; i++) if (w[i] > 127) { ascii = false; break; }
            if (ascii) return w;
            for (int i = 0; i < Wishes.GetLength(0); i++)
                if (w.IndexOf(Wishes[i, 0], StringComparison.Ordinal) >= 0) return Wishes[i, 1];
            return null;
        }

        public static PurposeTopic ById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < Topics.Count; i++)
                if (Topics[i].Id == id) return Topics[i];
            return null;
        }

        /// <summary>档位只改星标区间和「最近推送」，用途不跑题。</summary>
        public static string Query(string tier, PurposeTopic topic, string wish)
        {
            string w = (wish ?? "").Trim();
            string baseQ;
            if (w.Length > 0)
            {
                string kw = WishKeywords(w);
                if (kw == null) kw = w;
                baseQ = kw + " in:name,description,readme";
            }
            else if (topic != null) baseQ = topic.Query;
            else baseQ = "apk stars:100..30000";

            bool hasStars = baseQ.IndexOf("stars:", StringComparison.OrdinalIgnoreCase) >= 0;
            string extra;
            if (tier == "hunt")
                extra = hasStars ? " pushed:>" + DaysAgo(90) : " stars:50..900 pushed:>" + DaysAgo(90);
            else if (tier == "rare")
                extra = hasStars ? " pushed:>" + DaysAgo(120) : " stars:10..500 pushed:>" + DaysAgo(120);
            else
                extra = hasStars ? " pushed:>" + DaysAgo(200) : " stars:300..50000 pushed:>" + DaysAgo(200);
            return baseQ + extra;
        }

        /// <summary>开箱理由：只写能验证的事实（星标、最后推送、是否归档）。</summary>
        public static string Why(string tier, Repo r)
        {
            string stars = r.StarsText;
            string upd = r.Pushed == DateTime.MinValue
                ? "推送时间未知"
                : "最后推送 " + r.Pushed.ToString("yyyy-MM-dd");
            if (r.Archived) return stars + " · " + upd + " · 已归档，作者不再更新";
            if (tier == "hunt") return stars + " · " + upd + "，星标一般但还在维护";
            if (tier == "rare") return stars + " · " + upd + "，冷门里少数还活着的";
            return stars + " · " + upd + "，近半年还推过";
        }

        public static string DaysAgo(int n)
        {
            return DateTime.Now.AddDays(-n).ToString("yyyy-MM-dd");
        }
    }
}
