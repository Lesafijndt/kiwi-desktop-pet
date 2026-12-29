using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

internal enum AgentStatusKind { None, Running, Waiting, Review, Failed }

internal struct AgentStatusSnapshot
{
    public AgentStatusKind Kind;
    public string Message;
    public DateTime ExpiresUtc;
    public bool IsActive;
}

internal static class StatusBridge
{
    public const int DefaultTtlSeconds = 120;

    public static string DefaultStatusPath()
    {
        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "KiwiDesktopPet", "agent.status");
    }

    public static bool TryParseKind(string text, out AgentStatusKind kind)
    {
        kind = AgentStatusKind.None;
        if (string.IsNullOrEmpty(text)) return false;
        string normalized = text.Trim().ToLowerInvariant();
        if (normalized == "running" || normalized == "thinking" || normalized == "working")
        {
            kind = AgentStatusKind.Running;
            return true;
        }
        if (normalized == "waiting" || normalized == "paused" || normalized == "approval")
        {
            kind = AgentStatusKind.Waiting;
            return true;
        }
        if (normalized == "review" || normalized == "done" || normalized == "ready" || normalized == "completed")
        {
            kind = AgentStatusKind.Review;
            return true;
        }
        if (normalized == "failed" || normalized == "error" || normalized == "cancelled" || normalized == "canceled")
        {
            kind = AgentStatusKind.Failed;
            return true;
        }
        if (normalized == "idle" || normalized == "clear" || normalized == "none")
        {
            kind = AgentStatusKind.None;
            return true;
        }
        return false;
    }

    public static string KindToString(AgentStatusKind kind)
    {
        switch (kind)
        {
            case AgentStatusKind.Running: return "running";
            case AgentStatusKind.Waiting: return "waiting";
            case AgentStatusKind.Review: return "review";
            case AgentStatusKind.Failed: return "failed";
            default: return "idle";
        }
    }

    public static bool TryParseCliArgs(string[] args, out AgentStatusKind kind, out string message, out int ttlSeconds)
    {
        kind = AgentStatusKind.None;
        message = "";
        ttlSeconds = DefaultTtlSeconds;
        if (args == null || args.Length < 2 || !string.Equals(args[0], "--status", StringComparison.OrdinalIgnoreCase))
            return false;
        if (!TryParseKind(args[1], out kind))
            return false;
        for (int i = 2; i < args.Length; i++)
        {
            string arg = args[i];
            if (string.Equals(arg, "--message", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                message = args[++i] ?? "";
            }
            else if (arg.StartsWith("--message=", StringComparison.OrdinalIgnoreCase))
            {
                message = arg.Substring("--message=".Length);
            }
            else if (string.Equals(arg, "--ttl", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                int parsed;
                if (int.TryParse(args[++i], NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
                    ttlSeconds = ClampTtl(parsed);
            }
            else if (arg.StartsWith("--ttl=", StringComparison.OrdinalIgnoreCase))
            {
                int parsed;
                if (int.TryParse(arg.Substring("--ttl=".Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
                    ttlSeconds = ClampTtl(parsed);
            }
        }
        if (message.Length > 120) message = message.Substring(0, 120);
        return true;
    }

    public static void WriteStatus(string path, AgentStatusKind kind, string message, int ttlSeconds, DateTime utcNow)
    {
        string dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        if (kind == AgentStatusKind.None)
        {
            if (File.Exists(path)) File.Delete(path);
            return;
        }
        int ttl = ClampTtl(ttlSeconds);
        string cleanMessage = (message ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
        if (cleanMessage.Length > 120) cleanMessage = cleanMessage.Substring(0, 120);
        DateTime expires = utcNow.ToUniversalTime().AddSeconds(ttl);
        string[] lines = new[]
        {
            "state=" + KindToString(kind),
            "message=" + cleanMessage,
            "ttl=" + ttl.ToString(CultureInfo.InvariantCulture),
            "expires_utc=" + expires.ToString("O", CultureInfo.InvariantCulture)
        };
        string temp = path + ".tmp";
        File.WriteAllLines(temp, lines, new UTF8Encoding(false));
        if (File.Exists(path)) File.Replace(temp, path, null);
        else File.Move(temp, path);
    }

    public static AgentStatusSnapshot ReadStatus(string path, DateTime utcNow)
    {
        var empty = new AgentStatusSnapshot { Kind = AgentStatusKind.None, Message = "", ExpiresUtc = DateTime.MinValue, IsActive = false };
        if (string.IsNullOrEmpty(path)) return empty;
        try
        {
            if (!File.Exists(path)) return empty;
            string raw = File.ReadAllText(path, Encoding.UTF8);
            if (string.IsNullOrEmpty(raw)) return empty;
            string trimmed = raw.Trim();
            if (trimmed.Length == 0) return empty;
            if (trimmed[0] == '{')
                return ParseJson(trimmed, path, utcNow);
            return ParseKeyValue(trimmed, path, utcNow);
        }
        catch (IOException) { return empty; }
        catch (UnauthorizedAccessException) { return empty; }
        catch (ArgumentException) { return empty; }
    }

    private static AgentStatusSnapshot ParseKeyValue(string content, string path, DateTime utcNow)
    {
        var empty = new AgentStatusSnapshot { Kind = AgentStatusKind.None, Message = "", ExpiresUtc = DateTime.MinValue, IsActive = false };
        AgentStatusKind kind = AgentStatusKind.None;
        bool hasState = false;
        string message = "";
        DateTime expires = DateTime.MinValue;
        bool hasExpires = false;
        int ttl = DefaultTtlSeconds;

        string[] lines = content.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            int eq = line.IndexOf('=');
            if (eq <= 0) continue;
            string key = line.Substring(0, eq).Trim().ToLowerInvariant();
            string val = line.Substring(eq + 1).Trim();
            if (key == "state" || key == "status")
            {
                hasState = TryParseKind(val, out kind);
            }
            else if (key == "message" || key == "msg")
            {
                message = val;
            }
            else if (key == "expires_utc" || key == "expires")
            {
                DateTime dt;
                if (DateTime.TryParse(val, CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out dt))
                {
                    expires = dt;
                    hasExpires = true;
                }
            }
            else if (key == "ttl")
            {
                int parsed;
                if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
                    ttl = ClampTtl(parsed);
            }
        }
        if (!hasState || kind == AgentStatusKind.None) return empty;
        if (!hasExpires)
        {
            DateTime fileUtc = File.GetLastWriteTimeUtc(path);
            expires = fileUtc.AddSeconds(ttl);
        }
        if (utcNow.ToUniversalTime() >= expires) return empty;
        if (message.Length > 120) message = message.Substring(0, 120);
        return new AgentStatusSnapshot { Kind = kind, Message = message, ExpiresUtc = expires, IsActive = true };
    }

    private static AgentStatusSnapshot ParseJson(string json, string path, DateTime utcNow)
    {
        var empty = new AgentStatusSnapshot { Kind = AgentStatusKind.None, Message = "", ExpiresUtc = DateTime.MinValue, IsActive = false };
        Dictionary<string, string> map = SimpleJson.ParseFlatObject(json);
        if (map == null) return empty;
        string stateText;
        if (!map.TryGetValue("state", out stateText) && !map.TryGetValue("status", out stateText))
            return empty;
        AgentStatusKind kind;
        if (!TryParseKind(stateText, out kind) || kind == AgentStatusKind.None) return empty;
        string message = "";
        if (!map.TryGetValue("message", out message))
            map.TryGetValue("msg", out message);
        if (message == null) message = "";
        if (message.Length > 120) message = message.Substring(0, 120);

        DateTime expires = DateTime.MinValue;
        bool hasExpires = false;
        string expiresText;
        if (map.TryGetValue("expires_utc", out expiresText) || map.TryGetValue("expiresUtc", out expiresText))
        {
            DateTime dt;
            if (DateTime.TryParse(expiresText, CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out dt))
            {
                expires = dt;
                hasExpires = true;
            }
        }
        if (!hasExpires)
        {
            int ttl = DefaultTtlSeconds;
            string ttlText;
            if (map.TryGetValue("ttl", out ttlText))
            {
                int parsed;
                if (int.TryParse(ttlText, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
                    ttl = ClampTtl(parsed);
            }
            expires = File.GetLastWriteTimeUtc(path).AddSeconds(ttl);
        }
        if (utcNow.ToUniversalTime() >= expires) return empty;
        return new AgentStatusSnapshot { Kind = kind, Message = message, ExpiresUtc = expires, IsActive = true };
    }

    private static int ClampTtl(int ttl)
    {
        if (ttl < 1) return 1;
        if (ttl > 86400) return 86400;
        return ttl;
    }
}

internal static class SimpleJson
{
    public static string Escape(string text)
    {
        if (text == null) return "";
        var sb = new StringBuilder(text.Length + 8);
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            switch (c)
            {
                case '\\': sb.Append("\\\\"); break;
                case '"': sb.Append("\\\""); break;
                case '\r': sb.Append("\\r"); break;
                case '\n': sb.Append("\\n"); break;
                case '\t': sb.Append("\\t"); break;
                default:
                    if (c < 0x20) sb.AppendFormat("\\u{0:x4}", (int)c);
                    else sb.Append(c);
                    break;
            }
        }
        return sb.ToString();
    }

    public static Dictionary<string, string> ParseFlatObject(string json)
    {
        if (string.IsNullOrEmpty(json)) return null;
        int i = 0;
        SkipWs(json, ref i);
        if (i >= json.Length || json[i] != '{') return null;
        i++;
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        while (true)
        {
            SkipWs(json, ref i);
            if (i >= json.Length) return null;
            if (json[i] == '}') return result;
            string key;
            if (!ReadString(json, ref i, out key)) return null;
            SkipWs(json, ref i);
            if (i >= json.Length || json[i] != ':') return null;
            i++;
            SkipWs(json, ref i);
            string value;
            if (!ReadScalar(json, ref i, out value)) return null;
            result[key] = value;
            SkipWs(json, ref i);
            if (i >= json.Length) return null;
            if (json[i] == ',') { i++; continue; }
            if (json[i] == '}') return result;
            return null;
        }
    }

    private static void SkipWs(string s, ref int i)
    {
        while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
    }

    private static bool ReadString(string s, ref int i, out string value)
    {
        value = "";
        if (i >= s.Length || s[i] != '"') return false;
        i++;
        var sb = new StringBuilder();
        while (i < s.Length)
        {
            char c = s[i++];
            if (c == '"') { value = sb.ToString(); return true; }
            if (c == '\\')
            {
                if (i >= s.Length) return false;
                char esc = s[i++];
                switch (esc)
                {
                    case '"': sb.Append('"'); break;
                    case '\\': sb.Append('\\'); break;
                    case '/': sb.Append('/'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'u':
                        if (i + 4 > s.Length) return false;
                        int code;
                        if (!int.TryParse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code))
                            return false;
                        sb.Append((char)code);
                        i += 4;
                        break;
                    default: return false;
                }
            }
            else
            {
                sb.Append(c);
            }
        }
        return false;
    }

    private static bool ReadScalar(string s, ref int i, out string value)
    {
        value = "";
        if (i >= s.Length) return false;
        if (s[i] == '"') return ReadString(s, ref i, out value);
        int start = i;
        while (i < s.Length && s[i] != ',' && s[i] != '}' && !char.IsWhiteSpace(s[i])) i++;
        if (i == start) return false;
        value = s.Substring(start, i - start);
        return true;
    }
}
