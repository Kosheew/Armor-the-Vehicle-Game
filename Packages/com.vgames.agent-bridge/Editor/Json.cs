using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace VGames.AgentBridge
{
    /// <summary>Tiny JSON writer for flat results (no dependency on a JSON package).</summary>
    internal sealed class Json
    {
        private readonly StringBuilder _sb = new StringBuilder("{");

        public Json Add(string key, object value)
        {
            if (_sb.Length > 1) _sb.Append(',');
            _sb.Append(Quote(key)).Append(':').Append(Value(value));
            return this;
        }

        public override string ToString() => _sb.ToString() + "}";

        private static string Value(object v)
        {
            switch (v)
            {
                case null: return "null";
                case bool b: return b ? "true" : "false";
                case int or long or float or double: return Convert.ToString(v, CultureInfo.InvariantCulture);
                case string s: return Quote(s);
                case IEnumerable<string> list:
                    var sb = new StringBuilder("[");
                    foreach (string s in list) { if (sb.Length > 1) sb.Append(','); sb.Append(Quote(s)); }
                    return sb.Append(']').ToString();
                default: return Quote(v.ToString());
            }
        }

        internal static string Quote(string s)
        {
            var sb = new StringBuilder("\"");
            foreach (char c in s ?? "")
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': break;
                    case '\t': sb.Append("\\t"); break;
                    default: if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4")); else sb.Append(c); break;
                }
            }
            return sb.Append('"').ToString();
        }
    }
}
