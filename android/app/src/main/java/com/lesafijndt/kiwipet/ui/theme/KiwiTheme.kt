package com.lesafijndt.kiwipet.ui.theme

import android.os.Build
import androidx.compose.foundation.isSystemInDarkTheme
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.darkColorScheme
import androidx.compose.material3.dynamicDarkColorScheme
import androidx.compose.material3.dynamicLightColorScheme
import androidx.compose.material3.lightColorScheme
import androidx.compose.runtime.Composable
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.platform.LocalContext

private val WarmDarkScheme = darkColorScheme(
    primary = Color(0xFFA9DCAA),
    onPrimary = Color(0xFF14351C),
    secondary = Color(0xFFECBE78),
    onSecondary = Color(0xFF422905),
    background = Color(0xFF111612),
    surface = Color(0xFF1A221C)
)

private val WarmLightScheme = lightColorScheme(
    primary = Color(0xFF3E6B47),
    onPrimary = Color(0xFFFFFFFF),
    secondary = Color(0xFFA36A28),
    onSecondary = Color(0xFFFFFFFF),
    background = Color(0xFFF7F4EC),
    surface = Color(0xFFFFFCF5)
)

@Composable
fun KiwiTheme(
    darkTheme: Boolean = isSystemInDarkTheme(),
    content: @Composable () -> Unit
) {
    val context = LocalContext.current
    val scheme = if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.S) {
        if (darkTheme) dynamicDarkColorScheme(context) else dynamicLightColorScheme(context)
    } else {
        if (darkTheme) WarmDarkScheme else WarmLightScheme
    }
    MaterialTheme(colorScheme = scheme, content = content)
}
