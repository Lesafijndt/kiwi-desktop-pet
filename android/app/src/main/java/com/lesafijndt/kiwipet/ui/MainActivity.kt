package com.lesafijndt.kiwipet.ui

import android.app.WallpaperManager
import android.content.ComponentName
import android.content.Intent
import android.net.Uri
import android.os.Bundle
import android.provider.Settings
import android.widget.Toast
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import androidx.activity.result.contract.ActivityResultContracts
import androidx.compose.runtime.collectAsState
import androidx.compose.runtime.getValue
import com.lesafijndt.kiwipet.audio.ChirpKind
import com.lesafijndt.kiwipet.audio.HapticCue
import com.lesafijndt.kiwipet.audio.KiwiHaptics
import com.lesafijndt.kiwipet.audio.KiwiSynthesizer
import com.lesafijndt.kiwipet.core.KiwiStrings
import com.lesafijndt.kiwipet.data.PetRepository
import com.lesafijndt.kiwipet.overlay.FloatingPetService
import com.lesafijndt.kiwipet.ui.theme.KiwiTheme
import com.lesafijndt.kiwipet.wallpaper.KiwiWallpaperService

class MainActivity : ComponentActivity() {
    private lateinit var repository: PetRepository

    private val exportLauncher = registerForActivityResult(ActivityResultContracts.CreateDocument("application/json")) { uri ->
        if (uri == null) return@registerForActivityResult
        try {
            contentResolver.openOutputStream(uri)?.use { out ->
                out.write(repository.exportJson().toByteArray(Charsets.UTF_8))
            }
            val lang = repository.uiState.value.resolvedLanguage
            Toast.makeText(this, KiwiStrings.backupSaved(lang), Toast.LENGTH_SHORT).show()
        } catch (_: Throwable) { }
    }

    private val importLauncher = registerForActivityResult(ActivityResultContracts.OpenDocument()) { uri ->
        if (uri == null) return@registerForActivityResult
        try {
            val json = contentResolver.openInputStream(uri)?.bufferedReader(Charsets.UTF_8)?.use { it.readText() } ?: return@registerForActivityResult
            val lang = repository.uiState.value.resolvedLanguage
            if (repository.importJson(json)) {
                KiwiSynthesizer.play(ChirpKind.HAPPY, repository.profile.muted)
                KiwiHaptics.perform(this, HapticCue.TAP, repository.profile.hapticsEnabled)
                Toast.makeText(this, KiwiStrings.backupLoaded(lang), Toast.LENGTH_SHORT).show()
            } else {
                Toast.makeText(this, KiwiStrings.backupInvalid(lang), Toast.LENGTH_SHORT).show()
            }
        } catch (_: Throwable) { }
    }

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        enableEdgeToEdge()
        repository = PetRepository.get(this)

        setContent {
            KiwiTheme {
                val state by repository.uiState.collectAsState()
                KiwiStudioScreen(
                    state = state,
                    repository = repository,
                    onToggleOverlay = { enabled ->
                        if (enabled) {
                            if (!Settings.canDrawOverlays(this)) {
                                val intent = Intent(
                                    Settings.ACTION_MANAGE_OVERLAY_PERMISSION,
                                    Uri.parse("package:$packageName")
                                )
                                startActivity(intent)
                            } else {
                                FloatingPetService.start(this)
                            }
                        } else {
                            FloatingPetService.stop(this)
                        }
                    },
                    onOpenWallpaperPicker = {
                        try {
                            val intent = Intent(WallpaperManager.ACTION_CHANGE_LIVE_WALLPAPER).apply {
                                putExtra(
                                    WallpaperManager.EXTRA_LIVE_WALLPAPER_COMPONENT,
                                    ComponentName(this@MainActivity, KiwiWallpaperService::class.java)
                                )
                            }
                            startActivity(intent)
                        } catch (_: Throwable) {
                            try {
                                startActivity(Intent(WallpaperManager.ACTION_LIVE_WALLPAPER_CHOOSER))
                            } catch (_: Throwable) { }
                        }
                    },
                    onExportJson = { exportLauncher.launch("kiwi-backup.json") },
                    onImportJson = { importLauncher.launch(arrayOf("application/json", "text/plain", "*/*")) }
                )
            }
        }
    }
}
