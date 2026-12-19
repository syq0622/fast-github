using System;
using System.Collections.Generic;

namespace FastGet
{
    // 内容安全过滤：仓库名 / 作者 / 简介命中违规词就整条隐藏。
    // 三层来源：内置词库 + 自定义词库 + 手动屏蔽（仓库或作者）。
    // 纯本地匹配，不上传任何数据；界面只报"已过滤 N 条"，不回显命中的词。
    static class Safe
    {
        // 22456 -> 2.2 万，方便在窄列表里显示下载量
        public static string ShortNum(long n)
        {
            if (n >= 100000000) return (n / 100000000.0).ToString("0.#") + " 亿";
            if (n >= 10000) return (n / 10000.0).ToString("0.#") + " 万";
            return n.ToString();
        }

        // 用 | 分隔；匹配前统一归一化（转小写、去掉空格与符号）
        const string Builtin =
            "反党|反共|反华|反政府|颠覆国家|颠覆政权|分裂国家|煽动颠覆|颜色革命|" +
            "暴恐|恐怖袭击|极端主义|邪教|" +
            "hentai|nhentai|porn|pornhub|nsfw|r18|18禁|成人视频|色情|裸照|guro|" +
            "博彩|赌博|六合彩|私彩|洗钱|毒品|冰毒|大麻交易|枪支买卖|" +
            "诈骗平台|钓鱼盗号|撞库|免杀|木马生成|勒索软件|ddos攻击";

        public static bool On = true;          // 总开关
        public static string Words = "";       // 自定义词，逗号 / 换行 / 竖线分隔
        public static string BlockRepos = "";  // 手动屏蔽的仓库 fullName，逗号分隔
        public static string BlockOwners = ""; // 手动屏蔽的作者，逗号分隔

        static string cacheKey;
        static List<string> cache = new List<string>();

        public static string Norm(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            System.Text.StringBuilder sb = new System.Text.StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
            }
            return sb.ToString();
        }

        // 内置 + 自定义，归一化后去重；词表变了才重建
        public static List<string> All()
        {
            string key = Words;
            if (cacheKey == key) return cache;
            List<string> list = new List<string>();
            HashSet<string> seen = new HashSet<string>();
            string[] parts = Builtin.Split('|');
            for (int i = 0; i < parts.Length; i++)
            {
                string w = Norm(parts[i]);
                if (w.Length >= 2 && seen.Add(w)) list.Add(w);
            }
            if (!string.IsNullOrEmpty(Words))
            {
                string[] more = Words.Split(new char[] { ',', '，', '|', '\n', '\r', ' ', '\t' },
                    StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < more.Length; i++)
                {
                    string w = Norm(more[i]);
                    if (w.Length >= 2 && seen.Add(w)) list.Add(w);
                }
            }
            cache = list;
            cacheKey = key;
            return cache;
        }

        static List<string> SplitList(string raw)
        {
            List<string> outList = new List<string>();
            if (string.IsNullOrEmpty(raw)) return outList;
            string[] parts = raw.Split(new char[] { ',', '，' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                string v = parts[i].Trim().ToLowerInvariant();
                if (v.Length > 0) outList.Add(v);
            }
            return outList;
        }

        public static bool Hit(string text)
        {
            if (!On) return false;
            string n = Norm(text);
            if (n.Length == 0) return false;
            List<string> ws = All();
            for (int i = 0; i < ws.Count; i++)
                if (n.IndexOf(ws[i], StringComparison.Ordinal) >= 0) return true;
            return false;
        }

        // 搜索词本身拦截：这类词直接不发请求，别把违规内容拉回来
        public static bool QueryBlocked(string q) { return Hit(q); }

        public static bool RepoBlocked(Repo r)
        {
            if (r == null) return false;
            if (SplitList(BlockRepos).Contains((r.Full ?? "").ToLowerInvariant())) return true;
            if (SplitList(BlockOwners).Contains((r.Owner ?? "").ToLowerInvariant())) return true;
            if (!On) return false;
            return Hit((r.Full ?? "") + " " + (r.Desc ?? "") + " " + (r.Name ?? ""));
        }

        // 过滤一批结果，hidden 返回被隐藏的条数
        public static List<Repo> Filter(List<Repo> list, out int hidden)
        {
            hidden = 0;
            List<Repo> keep = new List<Repo>();
            if (list == null) return keep;
            for (int i = 0; i < list.Count; i++)
            {
                if (RepoBlocked(list[i])) { hidden++; continue; }
                keep.Add(list[i]);
            }
            return keep;
        }

        public static void BlockRepo(string full)
        {
            if (string.IsNullOrEmpty(full)) return;
            List<string> cur = SplitList(BlockRepos);
            if (!cur.Contains(full.ToLowerInvariant())) cur.Add(full.ToLowerInvariant());
            BlockRepos = string.Join(",", cur.ToArray());
        }

        public static void BlockOwner(string owner)
        {
            if (string.IsNullOrEmpty(owner)) return;
            List<string> cur = SplitList(BlockOwners);
            if (!cur.Contains(owner.ToLowerInvariant())) cur.Add(owner.ToLowerInvariant());
            BlockOwners = string.Join(",", cur.ToArray());
        }

        public static int BlockedCount()
        {
            return SplitList(BlockRepos).Count + SplitList(BlockOwners).Count;
        }

        public static void ClearBlocks() { BlockRepos = ""; BlockOwners = ""; }
    }
}
