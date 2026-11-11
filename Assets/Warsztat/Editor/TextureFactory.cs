using UnityEditor;
using UnityEngine;

namespace Warsztat.EditorTools
{
    /// <summary>
    /// Generuje proste tekstury proceduralne (beton, cegła, drewno, perforowana płyta, taśma,
    /// pasy ostrzegawcze, niebo, szczotkowany metal) i zapisuje je jako assety projektu.
    /// </summary>
    public static class TextureFactory
    {
        const int Size = 256;

        public static Texture2D Concrete(string dir) => Make(dir, "Beton", (x, y) =>
        {
            float n = Fbm(x * 0.05f, y * 0.05f) * 0.08f + Hash(x, y) * 0.04f;
            bool groove = x % 128 < 2 || y % 128 < 2;
            float v = groove ? 0.30f : 0.47f + n - 0.06f;
            return new Color(v, v, v * 1.02f);
        });

        public static Texture2D Brick(string dir) => Make(dir, "Cegla", (x, y) =>
        {
            int row = y / 32;
            int offset = row % 2 == 0 ? 0 : 32;
            int bx = (x + offset) % 64, by = y % 32;
            bool mortar = bx < 3 || by < 3;
            if (mortar) { float m = 0.72f + Hash(x, y) * 0.05f; return new Color(m, m * 0.97f, m * 0.92f); }
            int brickId = ((x + offset) / 64) * 31 + row * 17;
            float tint = Hash(brickId, row) * 0.12f;
            float n = Fbm(x * 0.12f, y * 0.12f) * 0.08f;
            return new Color(0.62f + tint + n, 0.30f + tint * 0.5f + n, 0.24f + n);
        });

        public static Texture2D Wood(string dir) => Make(dir, "Drewno", (x, y) =>
        {
            int plank = y / 64;
            bool gap = y % 64 < 2;
            if (gap) return new Color(0.25f, 0.16f, 0.09f);
            float grain = Mathf.Sin((x * 0.06f + Fbm(x * 0.02f, y * 0.15f + plank * 7f) * 6f) * 3f) * 0.5f + 0.5f;
            float tone = Hash(plank, 3) * 0.1f;
            return new Color(0.58f + grain * 0.12f + tone, 0.38f + grain * 0.08f + tone * 0.6f, 0.20f + grain * 0.05f);
        });

        public static Texture2D Pegboard(string dir) => Make(dir, "Perforowana", (x, y) =>
        {
            float dx = x % 16 - 8f, dy = y % 16 - 8f;
            bool hole = dx * dx + dy * dy < 6.5f;
            if (hole) return new Color(0.12f, 0.09f, 0.06f);
            float n = Hash(x, y) * 0.04f;
            return new Color(0.72f + n, 0.58f + n, 0.40f + n);
        });

        public static Texture2D Belt(string dir) => Make(dir, "Tasma", (x, y) =>
        {
            bool rib = y % 32 < 5;
            float n = Hash(x, y) * 0.04f;
            float v = rib ? 0.28f : 0.13f;
            return new Color(v + n, v + n, v + n);
        });

        public static Texture2D Hazard(string dir) => Make(dir, "Ostrzezenie", (x, y) =>
        {
            bool yellow = ((x + y) / 32) % 2 == 0;
            float n = Hash(x, y) * 0.05f;
            return yellow ? new Color(0.95f - n, 0.75f - n, 0.1f) : new Color(0.08f + n, 0.08f + n, 0.08f + n);
        });

        public static Texture2D Sky(string dir) => Make(dir, "Niebo", (x, y) =>
        {
            float t = y / (float)Size;
            Color sky = Color.Lerp(new Color(0.85f, 0.92f, 1f), new Color(0.35f, 0.6f, 0.95f), t);
            float cloud = Mathf.Clamp01((Fbm(x * 0.025f, y * 0.05f) - 0.55f) * 4f) * (1f - t * 0.5f);
            Color c = Color.Lerp(sky, Color.white, cloud);
            if (y < 40) c = Color.Lerp(new Color(0.35f, 0.55f, 0.3f), c, y / 40f); // linia drzew
            return c;
        });

        public static Texture2D Metal(string dir) => Make(dir, "Metal", (x, y) =>
        {
            float streak = Fbm(x * 0.01f, y * 0.6f) * 0.12f;
            float v = 0.62f + streak + Hash(x, y) * 0.03f;
            return new Color(v, v * 1.01f, v * 1.04f);
        });

        // ───────────────────────── pomocnicze ─────────────────────────

        static Texture2D Make(string dir, string name, System.Func<int, int, Color> pixel)
        {
            string path = $"{dir}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) return existing;

            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true) { name = name };
            var px = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    px[y * Size + x] = pixel(x, y);
            tex.SetPixels(px);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            tex.anisoLevel = 4;
            tex.Apply(true);
            AssetDatabase.CreateAsset(tex, path);
            return tex;
        }

        static float Hash(int x, int y)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }

        // szum wartości z interpolacją, powtarzalny co 256 px (bezszwowe kafelkowanie)
        static float ValueNoise(float x, float y, int period)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            float u = fx * fx * (3f - 2f * fx), v = fy * fy * (3f - 2f * fy);
            int Wrap(int a) => ((a % period) + period) % period;
            float a00 = Hash(Wrap(x0), Wrap(y0)), a10 = Hash(Wrap(x0 + 1), Wrap(y0));
            float a01 = Hash(Wrap(x0), Wrap(y0 + 1)), a11 = Hash(Wrap(x0 + 1), Wrap(y0 + 1));
            return Mathf.Lerp(Mathf.Lerp(a00, a10, u), Mathf.Lerp(a01, a11, u), v);
        }

        static float Fbm(float x, float y)
        {
            float sum = 0f, amp = 0.5f, freq = 1f;
            for (int i = 0; i < 4; i++)
            {
                int period = Mathf.Max(1, Mathf.RoundToInt(Size * 0.05f * freq));
                sum += ValueNoise(x * freq, y * freq, period) * amp;
                amp *= 0.5f;
                freq *= 2f;
            }
            return sum;
        }
    }
}
