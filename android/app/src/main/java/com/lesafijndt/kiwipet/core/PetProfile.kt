package com.lesafijndt.kiwipet.core

import java.util.Locale
import kotlin.math.roundToInt

data class PetProfile(
    val hunger: Double = 20.0,
    val energy: Double = 75.0,
    val mood: Double = 62.0,
    val trust: Double = 35.0,
    val language: String = "auto",
    val muted: Boolean = false,
    val snapToBottom: Boolean = false,
    val focusMinutes: Int = 25,
    val hapticsEnabled: Boolean = true,
    val sensorsEnabled: Boolean = true,
    val wallpaperStyle: String = "dynamic"
)

object ProfileJson {
    fun toJson(profile: PetProfile): String {
        val lang = AppLanguage.fromCode(profile.language).code
        val focus = profile.focusMinutes.coerceIn(1, 180)
        return String.format(
            Locale.ROOT,
            "{\n  \"version\": 3,\n  \"hunger\": %.2f,\n  \"energy\": %.2f,\n  \"mood\": %.2f,\n  \"trust\": %.2f,\n  \"language\": \"%s\",\n  \"muted\": %s,\n  \"snapToBottom\": %s,\n  \"focusMinutes\": %d\n}",
            profile.hunger.coerceIn(0.0, 100.0),
            profile.energy.coerceIn(0.0, 100.0),
            profile.mood.coerceIn(0.0, 100.0),
            profile.trust.coerceIn(0.0, 100.0),
            lang,
            if (profile.muted) "true" else "false",
            if (profile.snapToBottom) "true" else "false",
            focus
        )
    }

    fun fromJson(json: String): PetProfile? {
        val map = parseFlatObject(json) ?: return null
        val hunger = map["hunger"]?.toDoubleOrNull()?.takeIf { it in 0.0..100.0 } ?: return null
        val energy = map["energy"]?.toDoubleOrNull()?.takeIf { it in 0.0..100.0 } ?: return null
        val mood = map["mood"]?.toDoubleOrNull()?.takeIf { it in 0.0..100.0 } ?: return null
        val trust = map["trust"]?.toDoubleOrNull()?.takeIf { it in 0.0..100.0 } ?: 35.0
        val lang = AppLanguage.fromCode(map["language"]).code
        val muted = map["muted"].equals("true", ignoreCase = true)
        val snap = map["snapToBottom"].equals("true", ignoreCase = true)
        val focus = map["focusMinutes"]?.toDoubleOrNull()?.takeIf { it in 1.0..180.0 }?.roundToInt() ?: 25
        return PetProfile(
            hunger = hunger,
            energy = energy,
            mood = mood,
            trust = trust,
            language = lang,
            muted = muted,
            snapToBottom = snap,
            focusMinutes = focus
        )
    }

    private fun parseFlatObject(json: String): Map<String, String>? {
        val s = json.trim()
        if (!s.startsWith("{") || !s.endsWith("}")) return null
        val map = LinkedHashMap<String, String>()
        var i = 1
        while (i < s.length) {
            while (i < s.length && s[i].isWhitespace()) i++
            if (i >= s.length) return null
            if (s[i] == '}') return map
            val keyPair = readString(s, i) ?: return null
            i = keyPair.second
            while (i < s.length && s[i].isWhitespace()) i++
            if (i >= s.length || s[i] != ':') return null
            i++
            while (i < s.length && s[i].isWhitespace()) i++
            if (i >= s.length) return null
            val value: String
            if (s[i] == '"') {
                val valPair = readString(s, i) ?: return null
                value = valPair.first
                i = valPair.second
            } else {
                val start = i
                while (i < s.length && s[i] != ',' && s[i] != '}' && !s[i].isWhitespace()) i++
                if (i == start) return null
                value = s.substring(start, i)
            }
            map[keyPair.first] = value
            while (i < s.length && s[i].isWhitespace()) i++
            if (i >= s.length) return null
            if (s[i] == ',') { i++; continue }
            if (s[i] == '}') return map
            return null
        }
        return null
    }

    private fun readString(s: String, startIndex: Int): Pair<String, Int>? {
        if (startIndex >= s.length || s[startIndex] != '"') return null
        var i = startIndex + 1
        val sb = StringBuilder()
        while (i < s.length) {
            val c = s[i++]
            if (c == '"') return sb.toString() to i
            if (c == '\\') {
                if (i >= s.length) return null
                when (val esc = s[i++]) {
                    '"', '\\', '/' -> sb.append(esc)
                    'b' -> sb.append('\b')
                    'f' -> sb.append('\u000C')
                    'n' -> sb.append('\n')
                    'r' -> sb.append('\r')
                    't' -> sb.append('\t')
                    else -> return null
                }
            } else {
                sb.append(c)
            }
        }
        return null
    }
}
