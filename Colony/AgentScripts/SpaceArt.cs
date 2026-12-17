// 우주 그림과 엔진 소리를 만든다(6단계: 우주가 보이는 수송선, 인트로·강하 장면). 외부 그림 없이 코드로 그린다.
// 씨앗을 고정해 다시 돌려도 같은 그림이 나온다.
//   Starfield.png     2048×1024 등장방형 별 하늘(짙은 남색, 별 약 2500개, 옅은 성운)
//   PlanetSurface.png 1024×512 등장방형 분홍빛 붉은 바위 행성(3차원 잡음이라 이음매가 없다)
//   PlanetGlow.png    1024×512 초록 둥지 빛 무리(행성 셰이더의 빛남 지도)
//   PlanetDisc.png    1024×1024 투명 배경의 행성 원반(왼쪽 위에서 빛, 테두리 대기 빛) — 화면(UI)에 쓴다
//   EngineHum.wav     deep_rumble.ogg(gmason, CC0)에서 20초를 잘라 끝 2초를 앞과 겹친, 이음매 없이 도는 소리
// 실행: unity command script run --file AgentScripts/SpaceArt.cs --entry SpaceArt.MakeTextures (그리고 SpaceArt.MakeEngineHum)
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class SpaceArt
{
    const string Folder = "Assets/Game/Art/Space";
    const string AudioFolder = "Assets/Game/Audio/Ambience";
    const int Seed = 20261217;

    public static string MakeTextures()
    {
        Directory.CreateDirectory(Folder);
        var random = new System.Random(Seed);
        var surface = Surface(1024, 512);
        var glow = Glow(1024, 512, random);
        Save(Folder + "/PlanetSurface.png", surface, 1024, 512);
        Save(Folder + "/PlanetGlow.png", glow, 1024, 512);
        Save(Folder + "/Starfield.png", Stars(2048, 1024, random), 2048, 1024);
        Save(Folder + "/PlanetDisc.png", Disc(1024, surface, glow, 1024, 512), 1024, 1024);
        AssetDatabase.Refresh();
        Configure(Folder + "/Starfield.png", true, TextureWrapMode.Repeat, false);
        Configure(Folder + "/PlanetSurface.png", true, TextureWrapMode.Repeat, false);
        Configure(Folder + "/PlanetGlow.png", true, TextureWrapMode.Repeat, false);
        Configure(Folder + "/PlanetDisc.png", true, TextureWrapMode.Clamp, true);
        return "우주 그림 4장: " + Folder;
    }

    // ── 행성 표면 ───────────────────────────────────────────────
    static Color[] Surface(int width, int height)
    {
        var pixels = new Color[width * height];
        var deep = new Color(0.32f, 0.12f, 0.12f);
        var rock = new Color(0.72f, 0.38f, 0.34f);
        var dust = new Color(0.9f, 0.62f, 0.55f);
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            Vector3 p = SpherePoint(x, y, width, height);
            float n = Fbm(p * 2.6f, 7);                              // 큰 땅 모양
            float ridges = 1f - Mathf.Abs(Fbm(p * 9f + Vector3.one * 3f, 5) * 2f - 1f);
            float t = Mathf.Clamp01((n - 0.5f) * 3.2f + 0.5f);       // 대비를 키운다
            Color c = t < 0.5f ? Color.Lerp(deep, rock, t * 2f) : Color.Lerp(rock, dust, (t - 0.5f) * 2f);
            c *= 0.85f + 0.3f * ridges * ridges;
            float bands = Mathf.Abs(p.y);                            // 극지방은 조금 밝게
            c = Color.Lerp(c, dust, Mathf.SmoothStep(0.8f, 1f, bands) * 0.4f);
            c.a = 1f;
            pixels[y * width + x] = c;
        }
        return pixels;
    }

    // 초록 둥지 빛: 무리 7개, 무리마다 작은 점 수십 개(가까울수록 밝게).
    static Color[] Glow(int width, int height, System.Random random)
    {
        var centers = new Vector3[7];
        for (int i = 0; i < centers.Length; i++)
            centers[i] = new Vector3(Rand(random) * 2f - 1f, (Rand(random) * 2f - 1f) * 0.7f, Rand(random) * 2f - 1f).normalized;
        var spots = new System.Collections.Generic.List<(Vector3 at, float size)>();
        foreach (var center in centers)
            for (int i = 0; i < 70; i++)
            {
                // 무리 가운데로 갈수록 빽빽하게: 거리를 제곱해 몰아 둔다.
                var dir = new Vector3(Rand(random) - 0.5f, Rand(random) - 0.5f, Rand(random) - 0.5f).normalized;
                float spread = 0.28f * Rand(random) * Rand(random);
                float radius = 0.004f + Rand(random) * 0.008f;           // 점 하나의 반지름(단위 구 기준)
                spots.Add(((center + dir * spread).normalized, radius));
            }
        var pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            Vector3 p = SpherePoint(x, y, width, height);
            float g = 0f;
            foreach (var (at, radius) in spots)
            {
                float d = (p - at).sqrMagnitude;
                float r2 = radius * radius;
                if (d < r2 * 16f) g += Mathf.Exp(-d / r2) * 0.8f;
            }
            g = Mathf.Clamp01(g);
            pixels[y * width + x] = new Color(g, g, g, 1f);
        }
        return pixels;
    }

    // ── 별 하늘 ────────────────────────────────────────────────
    static Color[] Stars(int width, int height, System.Random random)
    {
        var pixels = new Color[width * height];
        var bottom = new Color(0.012f, 0.014f, 0.035f);
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            Vector3 p = SpherePoint(x, y, width, height);
            float nebula = Mathf.Pow(Mathf.Clamp01(Fbm(p * 2.5f + Vector3.one * 7f, 5) * 1.6f - 0.55f), 2f);
            float tint = Fbm(p * 1.5f + Vector3.one * 11f, 3);
            Color neb = Color.Lerp(new Color(0.18f, 0.08f, 0.3f), new Color(0.05f, 0.14f, 0.3f), tint) * nebula * 0.5f;
            var c = bottom + neb;
            c.a = 1f;
            pixels[y * width + x] = c;
        }
        for (int i = 0; i < 2500; i++)
        {
            int x = random.Next(width), y = random.Next(height);
            float bright = Mathf.Pow(Rand(random), 3f) * 0.9f + 0.1f;
            float hue = Rand(random);
            var star = hue < 0.15f ? new Color(1f, 0.85f, 0.7f) : hue < 0.3f ? new Color(0.75f, 0.85f, 1f) : Color.white;
            int radius = bright > 0.8f ? 2 : bright > 0.5f ? 1 : 0;
            for (int dy = -radius; dy <= radius; dy++)
            for (int dx = -radius; dx <= radius; dx++)
            {
                int px = (x + dx + width) % width, py = Mathf.Clamp(y + dy, 0, height - 1);
                float fall = radius == 0 ? 1f : Mathf.Clamp01(1f - (dx * dx + dy * dy) / (float)(radius * radius + 1));
                var old = pixels[py * width + px];
                var add = star * bright * fall;
                pixels[py * width + px] = new Color(Mathf.Min(1f, old.r + add.r), Mathf.Min(1f, old.g + add.g), Mathf.Min(1f, old.b + add.b), 1f);
            }
        }
        return pixels;
    }

    // ── 화면용 행성 원반 ───────────────────────────────────────
    static Color[] Disc(int size, Color[] surface, Color[] glow, int sw, int sh)
    {
        var pixels = new Color[size * size];
        var light = new Vector3(-0.6f, 0.55f, 0.58f).normalized;    // 왼쪽 위 앞에서
        var atmosphere = new Color(1f, 0.55f, 0.45f);
        var nest = new Color(0.25f, 1f, 0.6f);
        float radius = size * 0.42f;
        float center = size * 0.5f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float nx = (x + 0.5f - center) / radius, ny = (y + 0.5f - center) / radius;
            float r2 = nx * nx + ny * ny;
            Color c = Color.clear;
            if (r2 <= 1f)
            {
                var normal = new Vector3(nx, ny, Mathf.Sqrt(1f - r2));
                var spun = Quaternion.Euler(18f, -35f, 0f) * normal;      // 보이는 면을 조금 돌려 둥지 무리가 보이게
                Vector2 uv = Equirect(spun);
                Color s = Sample(surface, sw, sh, uv);
                float g = Sample(glow, sw, sh, uv).r;
                float lambert = Mathf.Clamp01(Vector3.Dot(normal, light));
                float lit = 0.06f + 0.94f * Mathf.SmoothStep(0f, 1f, lambert);
                float rim = Mathf.Pow(1f - normal.z, 3f);
                c = s * lit + atmosphere * rim * 0.45f * (0.3f + lit) + nest * g * (0.45f + 0.5f * (1f - lit));
                c.a = 1f;
            }
            else if (r2 < 1.12f)                                     // 대기의 옅은 빛 테
            {
                float edge = 1f - (Mathf.Sqrt(r2) - 1f) / (Mathf.Sqrt(1.12f) - 1f);
                var dir = new Vector3(nx, ny, 0f).normalized;
                float side = Mathf.Clamp01(Vector3.Dot(dir, light) * 0.8f + 0.4f);
                c = atmosphere * side;
                c.a = edge * edge * 0.55f * side;
            }
            pixels[y * size + x] = c;
        }
        return pixels;
    }

    // ── 엔진 소리 ──────────────────────────────────────────────
    const float HumSeconds = 20f;
    const float FadeSeconds = 2f;

    public static string MakeEngineHum()
    {
        Directory.CreateDirectory(AudioFolder);
        string source = AudioFolder + "/deep_rumble.ogg";
        var importer = (AudioImporter)AssetImporter.GetAtPath(source);
        if (importer == null) throw new InvalidOperationException("원본 소리가 없다: " + source);
        var settings = importer.defaultSampleSettings;
        settings.loadType = AudioClipLoadType.DecompressOnLoad;
        importer.defaultSampleSettings = settings;
        importer.SaveAndReimport();
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(source);
        int channels = clip.channels, rate = clip.frequency;
        int length = Mathf.RoundToInt(HumSeconds * rate), fade = Mathf.RoundToInt(FadeSeconds * rate);
        int start = Mathf.RoundToInt(20f * rate);                        // 앞의 들어오는 부분을 건너뛴다
        var data = new float[(length + fade) * channels];
        clip.GetData(data, start);
        var loop = new float[length * channels];
        for (int i = 0; i < length; i++)
        for (int c = 0; c < channels; c++)
        {
            float v = data[i * channels + c];
            if (i < fade)                                                  // 끝 2초(그다음 부분)를 앞 2초와 겹친다
            {
                float t = i / (float)fade;
                v = v * t + data[(length + i) * channels + c] * (1f - t);
            }
            loop[i * channels + c] = v;
        }
        string path = AudioFolder + "/EngineHum.wav";
        WriteWav(path, loop, channels, rate);
        AssetDatabase.ImportAsset(path);
        var hum = (AudioImporter)AssetImporter.GetAtPath(path);
        var humSettings = hum.defaultSampleSettings;
        humSettings.loadType = AudioClipLoadType.CompressedInMemory;
        humSettings.compressionFormat = AudioCompressionFormat.Vorbis;
        humSettings.quality = 0.5f;
        hum.defaultSampleSettings = humSettings;
        hum.forceToMono = true;
        hum.SaveAndReimport();
        return $"엔진 소리: {path} ({HumSeconds}초, {rate}Hz)";
    }

    static void WriteWav(string path, float[] samples, int channels, int rate)
    {
        using var stream = new FileStream(path, FileMode.Create);
        using var writer = new BinaryWriter(stream);
        int bytes = samples.Length * 2;
        writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
        writer.Write(36 + bytes);
        writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
        writer.Write(16); writer.Write((short)1); writer.Write((short)channels);
        writer.Write(rate); writer.Write(rate * channels * 2); writer.Write((short)(channels * 2)); writer.Write((short)16);
        writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
        writer.Write(bytes);
        foreach (float s in samples) writer.Write((short)Mathf.RoundToInt(Mathf.Clamp(s, -1f, 1f) * 32767f));
    }

    // ── 도우미 ─────────────────────────────────────────────────
    static Vector3 SpherePoint(int x, int y, int width, int height)
    {
        float lon = (x + 0.5f) / width * Mathf.PI * 2f - Mathf.PI;
        float lat = (y + 0.5f) / height * Mathf.PI - Mathf.PI * 0.5f;
        return new Vector3(Mathf.Cos(lat) * Mathf.Sin(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Cos(lon));
    }

    static Vector2 Equirect(Vector3 p)
    {
        float lon = Mathf.Atan2(p.x, p.z);
        float lat = Mathf.Asin(Mathf.Clamp(p.y, -1f, 1f));
        return new Vector2((lon + Mathf.PI) / (Mathf.PI * 2f), (lat + Mathf.PI * 0.5f) / Mathf.PI);
    }

    static Color Sample(Color[] pixels, int width, int height, Vector2 uv)
    {
        int x = Mathf.Clamp((int)(uv.x * width), 0, width - 1);
        int y = Mathf.Clamp((int)(uv.y * height), 0, height - 1);
        return pixels[y * width + x];
    }

    static float Rand(System.Random random) => (float)random.NextDouble();

    // 3차원 값 잡음(격자 꼭짓점의 해시 값을 부드럽게 섞음)과 여러 층 합.
    static float Fbm(Vector3 p, int octaves)
    {
        float sum = 0f, amp = 0.5f, total = 0f;
        for (int i = 0; i < octaves; i++)
        {
            sum += Noise(p) * amp;
            total += amp;
            p *= 2.03f;
            amp *= 0.5f;
        }
        return sum / total;
    }

    static float Noise(Vector3 p)
    {
        int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y), z = Mathf.FloorToInt(p.z);
        float fx = p.x - x, fy = p.y - y, fz = p.z - z;
        fx = Fade(fx); fy = Fade(fy); fz = Fade(fz);   // 5차 곡선: 격자 줄무늬가 보이지 않게
        float Lerp3(int ox, int oy, int oz) => Hash(x + ox, y + oy, z + oz);
        float x00 = Mathf.Lerp(Lerp3(0, 0, 0), Lerp3(1, 0, 0), fx), x10 = Mathf.Lerp(Lerp3(0, 1, 0), Lerp3(1, 1, 0), fx);
        float x01 = Mathf.Lerp(Lerp3(0, 0, 1), Lerp3(1, 0, 1), fx), x11 = Mathf.Lerp(Lerp3(0, 1, 1), Lerp3(1, 1, 1), fx);
        return Mathf.Lerp(Mathf.Lerp(x00, x10, fy), Mathf.Lerp(x01, x11, fy), fz);
    }

    static float Fade(float t) => t * t * t * (t * (t * 6f - 15f) + 10f);

    static float Hash(int x, int y, int z)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + z * 1274126177 + Seed);
            h = (h ^ (h >> 13)) * 1274126177;
            return (h ^ (h >> 16)) / (float)uint.MaxValue;
        }
    }

    static void Save(string path, Color[] pixels, int width, int height)
    {
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.SetPixels(pixels);
        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
    }

    static void Configure(string path, bool sRGB, TextureWrapMode wrap, bool alpha)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Default;
        importer.sRGBTexture = sRGB;
        importer.wrapMode = wrap;
        importer.alphaIsTransparency = alpha;
        importer.mipmapEnabled = !alpha;
        importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.Compressed;
        importer.SaveAndReimport();
    }
}
