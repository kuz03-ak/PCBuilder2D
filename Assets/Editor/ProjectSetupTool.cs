#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace PCBuilder2D.Editor
{
    /// <summary>
    /// Редакторный инструмент автоматической генерации 2D-спрайтов, WAV-звуков и сцен проекта.
    /// Доступен в верхнем меню Unity: PCBuilder -> Полная настройка проекта.
    /// </summary>
    public static class ProjectSetupTool
    {
        private const string SpritesFolder = "Assets/Resources/Sprites";
        private const string AudioFolder = "Assets/Resources/Audio";
        private const string ScenesFolder = "Assets/Scenes";

        [MenuItem("PCBuilder/Полная настройка проекта (Спрайты + Звуки + Сцены)", false, 1)]
        public static void FullSetup()
        {
            GenerateSprites();
            GenerateAudio();
            CreateAndConfigureScenes();
            EditorUtility.DisplayDialog(
                "PCBuilder 2D",
                "Готово! Спрайты, звуковые эффекты и сцены MainMenu / Builder созданы и добавлены в Build Settings.\n\nТеперь просто нажмите кнопку Play (▶) для запуска приложения.",
                "Отлично");
        }

        [MenuItem("PCBuilder/1. Сгенерировать 2D-спрайты", false, 20)]
        public static void GenerateSprites()
        {
            Directory.CreateDirectory(SpritesFolder);

            // Корпуса
            SaveCaseSprite("case_compact", Hex("#1E293B"), Hex("#475569"), 512, 420);
            SaveCaseSprite("case_mid", Hex("#172030"), Hex("#38BDF8"), 512, 420);
            SaveCaseSprite("case_white", Hex("#CBD5E1"), Hex("#38BDF8"), 512, 420);
            SaveCaseSprite("case_full", Hex("#181829"), Hex("#A855F7"), 512, 420);

            // Материнские платы
            SaveMotherboardSprite("mb_matx", Hex("#0F2D24"), Hex("#10B981"), true);
            SaveMotherboardSprite("mb_basic", Hex("#1E242E"), Hex("#64748B"), false);
            SaveMotherboardSprite("mb_atx_dark", Hex("#121D2E"), Hex("#38BDF8"), true);
            SaveMotherboardSprite("mb_atx_pro", Hex("#221C16"), Hex("#F59E0B"), true);

            // Процессоры
            SaveCpuSprite("cpu_amd", Hex("#1E5631"), Hex("#F97316"));
            SaveCpuSprite("cpu_intel", Hex("#173B66"), Hex("#3B82F6"));
            SaveCpuSprite("cpu_amd_pro", Hex("#3D1A1A"), Hex("#EF4444"));

            // Кулеры
            SaveCoolerSprite("cooler_low", Hex("#334155"), Hex("#94A3B8"), false);
            SaveCoolerSprite("cooler_mid", Hex("#1E293B"), Hex("#38BDF8"), true);
            SaveCoolerSprite("cooler_pro", Hex("#1E1B2E"), Hex("#A855F7"), true);
            SaveCoolerSprite("cooler_aio", Hex("#0F2438"), Hex("#38BDF8"), false);

            // ОЗУ
            SaveRamSprite("ram_ddr4", Hex("#162B22"), Hex("#22C55E"));
            SaveRamSprite("ram_ddr4_pro", Hex("#112B28"), Hex("#10B981"));
            SaveRamSprite("ram_ddr5", Hex("#122436"), Hex("#38BDF8"));
            SaveRamSprite("ram_ddr5_pro", Hex("#241936"), Hex("#A855F7"));

            // Видеокарты
            SaveGpuSprite("gpu_entry", Hex("#1E293B"), Hex("#64748B"), 2);
            SaveGpuSprite("gpu_mid", Hex("#152922"), Hex("#22C55E"), 2);
            SaveGpuSprite("gpu_amd_mid", Hex("#2E161A"), Hex("#EF4444"), 2);
            SaveGpuSprite("gpu_high", Hex("#142438"), Hex("#38BDF8"), 2);
            SaveGpuSprite("gpu_amd_pro", Hex("#301418"), Hex("#EF4444"), 3);
            SaveGpuSprite("gpu_ultra", Hex("#231936"), Hex("#A855F7"), 3);

            // Накопители
            SaveSsdSprite("ssd_sata", Hex("#1F2937"), Hex("#64748B"), false);
            SaveSsdSprite("ssd_m2", Hex("#112233"), Hex("#38BDF8"), true);
            SaveSsdSprite("ssd_m2_pro", Hex("#2B2111"), Hex("#F59E0B"), true);

            // Блоки питания
            SavePsuSprite("psu_basic", Hex("#1E242E"), Hex("#64748B"));
            SavePsuSprite("psu_mid", Hex("#14261E"), Hex("#22C55E"));
            SavePsuSprite("psu_pro", Hex("#282112"), Hex("#F59E0B"));

            // Вращающаяся крыльчатка вентилятора
            SaveFanBladeSprite("fan_blade", Hex("#CBD5E1"), Hex("#38BDF8"));

            AssetDatabase.Refresh();

            // Настроить TextureImporter на Sprite для всех PNG
            string[] files = Directory.GetFiles(SpritesFolder, "*.png");
            for (int i = 0; i < files.Length; i++)
            {
                string assetPath = files[i].Replace("\\", "/");
                TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer != null)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.mipmapEnabled = false;
                    importer.filterMode = FilterMode.Bilinear;
                    importer.alphaIsTransparency = true;
                    importer.SaveAndReimport();
                }
            }

            Debug.Log($"[ProjectSetupTool] Сгенерировано спрайтов: {files.Length}");
        }

        [MenuItem("PCBuilder/2. Сгенерировать WAV-звуки", false, 21)]
        public static void GenerateAudio()
        {
            Directory.CreateDirectory(AudioFolder);
            const int sr = 22050;

            WriteWav(Path.Combine(AudioFolder, "sfx_click.wav"), SynthesizeTone(sr, 0.055f, 880f, 520f, 0.35f, false), sr);
            WriteWav(Path.Combine(AudioFolder, "sfx_install.wav"), SynthesizeClickLatch(sr), sr);
            WriteWav(Path.Combine(AudioFolder, "sfx_remove.wav"), SynthesizeTone(sr, 0.11f, 420f, 220f, 0.32f, false), sr);
            WriteWav(Path.Combine(AudioFolder, "sfx_error.wav"), SynthesizeDoubleBeep(sr, 210f, 165f, 0.12f, 0.06f, 0.45f), sr);
            WriteWav(Path.Combine(AudioFolder, "sfx_post_ok.wav"), SynthesizeTone(sr, 0.18f, 1020f, 1020f, 0.38f, true), sr);
            WriteWav(Path.Combine(AudioFolder, "sfx_post_fail.wav"), SynthesizeTripleAlarm(sr), sr);
            WriteWav(Path.Combine(AudioFolder, "sfx_victory.wav"), SynthesizeVictoryChord(sr), sr);
            WriteWav(Path.Combine(AudioFolder, "loop_fans.wav"), SynthesizeFanLoop(sr, 2.0f), sr);

            AssetDatabase.Refresh();
            Debug.Log("[ProjectSetupTool] Сгенерировано 8 звуковых файлов в Assets/Resources/Audio/");
        }

        [MenuItem("PCBuilder/3. Создать и настроить сцены", false, 22)]
        public static void CreateAndConfigureScenes()
        {
            Directory.CreateDirectory(ScenesFolder);

            string mainMenuPath = $"{ScenesFolder}/MainMenu.unity";
            string builderPath = $"{ScenesFolder}/Builder.unity";

            // 1. Сцена MainMenu
            Scene menuScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera(new Color(0.06f, 0.08f, 0.13f, 1f));
            CreateInputEventSystem();
            new GameObject("AudioManager").AddComponent<AudioManager>();
            new GameObject("MainMenuController").AddComponent<MainMenuController>();
            EditorSceneManager.SaveScene(menuScene, mainMenuPath);

            // 2. Сцена Builder
            Scene builderScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera(new Color(0.06f, 0.08f, 0.13f, 1f));
            CreateInputEventSystem();
            new GameObject("BuildManager").AddComponent<BuildManager>();
            new GameObject("BuilderUIController").AddComponent<BuilderUIController>();
            EditorSceneManager.SaveScene(builderScene, builderPath);

            // Прописываем обе сцены в Build Settings
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(mainMenuPath, true),
                new EditorBuildSettingsScene(builderPath, true)
            };

            // Открываем MainMenu как стартовую
            EditorSceneManager.OpenScene(mainMenuPath);
            Debug.Log("[ProjectSetupTool] Сцены MainMenu и Builder созданы и добавлены в Build Settings.");
        }

        private static void CreateCamera(Color bgColor)
        {
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = bgColor;
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            camGo.AddComponent<AudioListener>();
        }

        private static void CreateInputEventSystem()
        {
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            InputSystemUIInputModule uiModule = esGo.AddComponent<InputSystemUIInputModule>();
            uiModule.AssignDefaultActions();
        }

        // ==================== ГЕНЕРАЦИЯ СПРАЙТОВ ====================

        private static void SaveCaseSprite(string name, Color body, Color accent, int w, int h)
        {
            Texture2D tex = NewTex(w, h, Color.clear);
            // Внешняя рама корпуса
            FillRect(tex, 12, 16, w - 24, h - 28, body);
            DrawBorder(tex, 12, 16, w - 24, h - 28, 6, Lighten(body, 0.18f));
            // Ножки снизу
            FillRect(tex, 42, 4, 52, 14, Hex("#0F172A"));
            FillRect(tex, w - 94, 4, 52, 14, Hex("#0F172A"));
            // Внутренний вырез (интерьер)
            FillRect(tex, 26, 30, w - 108, h - 56, Hex("#0B101B"));
            // Кожух БП снизу
            FillRect(tex, 26, 30, w - 108, 84, Hex("#131B2A"));
            DrawBorder(tex, 26, 30, w - 108, 84, 2, Hex("#273449"));
            // Перфорированная передняя панель справа
            FillRect(tex, w - 76, 30, 50, h - 56, Hex("#101724"));
            for (int y = 44; y < h - 40; y += 14)
            {
                FillRect(tex, w - 68, y, 34, 6, Hex("#1E293B"));
            }
            // Акцентная полоса спереди
            FillRect(tex, w - 22, 30, 6, h - 56, accent);
            // Задние заглушки PCIe слева
            for (int y = 132; y < 210; y += 14)
            {
                FillRect(tex, 18, y, 10, 8, Hex("#334155"));
            }
            SavePng(tex, name);
        }

        private static void SaveMotherboardSprite(string name, Color pcb, Color accent, bool hasM2)
        {
            int w = 320, h = 340;
            Texture2D tex = NewTex(w, h, Color.clear);
            FillRect(tex, 6, 6, w - 12, h - 12, pcb);
            DrawBorder(tex, 6, 6, w - 12, h - 12, 4, Lighten(pcb, 0.2f));

            // Радиаторы VRM сверху и слева
            FillRect(tex, 18, h - 98, 34, 78, Hex("#1F2937"));
            FillRect(tex, 66, h - 42, 120, 26, Hex("#1F2937"));
            FillRect(tex, 22, h - 92, 6, 66, accent);

            // Сокет CPU
            FillRect(tex, 84, h - 154, 84, 84, Hex("#334155"));
            DrawBorder(tex, 84, h - 154, 84, 84, 3, Hex("#94A3B8"));
            FillRect(tex, 98, h - 140, 56, 56, Hex("#0F172A"));

            // 4 слота ОЗУ справа
            for (int i = 0; i < 4; i++)
            {
                int x = 205 + i * 16;
                FillRect(tex, x, h - 175, 9, 130, i % 2 == 0 ? Hex("#1E293B") : accent);
            }

            // Слоты PCIe снизу
            FillRect(tex, 32, 92, 200, 14, Hex("#94A3B8"));
            FillRect(tex, 36, 95, 192, 8, Hex("#0F172A"));
            FillRect(tex, 32, 56, 150, 10, Hex("#334155"));

            // Слот M.2
            if (hasM2)
            {
                FillRect(tex, 84, 126, 118, 22, Hex("#1E293B"));
                DrawBorder(tex, 84, 126, 118, 22, 2, accent);
            }

            // Чипсет радиатор внизу справа
            FillRect(tex, 214, 34, 78, 72, Hex("#1E293B"));
            DrawBorder(tex, 214, 34, 78, 72, 2, accent);
            FillRect(tex, 226, 64, 54, 10, accent);

            // Дорожки на текстолите
            for (int i = 0; i < 6; i++)
            {
                FillRect(tex, 54, 160 + i * 14, 24, 2, Lighten(pcb, 0.14f));
            }
            SavePng(tex, name);
        }

        private static void SaveCpuSprite(string name, Color substrate, Color accent)
        {
            int s = 160;
            Texture2D tex = NewTex(s, s, Color.clear);
            // Зелёный/синий текстолит
            FillRect(tex, 12, 12, s - 24, s - 24, substrate);
            DrawBorder(tex, 12, 12, s - 24, s - 24, 3, Hex("#D97706"));
            // Металлическая крышка IHS
            FillRect(tex, 26, 26, s - 52, s - 52, Hex("#CBD5E1"));
            DrawBorder(tex, 26, 26, s - 52, s - 52, 4, Hex("#94A3B8"));
            // Внутренний акцентный знак
            FillRect(tex, 44, 68, s - 88, 24, accent);
            // Золотой треугольник ключа в углу
            FillRect(tex, 16, 16, 14, 14, Hex("#FACC15"));
            SavePng(tex, name);
        }

        private static void SaveCoolerSprite(string name, Color body, Color accent, bool isTower)
        {
            int s = 180;
            Texture2D tex = NewTex(s, s, Color.clear);
            if (isTower)
            {
                // Рёбра радиатора
                FillRect(tex, 16, 14, s - 32, s - 28, Hex("#475569"));
                for (int y = 20; y < s - 20; y += 9)
                {
                    FillRect(tex, 18, y, s - 36, 4, Hex("#94A3B8"));
                }
                // Верхняя декоративная крышка с рамкой вентилятора
                FillRect(tex, 26, 26, s - 52, s - 52, body);
                DrawBorder(tex, 26, 26, s - 52, s - 52, 4, accent);
                // Тепловые трубки сверху
                for (int i = 0; i < 4; i++)
                {
                    FillCircle(tex, 46 + i * 29, s - 22, 6, Hex("#D97706"));
                }
            }
            else
            {
                FillCircle(tex, s / 2, s / 2, 74, Hex("#475569"));
                FillCircle(tex, s / 2, s / 2, 62, body);
                DrawCircleRing(tex, s / 2, s / 2, 62, 66, accent);
            }
            // Внутренний круг под вращающуюся крыльчатку
            FillCircle(tex, s / 2, s / 2, 48, Hex("#0F172A"));
            SavePng(tex, name);
        }

        private static void SaveRamSprite(string name, Color body, Color accent)
        {
            int w = 110, h = 220;
            Texture2D tex = NewTex(w, h, Color.clear);
            // Две планки ОЗУ рядом
            for (int stick = 0; stick < 2; stick++)
            {
                int x = 14 + stick * 46;
                FillRect(tex, x, 14, 36, h - 28, body);
                DrawBorder(tex, x, 14, 36, h - 28, 2, Hex("#334155"));
                // Полоса подсветки сверху/сбоку
                FillRect(tex, x + 4, 24, 6, h - 48, accent);
                // Рельеф радиатора
                for (int y = 34; y < h - 34; y += 22)
                {
                    FillRect(tex, x + 14, y, 16, 10, Lighten(body, 0.12f));
                }
                // Золотые контакты сбоку
                FillRect(tex, x, 22, 4, h - 44, Hex("#EAB308"));
            }
            SavePng(tex, name);
        }

        private static void SaveGpuSprite(string name, Color shroud, Color accent, int fansCount)
        {
            int w = 360, h = 116;
            Texture2D tex = NewTex(w, h, Color.clear);
            // Основной кожух видеокарты
            FillRect(tex, 10, 14, w - 20, h - 24, shroud);
            DrawBorder(tex, 10, 14, w - 20, h - 24, 4, Lighten(shroud, 0.2f));
            // Металлическая планка разъёмов слева
            FillRect(tex, 4, 8, 12, h - 12, Hex("#94A3B8"));
            // Акцентная полоса подсветки сверху
            FillRect(tex, 24, h - 22, w - 48, 7, accent);
            // Разъём PCIe сверху/снизу
            FillRect(tex, 36, h - 12, 110, 8, Hex("#EAB308"));
            // Посадочные кольца под вентиляторы
            int step = (w - 80) / fansCount;
            for (int i = 0; i < fansCount; i++)
            {
                int cx = 56 + step / 2 + i * step;
                FillCircle(tex, cx, h / 2 - 2, 34, Hex("#0B101B"));
                DrawCircleRing(tex, cx, h / 2 - 2, 32, 36, accent);
            }
            SavePng(tex, name);
        }

        private static void SaveSsdSprite(string name, Color body, Color accent, bool isM2)
        {
            int w = 220, h = 92;
            Texture2D tex = NewTex(w, h, Color.clear);
            if (isM2)
            {
                FillRect(tex, 14, 24, w - 28, 44, body);
                DrawBorder(tex, 14, 24, w - 28, 44, 2, accent);
                // Контакты M.2 слева
                FillRect(tex, 8, 28, 10, 36, Hex("#EAB308"));
                // Контроллер и чипы NAND
                FillRect(tex, 34, 32, 34, 28, Hex("#0F172A"));
                FillRect(tex, 80, 32, 44, 28, Hex("#1E293B"));
                FillRect(tex, 134, 32, 44, 28, Hex("#1E293B"));
                FillRect(tex, 34, 58, 144, 4, accent);
            }
            else
            {
                FillRect(tex, 20, 10, w - 40, h - 20, body);
                DrawBorder(tex, 20, 10, w - 40, h - 20, 3, Hex("#64748B"));
                FillRect(tex, 34, 24, w - 68, h - 48, Hex("#111827"));
                FillRect(tex, 34, h - 32, w - 68, 8, accent);
            }
            SavePng(tex, name);
        }

        private static void SavePsuSprite(string name, Color body, Color accent)
        {
            int w = 220, h = 128;
            Texture2D tex = NewTex(w, h, Color.clear);
            FillRect(tex, 8, 8, w - 16, h - 16, body);
            DrawBorder(tex, 8, 8, w - 16, h - 16, 4, Lighten(body, 0.16f));
            // Решётка вентилятора
            FillCircle(tex, 74, h / 2, 40, Hex("#0B101B"));
            DrawCircleRing(tex, 74, h / 2, 38, 42, Hex("#475569"));
            DrawCircleRing(tex, 74, h / 2, 22, 25, Hex("#334155"));
            // Этикетка мощности справа
            FillRect(tex, 128, 26, 72, h - 52, Hex("#0F172A"));
            DrawBorder(tex, 128, 26, 72, h - 52, 2, accent);
            FillRect(tex, 136, h / 2 - 6, 56, 12, accent);
            SavePng(tex, name);
        }

        private static void SaveFanBladeSprite(string name, Color bladeColor, Color hubColor)
        {
            int s = 128;
            Texture2D tex = NewTex(s, s, Color.clear);
            float cx = s * 0.5f;
            float cy = s * 0.5f;
            int blades = 7;

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r < 14f)
                    {
                        tex.SetPixel(x, y, hubColor);
                    }
                    else if (r <= 58f)
                    {
                        float angle = Mathf.Atan2(dy, dx) + r * 0.028f;
                        float sector = Mathf.Sin(angle * blades);
                        if (sector > 0.18f)
                        {
                            Color c = bladeColor;
                            c.a = Mathf.Lerp(0.95f, 0.72f, (r - 14f) / 44f);
                            tex.SetPixel(x, y, c);
                        }
                    }
                }
            }
            DrawCircleRing(tex, s / 2, s / 2, 57, 61, new Color(hubColor.r, hubColor.g, hubColor.b, 0.5f));
            tex.Apply();
            SavePng(tex, name);
        }

        private static Texture2D NewTex(int w, int h, Color fill)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[w * h];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = fill;
            tex.SetPixels(pixels);
            return tex;
        }

        private static void FillRect(Texture2D tex, int x0, int y0, int w, int h, Color c)
        {
            int xMax = Mathf.Min(tex.width, x0 + w);
            int yMax = Mathf.Min(tex.height, y0 + h);
            for (int y = Mathf.Max(0, y0); y < yMax; y++)
            {
                for (int x = Mathf.Max(0, x0); x < xMax; x++)
                {
                    tex.SetPixel(x, y, c);
                }
            }
        }

        private static void DrawBorder(Texture2D tex, int x0, int y0, int w, int h, int t, Color c)
        {
            FillRect(tex, x0, y0, w, t, c);
            FillRect(tex, x0, y0 + h - t, w, t, c);
            FillRect(tex, x0, y0, t, h, c);
            FillRect(tex, x0 + w - t, y0, t, h, c);
        }

        private static void FillCircle(Texture2D tex, int cx, int cy, int r, Color c)
        {
            int r2 = r * r;
            for (int y = Mathf.Max(0, cy - r); y <= Mathf.Min(tex.height - 1, cy + r); y++)
            {
                for (int x = Mathf.Max(0, cx - r); x <= Mathf.Min(tex.width - 1, cx + r); x++)
                {
                    int dx = x - cx;
                    int dy = y - cy;
                    if (dx * dx + dy * dy <= r2)
                    {
                        tex.SetPixel(x, y, c);
                    }
                }
            }
        }

        private static void DrawCircleRing(Texture2D tex, int cx, int cy, int rInner, int rOuter, Color c)
        {
            int rIn2 = rInner * rInner;
            int rOut2 = rOuter * rOuter;
            for (int y = Mathf.Max(0, cy - rOuter); y <= Mathf.Min(tex.height - 1, cy + rOuter); y++)
            {
                for (int x = Mathf.Max(0, cx - rOuter); x <= Mathf.Min(tex.width - 1, cx + rOuter); x++)
                {
                    int dx = x - cx;
                    int dy = y - cy;
                    int d2 = dx * dx + dy * dy;
                    if (d2 >= rIn2 && d2 <= rOut2)
                    {
                        tex.SetPixel(x, y, c);
                    }
                }
            }
        }

        private static void SavePng(Texture2D tex, string fileName)
        {
            tex.Apply();
            byte[] png = tex.EncodeToPNG();
            File.WriteAllBytes(Path.Combine(SpritesFolder, fileName + ".png"), png);
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.white;
        }

        private static Color Lighten(Color c, float amount)
        {
            return new Color(Mathf.Clamp01(c.r + amount), Mathf.Clamp01(c.g + amount), Mathf.Clamp01(c.b + amount), c.a);
        }

        // ==================== СИНТЕЗ WAV-ЗВУКОВ ====================

        private static float[] SynthesizeTone(int sr, float duration, float fStart, float fEnd, float amp, bool squareMix)
        {
            int n = Mathf.RoundToInt(sr * duration);
            float[] samples = new float[n];
            double phase = 0.0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float freq = Mathf.Lerp(fStart, fEnd, t);
                phase += 2.0 * Math.PI * freq / sr;
                float env = Mathf.Sin(Mathf.Min(1f, t * 14f) * Mathf.PI * 0.5f) * (1f - t);
                float val = (float)Math.Sin(phase);
                if (squareMix) val = val * 0.7f + Mathf.Sign(val) * 0.3f;
                samples[i] = val * amp * env;
            }
            return samples;
        }

        private static float[] SynthesizeClickLatch(int sr)
        {
            int n = Mathf.RoundToInt(sr * 0.14f);
            float[] s = new float[n];
            System.Random rnd = new System.Random(42);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / sr;
                float click1 = t < 0.025f ? Mathf.Exp(-t * 180f) * ((float)rnd.NextDouble() * 2f - 1f) * 0.55f : 0f;
                float click2 = (t >= 0.045f && t < 0.13f)
                    ? Mathf.Exp(-(t - 0.045f) * 45f) * Mathf.Sin(2f * Mathf.PI * 640f * (t - 0.045f)) * 0.45f
                    : 0f;
                s[i] = click1 + click2;
            }
            return s;
        }

        private static float[] SynthesizeDoubleBeep(int sr, float f1, float f2, float beepDur, float gapDur, float amp)
        {
            int nBeep = Mathf.RoundToInt(sr * beepDur);
            int nGap = Mathf.RoundToInt(sr * gapDur);
            float[] outBuf = new float[nBeep * 2 + nGap];
            float[] b1 = SynthesizeTone(sr, beepDur, f1, f1 * 0.9f, amp, true);
            float[] b2 = SynthesizeTone(sr, beepDur, f2, f2 * 0.85f, amp, true);
            Array.Copy(b1, 0, outBuf, 0, nBeep);
            Array.Copy(b2, 0, outBuf, nBeep + nGap, nBeep);
            return outBuf;
        }

        private static float[] SynthesizeTripleAlarm(int sr)
        {
            int nBeep = Mathf.RoundToInt(sr * 0.11f);
            int nGap = Mathf.RoundToInt(sr * 0.07f);
            float[] outBuf = new float[nBeep * 3 + nGap * 2];
            float[] beep = SynthesizeTone(sr, 0.11f, 520f, 480f, 0.42f, true);
            for (int k = 0; k < 3; k++)
            {
                Array.Copy(beep, 0, outBuf, k * (nBeep + nGap), nBeep);
            }
            return outBuf;
        }

        private static float[] SynthesizeVictoryChord(int sr)
        {
            float[] freqs = { 523.25f, 659.25f, 783.99f, 1046.50f };
            float noteDur = 0.13f;
            int step = Mathf.RoundToInt(sr * 0.09f);
            int total = step * freqs.Length + Mathf.RoundToInt(sr * 0.35f);
            float[] buf = new float[total];
            for (int k = 0; k < freqs.Length; k++)
            {
                float dur = (k == freqs.Length - 1) ? 0.36f : noteDur;
                float[] tone = SynthesizeTone(sr, dur, freqs[k], freqs[k], 0.32f, false);
                int offset = k * step;
                for (int i = 0; i < tone.Length && offset + i < buf.Length; i++)
                {
                    buf[offset + i] = Mathf.Clamp(buf[offset + i] + tone[i], -0.95f, 0.95f);
                }
            }
            return buf;
        }

        private static float[] SynthesizeFanLoop(int sr, float duration)
        {
            int n = Mathf.RoundToInt(sr * duration);
            float[] buf = new float[n];
            System.Random rnd = new System.Random(108);
            float lowPass = 0f;
            for (int i = 0; i < n; i++)
            {
                float white = (float)(rnd.NextDouble() * 2.0 - 1.0);
                lowPass = lowPass * 0.92f + white * 0.08f;
                float hum = Mathf.Sin(2f * Mathf.PI * 92f * i / sr) * 0.06f
                          + Mathf.Sin(2f * Mathf.PI * 184f * i / sr) * 0.03f;
                buf[i] = (lowPass * 0.35f + hum) * 0.65f;
            }
            // Плавный кроссфейд стыка для бесшовного цикла
            int fade = sr / 10;
            for (int i = 0; i < fade; i++)
            {
                float alpha = (float)i / fade;
                buf[i] = Mathf.Lerp(buf[n - fade + i], buf[i], alpha);
            }
            return buf;
        }

        private static void WriteWav(string filePath, float[] samples, int sampleRate)
        {
            using (FileStream fs = new FileStream(filePath, FileMode.Create))
            using (BinaryWriter bw = new BinaryWriter(fs))
            {
                int dataBytes = samples.Length * 2;
                bw.Write(new[] { 'R', 'I', 'F', 'F' });
                bw.Write(36 + dataBytes);
                bw.Write(new[] { 'W', 'A', 'V', 'E' });
                bw.Write(new[] { 'f', 'm', 't', ' ' });
                bw.Write(16);
                bw.Write((short)1); // PCM
                bw.Write((short)1); // Mono
                bw.Write(sampleRate);
                bw.Write(sampleRate * 2);
                bw.Write((short)2);
                bw.Write((short)16);
                bw.Write(new[] { 'd', 'a', 't', 'a' });
                bw.Write(dataBytes);

                for (int i = 0; i < samples.Length; i++)
                {
                    short pcm = (short)Mathf.RoundToInt(Mathf.Clamp(samples[i], -1f, 1f) * 32767f);
                    bw.Write(pcm);
                }
            }
        }
    }
}
#endif
