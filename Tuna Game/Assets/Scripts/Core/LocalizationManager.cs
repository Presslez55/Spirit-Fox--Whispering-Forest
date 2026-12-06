using System.Collections.Generic;

namespace TunaGame.Core
{
    /// <summary>
    /// Bilingual string table (Indonesian & English) for UI, tooltips, settings, and guidance.
    /// </summary>
    public static class LocalizationManager
    {
        public static GameLanguage CurrentLanguage
        {
            get => (GameLanguage)SaveSystem.Settings.language;
            set
            {
                if (SaveSystem.Settings.language == (int)value) return;
                SaveSystem.Settings.language = (int)value;
                SaveSystem.Save();
                GameEvents.RaiseLanguageChanged();
            }
        }

        private static readonly Dictionary<string, (string id, string en)> Table = new Dictionary<string, (string, string)>
        {
            { "game_title", ("WHISPERS OF THE ELDERTREE", "WHISPERS OF THE ELDERTREE") },
            { "game_subtitle", ("Petualangan 2D Stealth Platformer — Kontrol Suara & Bahasa Isyarat", "2D Stealth Platformer Adventure — Voice & Hand Gesture Controls") },
            { "fox_title", ("Rubah Roh Hutan Elf", "Spirit Fox of the Elven Forest") },
            { "fox_lore", ("Jelajahi 15 level Hutan Elf Bioluminescent. Gunakan Suara, Bahasa Isyarat Tangan, atau Keyboard untuk berjalan, bersembunyi di semak bercahaya, dan melewati Penjaga Hutan!", "Explore 15 Bioluminescent Elven Forest levels. Use Voice, Hand Gestures, or Keyboard to sneak, hide in glowing bushes, and evade the Forest Guardians!") },

            { "btn_play", ("MULAI PETUALANGAN", "START ADVENTURE") },
            { "btn_continue", ("LANJUTKAN", "CONTINUE") },
            { "btn_level_select", ("PILIH LEVEL (1 - 15)", "LEVEL SELECT (1 - 15)") },
            { "btn_controls", ("KONTROL & KALIBRASI", "CONTROLS & CALIBRATION") },
            { "btn_settings", ("PENGATURAN", "SETTINGS") },
            { "btn_guide", ("PANDUAN BERMAIN", "HOW TO PLAY") },
            { "btn_quit", ("KELUAR", "QUIT GAME") },
            { "btn_back", ("Kembali", "Back") },
            { "btn_resume", ("LANJUTKAN", "RESUME") },
            { "btn_restart", ("ULANGI LEVEL", "RESTART LEVEL") },
            { "btn_cycle_mode", ("GANTI MODE KONTROL", "CYCLE CONTROL MODE") },
            { "btn_main_menu", ("MENU UTAMA", "MAIN MENU") },
            { "btn_play_again", ("MAIN LAGI (LEVEL 1)", "PLAY AGAIN (LEVEL 1)") },
            { "btn_calibrate_mic", ("Kalibrasi Kebisingan (2d)", "Calibrate Noise Floor (2s)") },
            { "btn_unlock_all", ("Buka Semua Level", "Unlock All Levels") },

            { "mode_voice", ("Suara (Mic)", "Voice (Mic)") },
            { "mode_gesture", ("Isyarat (Kamera)", "Gesture (Camera)") },
            { "mode_hybrid", ("Hybrid (Mic + Kamera)", "Hybrid (Mic + Cam)") },
            { "mode_keyboard", ("Keyboard", "Keyboard") },

            { "hud_time", ("Waktu", "Time") },
            { "hud_falls", ("Jatuh", "Falls") },
            { "hud_detected", ("Terdeteksi", "Detected") },
            { "hud_hidden", ("TERSEMBUNYI", "HIDDEN") },
            { "hud_noise", ("Kebisingan", "Noise") },
            { "hud_last_cmd", ("Perintah", "Command") },
            { "hud_waiting_hand", ("Menunggu tangan...", "Waiting for hand...") },
            { "hud_no_cam", ("Kamera tidak terdeteksi", "No camera detected") },
            { "hud_no_mic", ("Mikrofon tidak terdeteksi", "No microphone detected") },
            { "hud_shortcuts", ("[R] Ulangi  |  [Tab] Ganti Mode  |  [Esc] Jeda", "[R] Restart  |  [Tab] Mode  |  [Esc] Pause") },
            { "hud_menu_btn", ("Menu", "Menu") },

            { "pause_title", ("PERMAINAN DIJEDA", "GAME PAUSED") },
            { "level_complete", ("LEVEL SELESAI!", "LEVEL COMPLETE!") },
            { "victory_title", ("SELAMAT! SANCTUARY REACHED", "CONGRATULATIONS! SANCTUARY REACHED") },
            { "victory_sub", ("Anda berhasil menaklukkan seluruh 15 Level Hutan Elf!", "You conquered all 15 Levels of the Elven Forest!") },

            { "settings_title", ("PENGATURAN AUDIO, INPUT & TAMPILAN", "AUDIO, INPUT & DISPLAY SETTINGS") },
            { "settings_master", ("Volume Utama", "Master Volume") },
            { "settings_music", ("Volume Musik", "Music Volume") },
            { "settings_sfx", ("Volume Efek (SFX)", "SFX Volume") },
            { "settings_mic_sens", ("Sensitivitas Mikrofon", "Mic Sensitivity") },
            { "settings_language", ("Bahasa / Language", "Language / Bahasa") },
            { "settings_fullscreen", ("Layar Penuh (Fullscreen)", "Fullscreen") },
            { "settings_resolution", ("Resolusi Layar", "Screen Resolution") },
            { "settings_mic_device", ("Perangkat Mikrofon", "Microphone Device") },
            { "settings_cam_device", ("Perangkat Kamera", "Camera Device") },

            { "toast_mic_fallback", ("Mikrofon tidak terdeteksi — beralih ke Keyboard.", "No microphone detected — falling back to Keyboard.") },
            { "toast_cam_fallback", ("Kamera tidak terdeteksi — beralih ke Keyboard.", "No camera detected — falling back to Keyboard.") },
            { "toast_checkpoint", ("Checkpoint diaktifkan!", "Checkpoint activated!") },
            { "toast_calibrated", ("Kalibrasi kebisingan mikrofon selesai!", "Microphone noise floor calibrated!") },
            { "toast_calibrating", ("Tetap tenang... mengukur kebisingan ruangan...", "Stay quiet... measuring ambient noise floor...") },

            { "guide_voice_title", ("1. Kontrol Suara (Mikrofon)", "1. Voice Controls (Microphone)") },
            { "guide_voice_body", ("• 'Maju' / 'Jalan' / 'Kanan' / 'Go' : Berjalan maju\n• 'Mundur' / 'Kiri' / 'Back' : Berjalan mundur\n• 'Lompat' / 'Loncat' / 'Jump' : Melompat\n• 'Tunduk' / 'Jongkok' / 'Crouch' : Merunduk & senyap\n• 'Berdiri' / 'Diam' / 'Stop' : Berhenti / berdiri\n• Hindari berteriak terlalu keras dekat penjaga peka suara!", "• 'Go' / 'Right' / 'Maju' : Walk forward\n• 'Back' / 'Left' / 'Kiri' : Walk backward\n• 'Jump' / 'Up' / 'Lompat' : Jump\n• 'Crouch' / 'Down' / 'Tunduk' : Crouch & stay quiet\n• 'Stop' / 'Hold' / 'Diam' : Stop / stand up\n• Avoid shouting loudly near sound-sensitive guardians!") },
            { "guide_gesture_title", ("2. Kontrol Bahasa Isyarat (Kamera)", "2. Hand Gesture Controls (Camera)") },
            { "guide_gesture_body", ("• Zona Kanan / Tengah : Berjalan Maju\n• Zona Kiri : Berjalan Mundur\n• Zona Atas (Angkat Tangan) : Melompat\n• Zona Bawah (Turunkan Tangan) : Merunduk & Sembunyi\n• Jauhkan tangan dari kamera : Berhenti", "• Right / Center Zone : Walk Forward\n• Left Zone : Walk Backward\n• Upper Zone (Raise Hand) : Jump\n• Lower Zone (Lower Hand) : Crouch & Hide\n• Remove hand from camera : Stop") },
            { "guide_stealth_title", ("3. Mekanik Stealth & Lingkungan", "3. Stealth & Environment Mechanics") },
            { "guide_stealth_body", ("• Semak Bioluminescent : Masuk ke semak atau merunduk agar tidak terlihat Penjaga.\n• Meter Deteksi (? -> !) : Penjaga membutuhkan waktu untuk mengenalimu—segera bersembunyi saat '?' muncul!\n• Jembatan Lumut Rapuh : Bergetar & menyala oranye sebelum runtuh—terus bergerak!\n• Pilar Obelisk Checkpoint : Menyala terang saat aktif sebagai titik hidup kembali.", "• Bioluminescent Bushes : Step inside or crouch to stay unseen by Guardians.\n• Detection Meter (? -> !) : Guardians build awareness gradually—hide immediately when '?' appears!\n• Collapsing Moss Bridge : Shakes and pulses amber before falling—keep moving!\n• Checkpoint Obelisk : Glows brightly when activated as your respawn point.") },
            { "locked_label", ("Terkunci", "Locked") }
        };

        public static string Get(string key)
        {
            if (Table.TryGetValue(key, out var pair))
            {
                return CurrentLanguage == GameLanguage.Indonesian ? pair.id : pair.en;
            }
            return key;
        }
    }
}
