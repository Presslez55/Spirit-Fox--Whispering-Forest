using System.Collections.Generic;
using UnityEngine;

namespace TunaGame.Levels
{
    /// <summary>
    /// Clean, balanced 15-level Elven Forest campaign catalog extracted from LevelManager.
    /// Progressive difficulty curve: Movement -> Chase -> Collapsing Bridges -> Bush Stealth ->
    /// Twin Patrols -> Chasm Stealth -> Sound Sensitivity -> Combined Mastery.
    /// </summary>
    public static class LevelCatalog
    {
        public static List<LevelDefinition> BuildAll15Levels()
        {
            var allLevels = new List<LevelDefinition>(15);

            // Level 1: Whispering Path (Movement Tutorial)
            LevelDefinition lvl1 = new LevelDefinition
            {
                levelNumber = 1,
                levelName = "1. Whispering Path",
                hintText = "Katakan 'Maju' / Arahkan Tangan / Tekan D untuk berjalan menuju portal bercahaya.",
                playerSpawnPoint = new Vector2(0f, 0f),
                checkpointPoint = new Vector2(0f, 0f),
                goalPoint = new Vector2(24f, 0f),
                levelWidth = 30f
            };
            lvl1.platforms.Add(new PlatformDef(12f, -1f, 34f, 1f));
            lvl1.worldSigns.Add(new WorldSignDef(4f, 1.8f, "Maju: 'Maju' / [D] / Telapak Tangan ->", "Move: 'Go' / [D] / Open Palm ->"));
            lvl1.worldSigns.Add(new WorldSignDef(14f, 1.8f, "Lompat: 'Lompat' / [Space]  |  Tunduk: [S]", "Jump: 'Jump' / [Space]  |  Crouch: [S]"));
            allLevels.Add(lvl1);

            // Level 2: The Relentless Chase (Urgency + Bush Preview)
            LevelDefinition lvl2 = new LevelDefinition
            {
                levelNumber = 2,
                levelName = "2. The Relentless Chase",
                hintText = "AWAS! Penjaga Hutan mengejarmu dari belakang! Terus bergerak menuju portal atau bersembunyi di semak!",
                playerSpawnPoint = new Vector2(0f, 0f),
                checkpointPoint = new Vector2(0f, 0f),
                goalPoint = new Vector2(26f, 0f),
                levelWidth = 34f
            };
            lvl2.platforms.Add(new PlatformDef(12f, -1f, 42f, 1f));
            lvl2.bushes.Add(new Vector2(14f, -0.2f));
            lvl2.enemies.Add(new EnemyDef(-7.0f, 0.4f, 8f, 10f, false, true));
            lvl2.worldSigns.Add(new WorldSignDef(4f, 1.8f, "Lari ke kanan! Penjaga mengejar!", "Run right! Guardian chasing!"));
            allLevels.Add(lvl2);

            // Level 3: The Fragile Moss (Collapsing Platforms)
            LevelDefinition lvl3 = new LevelDefinition
            {
                levelNumber = 3,
                levelName = "3. The Fragile Moss",
                hintText = "Jembatan lumut bercahaya oranye akan runtuh jika kamu berhenti! Terus melangkah maju!",
                playerSpawnPoint = new Vector2(0f, 0f),
                checkpointPoint = new Vector2(14f, 0f),
                goalPoint = new Vector2(28f, 0f),
                levelWidth = 35f
            };
            lvl3.platforms.Add(new PlatformDef(2f, -1f, 12f, 1f));
            lvl3.platforms.Add(new PlatformDef(10f, -1f, 4f, 1f, PlatformType.Collapsing));
            lvl3.platforms.Add(new PlatformDef(15f, -1f, 6f, 1f));
            lvl3.platforms.Add(new PlatformDef(20f, -1f, 4f, 1f, PlatformType.Collapsing));
            lvl3.platforms.Add(new PlatformDef(26f, -1f, 8f, 1f));
            lvl3.worldSigns.Add(new WorldSignDef(7f, 1.8f, "Jembatan rapuh — jangan berhenti!", "Fragile bridge — keep moving!"));
            allLevels.Add(lvl3);

            // Level 4: The Sentinel's Watch (Stealth & Bush Tutorial)
            LevelDefinition lvl4 = new LevelDefinition
            {
                levelNumber = 4,
                levelName = "4. The Sentinel's Watch",
                hintText = "Masuk ke semak bioluminescent atau merunduk ('Tunduk' / [S]) agar tak terlihat Penjaga!",
                playerSpawnPoint = new Vector2(0f, 0f),
                checkpointPoint = new Vector2(2f, 0f),
                goalPoint = new Vector2(30f, 0f),
                levelWidth = 38f
            };
            lvl4.platforms.Add(new PlatformDef(15f, -1f, 40f, 1f));
            lvl4.bushes.Add(new Vector2(11f, -0.2f));
            lvl4.bushes.Add(new Vector2(17f, -0.2f));
            lvl4.bushes.Add(new Vector2(23f, -0.2f));
            lvl4.enemies.Add(new EnemyDef(17f, 0.4f, 12f, 4.2f));
            lvl4.worldSigns.Add(new WorldSignDef(9.5f, 1.8f, "Sembunyi di semak saat Penjaga lewat!", "Hide in glowing bushes as Sentinel passes!"));
            allLevels.Add(lvl4);

            // Level 5: Twin Guardians
            LevelDefinition lvl5 = new LevelDefinition
            {
                levelNumber = 5,
                levelName = "5. Twin Guardians",
                hintText = "Dua penjaga berpatroli terpisah. Manfaatkan semak dan checkpoint di tengah jalur.",
                playerSpawnPoint = new Vector2(0f, 0f),
                checkpointPoint = new Vector2(20f, 0f),
                goalPoint = new Vector2(40f, 0f),
                levelWidth = 48f
            };
            lvl5.platforms.Add(new PlatformDef(20f, -1f, 48f, 1f));
            lvl5.bushes.Add(new Vector2(10f, -0.2f));
            lvl5.bushes.Add(new Vector2(16f, -0.2f));
            lvl5.bushes.Add(new Vector2(27f, -0.2f));
            lvl5.bushes.Add(new Vector2(33f, -0.2f));
            lvl5.enemies.Add(new EnemyDef(13f, 0.4f, 11f, 4.2f));
            lvl5.enemies.Add(new EnemyDef(30f, 0.4f, 11f, 4.2f));
            allLevels.Add(lvl5);

            // Level 6: Chasm Patrol
            LevelDefinition lvl6 = new LevelDefinition
            {
                levelNumber = 6,
                levelName = "6. Chasm Patrol",
                hintText = "Seberangi jembatan lumut rapuh lalu sembunyi di semak saat penjaga berpatroli.",
                playerSpawnPoint = new Vector2(0f, 0f),
                checkpointPoint = new Vector2(15f, 0f),
                goalPoint = new Vector2(36f, 0f),
                levelWidth = 44f
            };
            lvl6.platforms.Add(new PlatformDef(2f, -1f, 12f, 1f));
            lvl6.platforms.Add(new PlatformDef(10f, -1f, 4f, 1f, PlatformType.Collapsing));
            lvl6.platforms.Add(new PlatformDef(16f, -1f, 8f, 1f));
            lvl6.bushes.Add(new Vector2(16f, -0.2f));
            lvl6.platforms.Add(new PlatformDef(22f, -1f, 4f, 1f, PlatformType.Collapsing));
            lvl6.platforms.Add(new PlatformDef(31f, -1f, 14f, 1f));
            lvl6.bushes.Add(new Vector2(27f, -0.2f));
            lvl6.bushes.Add(new Vector2(33f, -0.2f));
            lvl6.enemies.Add(new EnemyDef(30f, 0.4f, 10f, 4.2f));
            allLevels.Add(lvl6);

            // Level 7: Echo Glade (Sound Sensitivity Intro)
            LevelDefinition lvl7 = new LevelDefinition
            {
                levelNumber = 7,
                levelName = "7. Echo Glade",
                hintText = "Penjaga ini peka suara keras! Berbicaralah tenang, merunduk, atau pakai Bahasa Isyarat.",
                playerSpawnPoint = new Vector2(0f, 0f),
                checkpointPoint = new Vector2(12f, 0f),
                goalPoint = new Vector2(32f, 0f),
                levelWidth = 40f
            };
            lvl7.platforms.Add(new PlatformDef(16f, -1f, 40f, 1f));
            lvl7.bushes.Add(new Vector2(12f, -0.2f));
            lvl7.bushes.Add(new Vector2(18f, -0.2f));
            lvl7.bushes.Add(new Vector2(24f, -0.2f));
            lvl7.enemies.Add(new EnemyDef(18f, 0.4f, 12f, 4.4f, true));
            allLevels.Add(lvl7);

            // Level 8: The Silent Grove
            LevelDefinition lvl8 = new LevelDefinition
            {
                levelNumber = 8,
                levelName = "8. The Silent Grove",
                hintText = "Lewati jembatan rapuh dan dua penjaga dengan rute patroli panjang.",
                playerSpawnPoint = new Vector2(0f, 0f),
                checkpointPoint = new Vector2(16f, 0f),
                goalPoint = new Vector2(40f, 0f),
                levelWidth = 48f
            };
            lvl8.platforms.Add(new PlatformDef(3f, -1f, 14f, 1f));
            lvl8.platforms.Add(new PlatformDef(12f, -1f, 4f, 1f, PlatformType.Collapsing));
            lvl8.platforms.Add(new PlatformDef(28f, -1f, 28f, 1f));
            lvl8.bushes.Add(new Vector2(17f, -0.2f));
            lvl8.bushes.Add(new Vector2(23f, -0.2f));
            lvl8.bushes.Add(new Vector2(31f, -0.2f));
            lvl8.bushes.Add(new Vector2(36f, -0.2f));
            lvl8.enemies.Add(new EnemyDef(20f, 0.4f, 10f, 4.4f, true));
            lvl8.enemies.Add(new EnemyDef(34f, 0.4f, 10f, 4.4f));
            allLevels.Add(lvl8);

            // Level 9: The Bramble Pass
            LevelDefinition lvl9 = new LevelDefinition
            {
                levelNumber = 9,
                levelName = "9. The Bramble Pass",
                hintText = "Penjaga mengejar dari belakang! Manfaatkan semak bila perlu lalu lanjut ke portal!",
                playerSpawnPoint = new Vector2(0f, 0f),
                checkpointPoint = new Vector2(16f, 0f),
                goalPoint = new Vector2(36f, 0f),
                levelWidth = 44f
            };
            lvl9.platforms.Add(new PlatformDef(16f, -1f, 46f, 1f));
            lvl9.bushes.Add(new Vector2(12f, -0.2f));
            lvl9.bushes.Add(new Vector2(22f, -0.2f));
            lvl9.bushes.Add(new Vector2(29f, -0.2f));
            lvl9.enemies.Add(new EnemyDef(-7.0f, 0.4f, 8f, 10f, false, true));
            lvl9.enemies.Add(new EnemyDef(26f, 0.4f, 12f, 4.5f));
            allLevels.Add(lvl9);

            // Level 10: Ancient Elven Ruins
            LevelDefinition lvl10 = new LevelDefinition
            {
                levelNumber = 10,
                levelName = "10. Ancient Elven Ruins",
                hintText = "Koridor reruntuhan kuno dengan jembatan rapuh dan penjaga berpatroli lebar.",
                playerSpawnPoint = new Vector2(0f, 0f),
                checkpointPoint = new Vector2(22f, 0f),
                goalPoint = new Vector2(42f, 0f),
                levelWidth = 50f
            };
            lvl10.platforms.Add(new PlatformDef(3f, -1f, 14f, 1f));
            lvl10.platforms.Add(new PlatformDef(12f, -1f, 4f, 1f, PlatformType.Collapsing));
            lvl10.platforms.Add(new PlatformDef(21f, -1f, 14f, 1f));
            lvl10.bushes.Add(new Vector2(17f, -0.2f));
            lvl10.bushes.Add(new Vector2(24f, -0.2f));
            lvl10.platforms.Add(new PlatformDef(30f, -1f, 4f, 1f, PlatformType.Collapsing));
            lvl10.platforms.Add(new PlatformDef(39f, -1f, 14f, 1f));
            lvl10.bushes.Add(new Vector2(35f, -0.2f));
            lvl10.bushes.Add(new Vector2(40f, -0.2f));
            lvl10.enemies.Add(new EnemyDef(21f, 0.4f, 10f, 4.5f));
            lvl10.enemies.Add(new EnemyDef(37f, 0.4f, 10f, 4.5f, true));
            allLevels.Add(lvl10);

            // Level 11: The Crumbling Sanctum
            LevelDefinition lvl11 = new LevelDefinition
            {
                levelNumber = 11,
                levelName = "11. The Crumbling Sanctum",
                hintText = "Tiga jembatan lumut rapuh berurutan! Jangan berhenti sampai melewati semuanya!",
                playerSpawnPoint = new Vector2(0f, 0f),
                checkpointPoint = new Vector2(18f, 0f),
                goalPoint = new Vector2(36f, 0f),
                levelWidth = 44f
            };
            lvl11.platforms.Add(new PlatformDef(1f, -1f, 10f, 1f));
            lvl11.platforms.Add(new PlatformDef(8f, -1f, 4f, 1f, PlatformType.Collapsing));
            lvl11.platforms.Add(new PlatformDef(12f, -1f, 4f, 1f, PlatformType.Collapsing));
            lvl11.platforms.Add(new PlatformDef(18f, -1f, 8f, 1f));
            lvl11.bushes.Add(new Vector2(18f, -0.2f));
            lvl11.platforms.Add(new PlatformDef(24f, -1f, 4f, 1f, PlatformType.Collapsing));
            lvl11.platforms.Add(new PlatformDef(33f, -1f, 14f, 1f));
            lvl11.bushes.Add(new Vector2(29f, -0.2f));
            lvl11.bushes.Add(new Vector2(34f, -0.2f));
            lvl11.enemies.Add(new EnemyDef(31f, 0.4f, 10f, 4.5f));
            allLevels.Add(lvl11);

            // Level 12: Whispering Shadows
            LevelDefinition lvl12 = new LevelDefinition
            {
                levelNumber = 12,
                levelName = "12. Whispering Shadows",
                hintText = "Penjaga dengan pendengaran tajam. Bergeraklah tenang dan manfaatkan setiap semak!",
                playerSpawnPoint = new Vector2(0f, 0f),
                checkpointPoint = new Vector2(20f, 0f),
                goalPoint = new Vector2(40f, 0f),
                levelWidth = 48f
            };
            lvl12.platforms.Add(new PlatformDef(20f, -1f, 48f, 1f));
            lvl12.bushes.Add(new Vector2(10f, -0.2f));
            lvl12.bushes.Add(new Vector2(16f, -0.2f));
            lvl12.bushes.Add(new Vector2(27f, -0.2f));
            lvl12.bushes.Add(new Vector2(34f, -0.2f));
            lvl12.enemies.Add(new EnemyDef(14f, 0.4f, 12f, 4.7f, true));
            lvl12.enemies.Add(new EnemyDef(31f, 0.4f, 12f, 4.7f, true));
            allLevels.Add(lvl12);

            // Level 13: Trial of Silence
            LevelDefinition lvl13 = new LevelDefinition
            {
                levelNumber = 13,
                levelName = "13. Trial of Silence",
                hintText = "Jembatan rapuh dan penjaga peka suara. Atur ritme langkahmu di antara semak.",
                playerSpawnPoint = new Vector2(0f, 0f),
                checkpointPoint = new Vector2(22f, 0f),
                goalPoint = new Vector2(42f, 0f),
                levelWidth = 50f
            };
            lvl13.platforms.Add(new PlatformDef(2f, -1f, 12f, 1f));
            lvl13.platforms.Add(new PlatformDef(10f, -1f, 4f, 1f, PlatformType.Collapsing));
            lvl13.platforms.Add(new PlatformDef(19f, -1f, 14f, 1f));
            lvl13.bushes.Add(new Vector2(15f, -0.2f));
            lvl13.bushes.Add(new Vector2(22f, -0.2f));
            lvl13.platforms.Add(new PlatformDef(28f, -1f, 4f, 1f, PlatformType.Collapsing));
            lvl13.platforms.Add(new PlatformDef(38f, -1f, 16f, 1f));
            lvl13.bushes.Add(new Vector2(33f, -0.2f));
            lvl13.bushes.Add(new Vector2(39f, -0.2f));
            lvl13.enemies.Add(new EnemyDef(19f, 0.4f, 10f, 4.5f, true));
            lvl13.enemies.Add(new EnemyDef(36f, 0.4f, 10f, 4.7f, true));
            allLevels.Add(lvl13);

            // Level 14: The Ancient Rootway
            LevelDefinition lvl14 = new LevelDefinition
            {
                levelNumber = 14,
                levelName = "14. The Ancient Rootway",
                hintText = "Penjaga mengejarmu melewati rangkaian jembatan rapuh! Terus berlari maju!",
                playerSpawnPoint = new Vector2(0f, 0f),
                checkpointPoint = new Vector2(18f, 0f),
                goalPoint = new Vector2(38f, 0f),
                levelWidth = 46f
            };
            lvl14.platforms.Add(new PlatformDef(1f, -1f, 16f, 1f));
            lvl14.platforms.Add(new PlatformDef(11f, -1f, 4f, 1f, PlatformType.Collapsing));
            lvl14.platforms.Add(new PlatformDef(18f, -1f, 10f, 1f));
            lvl14.bushes.Add(new Vector2(18f, -0.2f));
            lvl14.platforms.Add(new PlatformDef(25f, -1f, 4f, 1f, PlatformType.Collapsing));
            lvl14.platforms.Add(new PlatformDef(35f, -1f, 16f, 1f));
            lvl14.bushes.Add(new Vector2(30f, -0.2f));
            lvl14.bushes.Add(new Vector2(35f, -0.2f));
            lvl14.enemies.Add(new EnemyDef(-7.0f, 0.4f, 8f, 10f, false, true));
            lvl14.enemies.Add(new EnemyDef(33f, 0.4f, 10f, 4.7f, true));
            allLevels.Add(lvl14);

            // Level 15: Heart of the Eldertree (Finale)
            LevelDefinition lvl15 = new LevelDefinition
            {
                levelNumber = 15,
                levelName = "15. Heart of the Eldertree",
                hintText = "Level Puncak! Lari dari pengejar, seberangi jembatan lumut, dan lewati Penjaga Utama menuju Portal Inti!",
                playerSpawnPoint = new Vector2(0f, 0f),
                checkpointPoint = new Vector2(20f, 0f),
                goalPoint = new Vector2(44f, 0f),
                levelWidth = 52f
            };
            lvl15.platforms.Add(new PlatformDef(1f, -1f, 16f, 1f));
            lvl15.platforms.Add(new PlatformDef(11f, -1f, 4f, 1f, PlatformType.Collapsing));
            lvl15.platforms.Add(new PlatformDef(20f, -1f, 14f, 1f));
            lvl15.bushes.Add(new Vector2(16f, -0.2f));
            lvl15.bushes.Add(new Vector2(23f, -0.2f));
            lvl15.platforms.Add(new PlatformDef(29f, -1f, 4f, 1f, PlatformType.Collapsing));
            lvl15.platforms.Add(new PlatformDef(39f, -1f, 16f, 1f));
            lvl15.bushes.Add(new Vector2(34f, -0.2f));
            lvl15.bushes.Add(new Vector2(40f, -0.2f));
            lvl15.enemies.Add(new EnemyDef(-7.0f, 0.4f, 8f, 10f, false, true));
            lvl15.enemies.Add(new EnemyDef(20f, 0.4f, 10f, 4.7f, true));
            lvl15.enemies.Add(new EnemyDef(37f, 0.4f, 10f, 4.7f, true));
            allLevels.Add(lvl15);

            return allLevels;
        }
    }
}
