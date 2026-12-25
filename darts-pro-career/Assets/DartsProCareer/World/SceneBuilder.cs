using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DartsProCareer
{
    public class SceneRefs
    {
        public Camera camera;
        public Transform boardDartsRoot;
        public GameObject handDart;
        public Transform targetRing, aimRing;
        public Material ledMaterial;
        public Light keyLight;
        public Transform opponent;
        public Transform referee;
    }

    public static class MaterialFactory
    {
        static Shader litShader;
        public static Material Lit(Color color, float roughness = 0.75f, float metallic = 0f, Texture texture = null, Color? emission = null, float emissionIntensity = 0f, Texture normalMap = null, float bumpScale = 0.6f)
        {
            if (litShader == null)
                litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var material = new Material(litShader);
            material.color = color;
            if (texture != null) material.mainTexture = texture;
            if (normalMap != null && material.HasProperty("_BumpMap"))
            {
                material.SetTexture("_BumpMap", normalMap);
                if (material.HasProperty("_BumpScale")) material.SetFloat("_BumpScale", bumpScale);
                material.EnableKeyword("_NORMALMAP");
            }
            if (material.HasProperty("_Roughness")) material.SetFloat("_Roughness", roughness);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 1f - roughness);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (emission.HasValue)
            {
                material.EnableKeyword("_EMISSION");
                if (material.HasProperty("_EmissionColor"))
                    material.SetColor("_EmissionColor", emission.Value * emissionIntensity);
            }
            return material;
        }
        public static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.white;
        }
    }

    public static class TextureFactory
    {
        public static Texture2D Wood(int width, int height, Color baseColor, int planks, int seed)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true);
            var rng = new System.Random(seed);
            var pixels = new Color[width * height];
            float[] plankShade = new float[planks];
            for (int i = 0; i < planks; i++) plankShade[i] = 0.82f + (float)rng.NextDouble() * 0.36f;
            for (int y = 0; y < height; y++)
            {
                int plank = Mathf.Clamp(y * planks / height, 0, planks - 1);
                for (int x = 0; x < width; x++)
                {
                    float grain = Mathf.Sin((y + Mathf.Sin(x * 0.018f + plank * 2.7f) * 3f) * 0.55f) * 0.05f
                                + Mathf.Sin(x * 0.006f + y * 0.11f) * 0.025f;
                    float noise = ((x * 73856093 ^ y * 19349663 ^ seed) & 255) / 255f * 0.055f;
                    Color c = baseColor * (plankShade[plank] + grain + noise);
                    if (y % (height / planks) < 3) c *= 0.38f;
                    pixels[y * width + x] = c;
                }
            }
            texture.SetPixels(pixels); texture.Apply(true);
            texture.wrapMode = TextureWrapMode.Repeat;
            texture.anisoLevel = 8;
            return texture;
        }

        // Tangent-space normal map from a value-noise height field. Gives
        // sisal/wood/leather real light response instead of a flat print.
        public static Texture2D NoiseNormal(int size, int seed, float strength = 2.2f, int cells = 96)
        {
            var height = new float[size * size];
            var rng = new System.Random(seed);
            var grid = new float[(cells + 1) * (cells + 1)];
            for (int i = 0; i < grid.Length; i++) grid[i] = (float)rng.NextDouble();
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float gx = x / (float)size * cells, gy = y / (float)size * cells;
                int x0 = Mathf.Min((int)gx, cells - 1), y0 = Mathf.Min((int)gy, cells - 1);
                float fx = gx - x0, fy = gy - y0;
                fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
                float a = grid[y0 * (cells + 1) + x0], b = grid[y0 * (cells + 1) + x0 + 1];
                float c = grid[(y0 + 1) * (cells + 1) + x0], d = grid[(y0 + 1) * (cells + 1) + x0 + 1];
                height[y * size + x] = Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float hl = height[y * size + (x + size - 1) % size];
                float hr = height[y * size + (x + 1) % size];
                float hd = height[((y + size - 1) % size) * size + x];
                float hu = height[((y + 1) % size) * size + x];
                var n = new Vector3((hl - hr) * strength, (hd - hu) * strength, 1f).normalized;
                pixels[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
            }
            texture.SetPixels(pixels); texture.Apply(true);
            texture.wrapMode = TextureWrapMode.Repeat;
            texture.anisoLevel = 8;
            return texture;
        }


        // Compact 5x7 bitmap font for procedural signage / branding textures.
        static readonly Dictionary<char,string[]> Font5x7 = new Dictionary<char,string[]> {
            {'A',new[]{"01110","10001","10001","11111","10001","10001","10001"}},
            {'B',new[]{"11110","10001","10001","11110","10001","10001","11110"}},
            {'C',new[]{"01110","10001","10000","10000","10000","10001","01110"}},
            {'D',new[]{"11100","10010","10001","10001","10001","10010","11100"}},
            {'E',new[]{"11111","10000","10000","11110","10000","10000","11111"}},
            {'F',new[]{"11111","10000","10000","11110","10000","10000","10000"}},
            {'G',new[]{"01110","10001","10000","10111","10001","10001","01111"}},
            {'H',new[]{"10001","10001","10001","11111","10001","10001","10001"}},
            {'I',new[]{"01110","00100","00100","00100","00100","00100","01110"}},
            {'J',new[]{"00111","00010","00010","00010","00010","10010","01100"}},
            {'K',new[]{"10001","10010","10100","11000","10100","10010","10001"}},
            {'L',new[]{"10000","10000","10000","10000","10000","10000","11111"}},
            {'M',new[]{"10001","11011","10101","10101","10001","10001","10001"}},
            {'N',new[]{"10001","11001","10101","10011","10001","10001","10001"}},
            {'O',new[]{"01110","10001","10001","10001","10001","10001","01110"}},
            {'P',new[]{"11110","10001","10001","11110","10000","10000","10000"}},
            {'Q',new[]{"01110","10001","10001","10001","10101","10010","01101"}},
            {'R',new[]{"11110","10001","10001","11110","10100","10010","10001"}},
            {'S',new[]{"01111","10000","10000","01110","00001","00001","11110"}},
            {'T',new[]{"11111","00100","00100","00100","00100","00100","00100"}},
            {'U',new[]{"10001","10001","10001","10001","10001","10001","01110"}},
            {'V',new[]{"10001","10001","10001","10001","10001","01010","00100"}},
            {'W',new[]{"10001","10001","10001","10101","10101","11011","10001"}},
            {'X',new[]{"10001","01010","00100","00100","00100","01010","10001"}},
            {'Y',new[]{"10001","01010","00100","00100","00100","00100","00100"}},
            {'Z',new[]{"11111","00001","00010","00100","01000","10000","11111"}},
            {'0',new[]{"01110","10001","10011","10101","11001","10001","01110"}},
            {'1',new[]{"00100","01100","00100","00100","00100","00100","01110"}},
            {'2',new[]{"01110","10001","00001","00110","01000","10000","11111"}},
            {'3',new[]{"11111","00010","00100","00010","00001","10001","01110"}},
            {'4',new[]{"00010","00110","01010","10010","11111","00010","00010"}},
            {'5',new[]{"11111","10000","11110","00001","00001","10001","01110"}},
            {'6',new[]{"00110","01000","10000","11110","10001","10001","01110"}},
            {'7',new[]{"11111","00001","00010","00100","01000","01000","01000"}},
            {'8',new[]{"01110","10001","10001","01110","10001","10001","01110"}},
            {'9',new[]{"01110","10001","10001","01111","00001","00010","01100"}},
            {'-',new[]{"00000","00000","00000","01110","00000","00000","00000"}},
            {'.',new[]{"00000","00000","00000","00000","00000","01100","01100"}},
            {' ',new[]{"00000","00000","00000","00000","00000","00000","00000"}}
        };

        static void DrawText(Color[] px, int w, int h, string text, int cx, int cy, int cell, Color color, bool bold = false)
        {
            int tw = text.Length * 6 * cell - cell;
            for (int ci = 0; ci < text.Length; ci++)
            {
                if (!Font5x7.TryGetValue(char.ToUpperInvariant(text[ci]), out var glyph)) continue;
                for (int gy = 0; gy < 7; gy++)
                for (int gx = 0; gx < 5; gx++)
                {
                    if (glyph[gy][gx] != '1') continue;
                    int extra = bold ? Mathf.Max(1, cell / 3) : 0;
                    for (int py = 0; py < cell + extra; py++)
                    for (int px2 = 0; px2 < cell + extra; px2++)
                    {
                        int ix = cx - tw / 2 + ci * 6 * cell + gx * cell + px2;
                        int iy = cy + (3 - gy) * cell + py - cell / 2;
                        if (ix >= 0 && ix < w && iy >= 0 && iy < h) px[iy * w + ix] = color;
                    }
                }
            }
        }

        static void FillRect(Color[] px, int w, int h, int x0, int y0, int x1, int y1, Color c)
        {
            for (int y = Mathf.Max(0,y0); y < Mathf.Min(h,y1); y++)
            for (int x = Mathf.Max(0,x0); x < Mathf.Min(w,x1); x++) px[y*w+x] = c;
        }

        static Texture2D MakeTex(Color[] px, int w, int h, bool repeat = false)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.SetPixels(px); t.Apply(false);
            t.anisoLevel = 8; t.filterMode = FilterMode.Bilinear;
            t.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            return t;
        }

        // Championship LED banner above the board (fictional branding).
        public static Texture2D Banner()
        {
            const int w = 2048, h = 512;
            var px = new Color[w*h];
            Color navy = new Color(0.015f,0.03f,0.09f), navy2 = new Color(0.05f,0.10f,0.26f);
            Color red = new Color(0.82f,0.07f,0.13f), gold = new Color(1f,0.74f,0.20f);
            Color white = new Color(0.97f,0.98f,1f);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float t = x / (float)w;
                Color c = Color.Lerp(navy, navy2, Mathf.Sin(t * Mathf.PI));
                // LED dot grid
                if ((x % 8 == 0) && (y % 8 == 0)) c *= 0.82f;
                px[y*w+x] = c;
            }
            FillRect(px,w,h,0,h-26,w,h,gold);
            FillRect(px,w,h,0,0,w,26,red);
            FillRect(px,w,h,0,26,w,34,gold);
            // side chevrons
            for (int i = 0; i < 3; i++)
            {
                FillRect(px,w,h,36+i*46,120,64+i*46,392,i==1?gold:red);
                FillRect(px,w,h,w-64-i*46,120,w-36-i*46,392,i==1?gold:red);
            }
            DrawText(px,w,h,"DARTS PRO CAREER",w/2,318,15,white,true);
            DrawText(px,w,h,"MISTRZOSTWA - PRO SERIES",w/2,150,10,gold,true);
            return MakeTex(px,w,h);
        }

        // Side LED screen: score / branding panel.
        public static Texture2D LedPanel(bool left)
        {
            const int w = 1024, h = 640;
            var px = new Color[w*h];
            Color bg = left ? new Color(0.01f,0.05f,0.14f) : new Color(0.10f,0.02f,0.03f);
            Color gold = new Color(1f,0.74f,0.20f), white = new Color(0.97f,0.98f,1f);
            Color red = new Color(0.85f,0.08f,0.14f);
            for (int i = 0; i < px.Length; i++) px[i] = bg;
            FillRect(px,w,h,0,h-18,w,h,gold); FillRect(px,w,h,0,0,w,18,red);
            DrawText(px,w,h,left ? "501" : "PRO",w/2,430,26,white,true);
            DrawText(px,w,h,left ? "DOUBLE OUT" : "SERIES",w/2,250,11,gold,true);
            DrawText(px,w,h,"GOSPODARZE DARTA",w/2,120,8,white,false);
            return MakeTex(px,w,h);
        }

        // Surround branding strip, repeated around the ring (u = around).
        public static Texture2D SurroundBrand(Color baseColor)
        {
            const int w = 2048, h = 256;
            var px = new Color[w*h];
            for (int i = 0; i < px.Length; i++) px[i] = baseColor;
            Color gold = new Color(1f,0.74f,0.20f), white = new Color(0.95f,0.96f,1f);
            FillRect(px,w,h,0,h-14,w,h,gold); FillRect(px,w,h,0,0,w,14,gold);
            for (int k = 0; k < 4; k++)
                DrawText(px,w,h,"GOSPODARZE DARTA",w/8 + k*w/4,h/2,5,white,true);
            return MakeTex(px,w,h,true);
        }

        // Tungsten barrel wrap: grip rings, accent bands, engraved brand.
        public static Texture2D Barrel(Color baseColor, Color accent)
        {
            const int w = 512, h = 512;
            var px = new Color[w*h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float ring = Mathf.Sin(y * 0.55f) * 0.16f + Mathf.Sin(y * 0.13f) * 0.08f;
                Color c = baseColor * (0.88f + ring);
                if (y > h*0.80f && y < h*0.88f) c = accent;
                if (y > h*0.10f && y < h*0.16f) c = accent * 0.9f;
                px[y*w+x] = c;
            }
            DrawText(px,w,h,"GD PRO",w/2,(int)(h*0.52f),7,new Color(0.95f,0.96f,1f),true);
            DrawText(px,w,h,"90 TUNGSTEN",w/2,(int)(h*0.34f),4,new Color(0.80f,0.83f,0.90f),false);
            return MakeTex(px,w,h,true);
        }

        // Printed flight: brand, stripe and dart graphic.
        public static Texture2D Flight(Color baseColor)
        {
            const int w = 512, h = 512;
            var px = new Color[w*h];
            Color dark = baseColor * 0.45f, gold = new Color(1f,0.74f,0.20f);
            Color white = new Color(0.97f,0.98f,1f);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color c = Color.Lerp(dark, baseColor, (x + y) / (float)(w + h));
                if (Mathf.Abs(x - y) < 26) c = gold;
                px[y*w+x] = c;
            }
            DrawText(px,w,h,"GD",w/2,330,16,white,true);
            DrawText(px,w,h,"PRO SERIES",w/2,170,7,white,true);
            return MakeTex(px,w,h);
        }

        static readonly Dictionary<char,string[]> DigitFont = new Dictionary<char,string[]> {
            {'0',new[]{"111","101","101","101","111"}},{'1',new[]{"010","110","010","010","111"}},
            {'2',new[]{"111","001","111","100","111"}},{'3',new[]{"111","001","111","001","111"}},
            {'4',new[]{"101","101","111","001","001"}},{'5',new[]{"111","100","111","001","111"}},
            {'6',new[]{"111","100","111","101","111"}},{'7',new[]{"111","001","010","010","010"}},
            {'8',new[]{"111","101","111","101","111"}},{'9',new[]{"111","101","111","001","111"}}
        };

        public static Texture2D Board(int size)
        {
            // No mip chain: generated mips averaged the sectors into a beige
            // disc in the editor render; the board is always large on screen.
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            float scale = size / (DartboardDimensions.BoardRadius * 2f);
            float center = size * 0.5f;
            Color black = new Color(0.045f,0.045f,0.055f), cream = new Color(0.92f,0.84f,0.66f);
            Color red = new Color(0.78f,0.06f,0.10f), green = new Color(0.03f,0.52f,0.25f);
            Color outer = new Color(0.035f,0.035f,0.045f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = -(x - center) / scale; // camera looks along -Z: flip so board is not mirrored
                float dy = (y - center) / scale;
                float r = Mathf.Sqrt(dx*dx + dy*dy);
                Color c = outer;
                if (r <= DartboardDimensions.ScoringRadius)
                {
                    if (r <= DartboardDimensions.InnerBullRadius) c = red;
                    else if (r <= DartboardDimensions.OuterBullRadius) c = green;
                    else
                    {
                        float degrees = Mathf.Atan2(dx, dy) * Mathf.Rad2Deg;
                        if (degrees < 0) degrees += 360f;
                        int index = Mathf.FloorToInt((degrees + 9f) / 18f) % 20;
                        bool dark = index % 2 == 0;
                        bool ring = (r >= DartboardDimensions.TrebleInner && r <= DartboardDimensions.TrebleOuter)
                                 || (r >= DartboardDimensions.DoubleInner && r <= DartboardDimensions.DoubleOuter);
                        c = ring ? (dark ? red : green) : (dark ? black : cream);
                    }
                    // Sisal fibres and old dart holes.
                    int hash = (x * 73856093) ^ (y * 19349663);
                    float fibre = ((hash & 255) / 255f - 0.5f) * 0.10f;
                    if ((hash & 1023) < 3) fibre -= 0.16f;
                    c = new Color(Mathf.Clamp01(c.r + fibre), Mathf.Clamp01(c.g + fibre), Mathf.Clamp01(c.b + fibre), 1f);
                }
                pixels[y * size + x] = c;
            }
            // Blade-wire shading: dark groove with a bright edge on every
            // ring and radial divider, so the board reads as a real
            // blade-wire board under the spotlights, not a flat print.
            float[] wireRings = {
                DartboardDimensions.InnerBullRadius, DartboardDimensions.OuterBullRadius,
                DartboardDimensions.TrebleInner, DartboardDimensions.TrebleOuter,
                DartboardDimensions.DoubleInner, DartboardDimensions.DoubleOuter };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = -(x - center) / scale;
                float dy = (y - center) / scale;
                float r = Mathf.Sqrt(dx*dx + dy*dy);
                if (r > DartboardDimensions.DoubleOuter + 0.0015f) continue;
                float nearest = float.MaxValue;
                foreach (float ring in wireRings) nearest = Mathf.Min(nearest, Mathf.Abs(r - ring));
                if (r > DartboardDimensions.OuterBullRadius)
                {
                    float degrees = Mathf.Atan2(dx, dy) * Mathf.Rad2Deg;
                    if (degrees < 0f) degrees += 360f;
                    float within = Mathf.Repeat(degrees + 9f, 18f);
                    float toBoundary = Mathf.Min(within, 18f - within);
                    nearest = Mathf.Min(nearest, Mathf.Sin(toBoundary * Mathf.Deg2Rad) * r);
                }
                if (nearest < 0.0016f)
                {
                    float t = nearest / 0.0016f;
                    Color wire = Color.Lerp(new Color(0.10f,0.11f,0.13f),
                        new Color(0.78f,0.82f,0.88f), t * t);
                    pixels[y * size + x] = Color.Lerp(wire, pixels[y * size + x], t * 0.55f);
                }
            }
            // Number ring, drawn with a compact bitmap font and rotated upright
            // relative to each sector.
            for (int i = 0; i < 20; i++)
            {
                string text = DartboardDimensions.Order[i].ToString();
                float angle = i * 18f * Mathf.Deg2Rad;
                float radius = 0.198f * scale;
                float cx = center - Mathf.Sin(angle) * radius;
                float cy = center + Mathf.Cos(angle) * radius;
                int cell = Mathf.Max(3, size / 220);
                int textWidth = text.Length * 4 * cell - cell;
                for (int ci = 0; ci < text.Length; ci++)
                {
                    var glyph = DigitFont[text[ci]];
                    for (int gy = 0; gy < 5; gy++)
                    for (int gx = 0; gx < 3; gx++)
                    {
                        if (glyph[gy][gx] != '1') continue;
                        for (int py = 0; py < cell; py++)
                        for (int px = 0; px < cell; px++)
                        {
                            float localX = -textWidth * 0.5f + ci * 4 * cell + gx * cell + px;
                            float localY = (2 - gy) * cell + py - cell * 0.5f;
                            float rx = -(localX * Mathf.Cos(angle) + localY * Mathf.Sin(angle));
                            float ry = -localX * Mathf.Sin(angle) + localY * Mathf.Cos(angle);
                            int ix = Mathf.RoundToInt(cx + rx), iy = Mathf.RoundToInt(cy + ry);
                            if (ix >= 0 && ix < size && iy >= 0 && iy < size)
                                pixels[iy * size + ix] = new Color(0.96f,0.97f,1f);
                        }
                    }
                }
            }
            texture.SetPixels(pixels); texture.Apply(false);
            texture.anisoLevel = 16;
            texture.filterMode = FilterMode.Bilinear;
            texture.mipMapBias = -2f;
            texture.wrapMode = TextureWrapMode.Clamp;
            return texture;
        }
    }

    public static class MeshFactory
    {
        public static GameObject Box(string name, Transform parent, Vector3 position, Vector3 scale, Material material, Vector3? rotation = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name; go.transform.SetParent(parent, false);
            go.transform.localPosition = position; go.transform.localScale = scale;
            if (rotation.HasValue) go.transform.localEulerAngles = rotation.Value;
            go.GetComponent<Renderer>().sharedMaterial = material;
            Object.Destroy(go.GetComponent<Collider>());
            return go;
        }
        public static GameObject Cylinder(string name, Transform parent, Vector3 position, float radius, float height, Material material, Vector3? rotation = null, int sides = 32)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name; go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            if (rotation.HasValue) go.transform.localEulerAngles = rotation.Value;
            go.GetComponent<Renderer>().sharedMaterial = material;
            Object.Destroy(go.GetComponent<Collider>());
            return go;
        }
        public static GameObject Sphere(string name, Transform parent, Vector3 position, float radius, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name; go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = Vector3.one * radius * 2f;
            go.GetComponent<Renderer>().sharedMaterial = material;
            Object.Destroy(go.GetComponent<Collider>());
            return go;
        }
        public static GameObject Circle(string name, Transform parent, Vector3 position, float radius, Material material, int segments = 128)
        {
            var mesh = new Mesh { name = name + "Mesh" };
            var vertices = new List<Vector3> { Vector3.zero };
            var uvs = new List<Vector2> { new Vector2(0.5f,0.5f) };
            var triangles = new List<int>();
            for (int i = 0; i <= segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                vertices.Add(new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f));
                uvs.Add(new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f));
                if (i > 0) { triangles.Add(0); triangles.Add(i); triangles.Add(i + 1); }
            }
            mesh.SetVertices(vertices); mesh.SetUVs(0, uvs); mesh.SetTriangles(triangles, 0);
            var flatNormals = new Vector3[vertices.Count]; var flatTangents = new Vector4[vertices.Count];
            for (int i = 0; i < vertices.Count; i++) { flatNormals[i] = Vector3.forward; flatTangents[i] = new Vector4(1f,0f,0f,-1f); }
            mesh.normals = flatNormals; mesh.tangents = flatTangents;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false); go.transform.localPosition = position;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }
        public static GameObject Ring(string name, Transform parent, Vector3 position, float inner, float outer, Material material, int segments = 128)
        {
            var mesh = new Mesh { name = name + "Mesh" };
            var vertices = new List<Vector3>(); var uvs = new List<Vector2>(); var triangles = new List<int>();
            for (int i = 0; i <= segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                vertices.Add(new Vector3(Mathf.Cos(a)*inner, Mathf.Sin(a)*inner, 0f));
                vertices.Add(new Vector3(Mathf.Cos(a)*outer, Mathf.Sin(a)*outer, 0f));
                uvs.Add(new Vector2(i/(float)segments,0f)); uvs.Add(new Vector2(i/(float)segments,1f));
                if (i > 0)
                {
                    int b = i * 2;
                    triangles.Add(b-2); triangles.Add(b); triangles.Add(b-1);
                    triangles.Add(b-1); triangles.Add(b); triangles.Add(b+1);
                }
            }
            mesh.SetVertices(vertices); mesh.SetUVs(0,uvs); mesh.SetTriangles(triangles,0);
            var flatNormals = new Vector3[vertices.Count]; var flatTangents = new Vector4[vertices.Count];
            for (int i = 0; i < vertices.Count; i++) { flatNormals[i] = Vector3.forward; flatTangents[i] = new Vector4(1f,0f,0f,-1f); }
            mesh.normals = flatNormals; mesh.tangents = flatTangents;
            var go = new GameObject(name);
            go.transform.SetParent(parent,false); go.transform.localPosition = position;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }
        public static GameObject Torus(string name, Transform parent, Vector3 position, float radius, float tube, Material material, int radial = 96, int tubular = 12)
        {
            var mesh = new Mesh { name = name + "Mesh" };
            var vertices = new List<Vector3>(); var normals = new List<Vector3>(); var uvs = new List<Vector2>(); var triangles = new List<int>();
            for (int i = 0; i <= radial; i++)
            {
                float a = i * Mathf.PI * 2f / radial;
                Vector3 center = new Vector3(Mathf.Cos(a)*radius, Mathf.Sin(a)*radius, 0f);
                for (int j = 0; j <= tubular; j++)
                {
                    float b = j * Mathf.PI * 2f / tubular;
                    Vector3 normal = new Vector3(Mathf.Cos(a)*Mathf.Cos(b), Mathf.Sin(a)*Mathf.Cos(b), Mathf.Sin(b));
                    vertices.Add(center + normal * tube); normals.Add(normal);
                    uvs.Add(new Vector2(i/(float)radial, j/(float)tubular));
                }
            }
            int stride = tubular + 1;
            for (int i = 0; i < radial; i++)
            for (int j = 0; j < tubular; j++)
            {
                int a = i*stride+j, b = a+stride;
                triangles.Add(a); triangles.Add(b); triangles.Add(a+1);
                triangles.Add(a+1); triangles.Add(b); triangles.Add(b+1);
            }
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetUVs(0,uvs); mesh.SetTriangles(triangles,0);
            var go = new GameObject(name);
            go.transform.SetParent(parent,false); go.transform.localPosition = position;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        // Tapered cone along local +Y, apex at top.
        public static GameObject Cone(string name, Transform parent, Vector3 position, float radius, float height, Material material, Vector3? rotation = null, int sides = 24)
        {
            var mesh = new Mesh { name = name + "Mesh" };
            var verts = new List<Vector3>(); var norms = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            for (int i = 0; i <= sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                verts.Add(dir * radius + Vector3.down * height * 0.5f);
                norms.Add((dir + Vector3.up * (radius / height)).normalized);
                uvs.Add(new Vector2(i / (float)sides, 0f));
                verts.Add(Vector3.up * height * 0.5f);
                norms.Add((dir + Vector3.up * (radius / height)).normalized);
                uvs.Add(new Vector2(i / (float)sides, 1f));
                if (i > 0)
                {
                    int b = i * 2;
                    tris.Add(b-2); tris.Add(b); tris.Add(b-1);
                }
            }
            mesh.SetVertices(verts); mesh.SetNormals(norms); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false); go.transform.localPosition = position;
            if (rotation.HasValue) go.transform.localEulerAngles = rotation.Value;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        // Rounded limb/finger segment between two local points.
        public static GameObject Segment(string name, Transform parent, Vector3 from, Vector3 to, float radius, Material material, int sides = 16)
        {
            Vector3 mid = (from + to) * 0.5f;
            float len = Vector3.Distance(from, to);
            var go = Cylinder(name, parent, mid, radius, len, material, null, sides);
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, (to - from).normalized);
            var capA = Sphere(name + "Cap", parent, from, radius, material);
            var capB = Sphere(name + "Cap", parent, to, radius * 0.92f, material);
            capA.transform.localScale = Vector3.one * radius * 2f;
            capB.transform.localScale = Vector3.one * radius * 1.84f;
            return go;
        }
    }

    public static class DartFactory
    {
        public static GameObject Create(DartItem dart, float weight, CareerProfile profile, bool opponent = false)
        {
            var root = new GameObject(opponent ? "OpponentDart" : "PlayerDart");
            var flightAcc = opponent ? null : Catalog.AccessoryById(profile.equippedFlight);
            var shaftAcc = opponent ? null : Catalog.AccessoryById(profile.equippedShaft);
            var pointAcc = opponent ? null : Catalog.AccessoryById(profile.equippedPoint);
            float pointLength = (pointAcc != null && pointAcc.lengthMm > 0 ? pointAcc.lengthMm : 32f) / 1000f;
            float barrelLength = dart.lengthMm / 1000f;
            float barrelRadius = dart.diameterMm / 2000f;
            float shaftLength = (shaftAcc != null && shaftAcc.lengthMm > 0 ? shaftAcc.lengthMm : 42f) / 1000f;

            var steel = MaterialFactory.Lit(MaterialFactory.Hex(pointAcc != null ? pointAcc.color : "#c7ccd6"), 0.20f, 0.94f);
            Color barrelColor = MaterialFactory.Hex(dart.barrelColor);
            Color accentColor = MaterialFactory.Hex(dart.accentColor);
            // Branded tungsten barrel: grip rings, accent bands, engraved logo.
            var barrelMat = MaterialFactory.Lit(Color.white, 0.30f, 0.88f,
                TextureFactory.Barrel(barrelColor, accentColor));
            var accentMat = MaterialFactory.Lit(accentColor, 0.34f, 0.70f);
            var shaftMat = MaterialFactory.Lit(MaterialFactory.Hex(shaftAcc != null ? shaftAcc.color : "#151923"), 0.38f, 0.45f);
            Color flightColor = MaterialFactory.Hex(opponent ? "#e8404f" : (flightAcc != null ? flightAcc.color : dart.flightColor));
            var flightMat = MaterialFactory.Lit(Color.white, 0.48f, 0.02f,
                TextureFactory.Flight(flightColor));
            flightMat.SetFloat("_Cull", (float)CullMode.Off);

            // Local +Z is the flight direction and the point tip is at the origin,
            // so the whole body extends along local -Z behind the tip.
            // Steel point: tapered, tip at origin, thicker at the barrel.
            MeshFactory.Cone("Point", root.transform, new Vector3(0,0,-pointLength*0.5f),
                0.0011f, pointLength, steel, new Vector3(90,0,0), 20);
            MeshFactory.Cylinder("PointCollar", root.transform, new Vector3(0,0,-pointLength-0.0015f),
                barrelRadius*0.72f, 0.003f, accentMat, new Vector3(90,0,0), 28);
            float barrelCenter = -(pointLength + barrelLength * 0.5f);
            MeshFactory.Cylinder("Barrel", root.transform, new Vector3(0,0,barrelCenter),
                barrelRadius, barrelLength, barrelMat, new Vector3(90,0,0), 40);
            int rings = 11 + dart.grip * 2;
            for (int i = 0; i < rings; i++)
            {
                float z = -(pointLength + barrelLength * (i + 0.5f) / rings);
                var ring = MeshFactory.Torus("GripRing", root.transform, new Vector3(0,0,z),
                    barrelRadius * 0.985f, 0.00038f, i % 3 == 0 ? accentMat : steel, 32, 8);
                ring.transform.localScale = new Vector3(1f,1f,0.55f);
            }
            float shaftCenter = -(pointLength + barrelLength + shaftLength * 0.5f);
            MeshFactory.Cylinder("Shaft", root.transform, new Vector3(0,0,shaftCenter),
                0.0019f, shaftLength, shaftMat, new Vector3(90,0,0), 20);
            for (int i = 0; i < 3; i++)
            {
                float rz = -(pointLength + barrelLength + shaftLength * (0.18f + i * 0.30f));
                var sring = MeshFactory.Torus("ShaftRing", root.transform, new Vector3(0,0,rz),
                    0.00195f, 0.00035f, i == 1 ? accentMat : steel, 24, 8);
                sring.transform.localScale = new Vector3(1f,1f,0.6f);
            }

            float flightLength = 0.034f;
            float flightHeight = flightAcc != null && flightAcc.shape == "slim" ? 0.023f : 0.032f;
            float flightZ = -(pointLength + barrelLength + shaftLength - flightLength * 0.45f);
            for (int i = 0; i < 2; i++)
            {
                var flight = new GameObject("Flight");
                flight.transform.SetParent(root.transform, false);
                flight.transform.localPosition = new Vector3(0,0,flightZ);
                flight.transform.localEulerAngles = new Vector3(0,0,i*90f);
                var mesh = new Mesh();
                // Front edge of the flight faces the tip (+Z), tail at -Z.
                mesh.vertices = new[] {
                    new Vector3(0,0,flightLength*0.5f), new Vector3(0,flightHeight*0.5f,flightLength*0.18f),
                    new Vector3(0,flightHeight*0.34f,-flightLength*0.5f), new Vector3(0,-flightHeight*0.34f,-flightLength*0.5f),
                    new Vector3(0,-flightHeight*0.5f,flightLength*0.18f)
                };
                mesh.triangles = new[] { 0,1,2, 0,2,3, 0,3,4 };
                mesh.uv = new[] {
                    new Vector2(1f,0.5f), new Vector2(0.68f,1f), new Vector2(0f,0.84f),
                    new Vector2(0f,0.16f), new Vector2(0.68f,0f)
                };
                mesh.RecalculateNormals();
                flight.AddComponent<MeshFilter>().sharedMesh = mesh;
                flight.AddComponent<MeshRenderer>().sharedMaterial = flightMat;
            }
            if (!opponent)
            {
                // Realistic throwing hand: pencil grip on the barrel, curled
                // fingers with nails, tournament shirt sleeve. Local +Z is
                // toward the board; the hand sits below/right of the dart.
                var skin = MaterialFactory.Lit(new Color(0.85f,0.62f,0.47f),0.55f);
                var skinShadow = MaterialFactory.Lit(new Color(0.70f,0.46f,0.32f),0.62f);
                var nail = MaterialFactory.Lit(new Color(0.92f,0.78f,0.72f),0.35f);
                var sleeve = MaterialFactory.Lit(new Color(0.55f,0.05f,0.10f),0.82f);
                var sleeveTrim = MaterialFactory.Lit(new Color(1f,0.74f,0.20f),0.6f);
                float gripZ = -(pointLength + barrelLength * 0.55f);
                // Palm / back of hand, angled under the barrel.
                var palm = MeshFactory.Sphere("Hand",root.transform,new Vector3(0.016f,-0.026f,gripZ-0.026f),0.030f,skin);
                palm.transform.localScale = new Vector3(0.046f,0.036f,0.070f);
                palm.transform.localEulerAngles = new Vector3(-18f,0f,-14f);
                var knuckles = MeshFactory.Sphere("Knuckles",root.transform,new Vector3(0.004f,-0.014f,gripZ+0.006f),0.020f,skin);
                knuckles.transform.localScale = new Vector3(0.048f,0.030f,0.040f);
                // Index + middle finger: two segments each, fingertips on top
                // of the barrel (pencil grip), nails visible.
                for (int f = 0; f < 2; f++)
                {
                    float fx = -0.004f + f * 0.013f;
                    float fz = gripZ + 0.010f - f * 0.012f;
                    Vector3 baseP = new Vector3(fx,-0.016f,fz-0.020f);
                    Vector3 midP = new Vector3(fx-0.002f,-0.004f,fz-0.002f);
                    Vector3 tipP = new Vector3(fx-0.003f,barrelRadius*0.85f,fz+0.006f);
                    MeshFactory.Segment("Finger",root.transform,baseP,midP,0.0052f,skin,14);
                    MeshFactory.Segment("FingerTip",root.transform,midP,tipP,0.0046f,skin,14);
                    var nailGo = MeshFactory.Sphere("Nail",root.transform,
                        tipP + new Vector3(0f,0.0035f,-0.002f),0.0042f,nail);
                    nailGo.transform.localScale = new Vector3(0.0075f,0.0028f,0.009f);
                }
                // Ring + little finger curled into the palm.
                for (int f = 0; f < 2; f++)
                {
                    float fx = 0.020f + f * 0.011f;
                    Vector3 a = new Vector3(fx,-0.018f,gripZ-0.014f-f*0.010f);
                    Vector3 b = new Vector3(fx-0.004f,-0.030f,gripZ-0.002f-f*0.010f);
                    Vector3 c = new Vector3(fx-0.010f,-0.034f,gripZ-0.016f-f*0.010f);
                    MeshFactory.Segment("CurledFinger",root.transform,a,b,0.0056f,skinShadow,14);
                    MeshFactory.Segment("CurledFinger",root.transform,b,c,0.0050f,skinShadow,14);
                }
                // Thumb pressing the side of the barrel.
                Vector3 thumbBase = new Vector3(0.020f,-0.020f,gripZ-0.030f);
                Vector3 thumbMid = new Vector3(0.013f,-0.006f,gripZ-0.010f);
                Vector3 thumbTip = new Vector3(barrelRadius*0.9f,0.001f,gripZ+0.004f);
                MeshFactory.Segment("Thumb",root.transform,thumbBase,thumbMid,0.0072f,skin,16);
                MeshFactory.Segment("ThumbTip",root.transform,thumbMid,thumbTip,0.0062f,skin,16);
                var thumbNail = MeshFactory.Sphere("Nail",root.transform,
                    thumbTip + new Vector3(0.003f,0.003f,-0.002f),0.0046f,nail);
                thumbNail.transform.localScale = new Vector3(0.008f,0.003f,0.010f);
                // Wrist, forearm and tournament sleeve with gold cuff.
                MeshFactory.Segment("Wrist",root.transform,
                    new Vector3(0.022f,-0.034f,gripZ-0.055f),new Vector3(0.034f,-0.058f,gripZ-0.105f),0.0165f,skin,18);
                MeshFactory.Segment("Forearm",root.transform,
                    new Vector3(0.034f,-0.058f,gripZ-0.105f),new Vector3(0.052f,-0.096f,gripZ-0.185f),0.021f,skin,20);
                MeshFactory.Segment("Sleeve",root.transform,
                    new Vector3(0.050f,-0.092f,gripZ-0.175f),new Vector3(0.074f,-0.138f,gripZ-0.285f),0.030f,sleeve,20);
                MeshFactory.Segment("SleeveCuff",root.transform,
                    new Vector3(0.047f,-0.087f,gripZ-0.162f),new Vector3(0.054f,-0.100f,gripZ-0.192f),0.0315f,sleeveTrim,20);
            }
            root.transform.localScale = Vector3.one * 1.35f;
            return root;
        }
    }

    public static class SceneBuilder
    {
        static Transform opponentRef, refereeRef;
        static readonly List<Transform> crowd = new List<Transform>();
        static readonly List<float> crowdBaseY = new List<float>();
        // Idle/throw body language for opponent and referee.
        public static void AnimatePeople(float time, bool opponentThrowing)
        {
            if (opponentRef != null)
            {
                var pos = opponentRef.localPosition;
                pos.y = Mathf.Abs(Mathf.Sin(time * (opponentThrowing ? 5.5f : 1.6f))) *
                        (opponentThrowing ? 0.045f : 0.012f);
                opponentRef.localPosition = pos;
                opponentRef.localEulerAngles = new Vector3(
                    opponentThrowing ? Mathf.Sin(time * 5.5f) * 7f : Mathf.Sin(time * 1.6f) * 1.5f,
                    opponentThrowing ? 18f : 24f, 0f);
            }
            if (refereeRef != null)
            {
                refereeRef.localEulerAngles = new Vector3(0f, -22f + Mathf.Sin(time * 0.7f) * 5f, 0f);
            }
        }

        public static void AnimateCrowd(float time)
        {
            for (int i = 0; i < crowd.Count; i++)
            {
                if (crowd[i] == null) continue;
                var pos = crowd[i].localPosition;
                pos.y = crowdBaseY[i] + Mathf.Abs(Mathf.Sin(time * 2.2f + i * 1.7f)) * 0.035f;
                crowd[i].localPosition = pos;
            }
        }
        public static SceneRefs Build(MatchSession session, CareerProfile profile)
        {
            crowd.Clear(); crowdBaseY.Clear();
            var refs = new SceneRefs();
            var root = new GameObject("DartsWorld");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.015f,0.02f,0.035f);
            RenderSettings.fogDensity = 0.035f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.10f,0.11f,0.15f);

            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            var camera = cameraGo.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.01f,0.015f,0.03f);
            camera.fieldOfView = 50f;
            camera.nearClipPlane = 0.03f; camera.farClipPlane = 30f;
            camera.transform.position = new Vector3(0f,1.66f,2.05f);
            camera.transform.LookAt(new Vector3(0f,DartboardDimensions.BullHeight,0f));
            var cameraData = cameraGo.AddComponent<UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = !GameController.IsEmulator;
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            refs.camera = camera;

            var volumeGo = new GameObject("PostProcessing");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true; volume.priority = 10f;
            var profileAsset = ScriptableObject.CreateInstance<VolumeProfile>();
            int quality = profile != null ? profile.quality : 1;
            var tonemapping = profileAsset.Add<Tonemapping>();
            tonemapping.mode.Override(TonemappingMode.ACES);
            var bloom = profileAsset.Add<Bloom>();
            bloom.intensity.Override(quality == 0 ? 0.15f : 0.22f);
            bloom.threshold.Override(0.95f); bloom.scatter.Override(0.45f);
            var vignette = profileAsset.Add<Vignette>(); vignette.intensity.Override(0.22f); vignette.smoothness.Override(0.55f);
            var color = profileAsset.Add<ColorAdjustments>();
            color.contrast.Override(10f); color.saturation.Override(6f); color.postExposure.Override(0.05f);
            if (quality >= 1)
            {
                var grain = profileAsset.Add<FilmGrain>();
                grain.type.Override(FilmGrainLookup.Medium1);
                grain.intensity.Override(0.07f); grain.response.Override(0.75f);
                var aberration = profileAsset.Add<ChromaticAberration>();
                aberration.intensity.Override(0.02f);
            }
            if (quality == 2 && !GameController.IsEmulator)
            {
                // Cinematic depth of field focused on the board + subtle
                // motion blur. Ultra only: both cost real GPU time on phones.
                var dof = profileAsset.Add<DepthOfField>();
                dof.mode.Override(DepthOfFieldMode.Bokeh);
                dof.focusDistance.Override(2.05f);
                dof.aperture.Override(5.6f);
                dof.focalLength.Override(50f);
                var motionBlur = profileAsset.Add<MotionBlur>();
                motionBlur.intensity.Override(0.35f);
                motionBlur.clamp.Override(0.04f);
            }
            volume.profile = profileAsset;

            AddLight(root.transform, "KeySpot", LightType.Spot, new Vector3(0.75f,2.75f,2.25f),
                new Color(1f,0.96f,0.90f), 26f, 9f, 62f, true);
            AddLight(root.transform, "BoardSpot", LightType.Spot, new Vector3(-0.85f,2.45f,1.65f),
                new Color(1f,0.89f,0.68f), 20f, 6f, 52f, false);
            AddLight(root.transform, "TealRim", LightType.Point, new Vector3(-1.7f,1.9f,0.7f),
                new Color(0.13f,0.72f,0.81f), 3f, 5f, 0f, false);
            AddLight(root.transform, "WarmRim", LightType.Point, new Vector3(1.7f,1.55f,0.8f),
                new Color(0.96f,0.72f,0.18f), 2.5f, 5f, 0f, false);
            refs.keyLight = root.transform.Find("KeySpot").GetComponent<Light>();
            // Soft fill so the throwing hand reads as skin, not silhouette.
            AddLight(root.transform, "HandFill", LightType.Point, new Vector3(-0.35f,1.75f,2.0f),
                new Color(1f,0.88f,0.74f), 0.45f, 1.6f, 0f, false);

            var wallTexture = Resources.Load<Texture2D>("Textures/WalnutWall");
            if (wallTexture == null)
                wallTexture = TextureFactory.Wood(1024,512,new Color(0.23f,0.13f,0.07f),7,11);
            wallTexture.wrapMode = TextureWrapMode.Repeat;
            wallTexture.filterMode = FilterMode.Trilinear;
            wallTexture.anisoLevel = 8;
            var woodNormal = TextureFactory.NoiseNormal(512, 31, 1.6f, 72);
            var wallMat = MaterialFactory.Lit(new Color(0.84f,0.82f,0.80f),0.72f,0.04f,wallTexture,null,0f,woodNormal,0.45f);
            wallMat.mainTextureScale = new Vector2(2.2f,1.35f);
            wallMat.SetTextureScale("_BumpMap", new Vector2(2.2f,1.35f));
            var wall = MeshFactory.Box("BackWall",root.transform,new Vector3(0,1.8f,-0.115f),new Vector3(7.5f,3.6f,0.08f),wallMat);
            wall.GetComponent<Renderer>().receiveShadows = true;

            var floorTexture = TextureFactory.Wood(1024,1024,new Color(0.17f,0.10f,0.055f),10,23);
            floorTexture.repeatScale();
            floorTexture.filterMode = FilterMode.Trilinear;
            floorTexture.anisoLevel = 8;
            var floorMat = MaterialFactory.Lit(new Color(0.45f,0.38f,0.32f),0.30f,0.10f,floorTexture,null,0f,woodNormal,0.35f);
            floorMat.mainTextureScale = new Vector2(4f,4f);
            floorMat.SetTextureScale("_BumpMap", new Vector2(4f,4f));
            // One realtime reflection probe gives the polished floor, LED
            // ring and metal darts something real to reflect.
            var probeGo = new GameObject("ArenaReflectionProbe");
            probeGo.transform.SetParent(root.transform, false);
            probeGo.transform.position = new Vector3(0f, 1.7f, 0.9f);
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
            probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.OnAwake;
            probe.resolution = profile != null && profile.quality == 2 ? 256 : 128;
            probe.size = new Vector3(6f, 3.4f, 5f);
            probe.intensity = 0.4f;
            probe.boxProjection = true;
            var floor = MeshFactory.Box("Floor",root.transform,new Vector3(0,-0.025f,1.45f),new Vector3(7.5f,0.05f,7f),floorMat);
            floor.GetComponent<Renderer>().receiveShadows = true;

            var mat = MeshFactory.Box("ThrowMat",root.transform,new Vector3(0,0.006f,1.18f),new Vector3(0.92f,0.012f,3.05f),
                MaterialFactory.Lit(new Color(0.035f,0.055f,0.10f),0.94f));
            mat.GetComponent<Renderer>().receiveShadows = true;
            MeshFactory.Box("Oche",root.transform,new Vector3(0,0.022f,DartboardDimensions.OcheDistance),
                new Vector3(0.78f,0.04f,0.055f),
                MaterialFactory.Lit(new Color(0.96f,0.72f,0.18f),0.38f,0.35f,null,new Color(0.35f,0.22f,0f),0.25f));

            // Championship stage set: dark backdrop wall panels behind the
            // board, a big LED tournament banner above it and a lighting
            // truss with spot cans, like a televised final.
            var backdropMat = MaterialFactory.Lit(new Color(0.012f,0.020f,0.055f),0.9f,0f,null,new Color(0.008f,0.014f,0.040f),0.6f);
            MeshFactory.Box("Backdrop",root.transform,new Vector3(0,1.78f,-0.065f),
                new Vector3(1.55f,2.30f,0.04f),backdropMat);
            foreach (float bx in new[]{-0.43f,0.43f})
            {
                MeshFactory.Box("BackdropStripe",root.transform,new Vector3(bx,1.78f,-0.040f),
                    new Vector3(0.045f,2.30f,0.02f),
                    MaterialFactory.Lit(new Color(0.82f,0.07f,0.13f),0.5f,0.1f,null,new Color(0.55f,0.04f,0.07f),0.55f));
                MeshFactory.Box("BackdropStripeGold",root.transform,new Vector3(bx*0.90f,1.78f,-0.040f),
                    new Vector3(0.016f,2.30f,0.02f),
                    MaterialFactory.Lit(new Color(1f,0.74f,0.20f),0.45f,0.2f,null,new Color(0.60f,0.42f,0.08f),0.55f));
            }
            // Raised stage platform under the board.
            var stage = MeshFactory.Box("Stage",root.transform,new Vector3(0,0.045f,0.28f),
                new Vector3(2.4f,0.09f,1.15f),
                MaterialFactory.Lit(new Color(0.030f,0.040f,0.075f),0.55f,0.15f));
            stage.GetComponent<Renderer>().receiveShadows = true;
            MeshFactory.Box("StageEdge",root.transform,new Vector3(0,0.092f,0.86f),
                new Vector3(2.4f,0.012f,0.02f),
                MaterialFactory.Lit(Color.white,0.3f,0.2f,null,new Color(1f,0.72f,0.18f),0.85f));

            // LED tournament banner (fictional branding texture).
            var bannerTex = TextureFactory.Banner();
            var bannerMat = MaterialFactory.Lit(Color.white,0.92f,0f,bannerTex);
            bannerMat.EnableKeyword("_EMISSION");
            if (bannerMat.HasProperty("_EmissionMap")) bannerMat.SetTexture("_EmissionMap", bannerTex);
            if (bannerMat.HasProperty("_EmissionColor")) bannerMat.SetColor("_EmissionColor", new Color(0.85f,0.85f,0.85f));
            MeshFactory.Box("BannerFrame",root.transform,new Vector3(0,2.335f,-0.035f),
                new Vector3(0.84f,0.255f,0.035f),
                MaterialFactory.Lit(new Color(0.05f,0.055f,0.07f),0.4f,0.6f));
            MeshFactory.Box("Banner",root.transform,new Vector3(0,2.335f,-0.015f),
                new Vector3(0.80f,0.22f,0.012f),bannerMat);
            // Banner hangers up to the truss.
            foreach (float hx in new[]{-0.36f,0.36f})
                MeshFactory.Cylinder("BannerHanger",root.transform,new Vector3(hx,2.50f,-0.07f),
                    0.006f,0.09f,MaterialFactory.Lit(new Color(0.35f,0.38f,0.44f),0.35f,0.85f),null,10);

            // Lighting truss: two chords, cross braces and spot cans.
            var trussMat = MaterialFactory.Lit(new Color(0.16f,0.18f,0.22f),0.35f,0.85f);
            foreach (float ty in new[]{2.545f,2.615f})
                MeshFactory.Cylinder("TrussChord",root.transform,new Vector3(0,ty,-0.02f),
                    0.016f,1.90f,trussMat,new Vector3(0,0,90),14);
            for (int i = 0; i < 13; i++)
            {
                float tx = -0.90f + i * 0.15f;
                MeshFactory.Cylinder("TrussBrace",root.transform,new Vector3(tx,2.58f,-0.02f),
                    0.007f,0.085f,trussMat,new Vector3(0,0,i%2==0?38f:-38f),8);
            }
            foreach (float sx in new[]{-0.62f,-0.21f,0.21f,0.62f})
            {
                var can = MeshFactory.Cylinder("SpotCan",root.transform,new Vector3(sx,2.50f,0.02f),
                    0.035f,0.11f,MaterialFactory.Lit(new Color(0.04f,0.045f,0.06f),0.4f,0.7f),
                    new Vector3(38,0,sx*18f),18);
                can.transform.localScale = new Vector3(0.070f,0.055f,0.070f);
                MeshFactory.Circle("SpotLens",root.transform,new Vector3(sx*0.96f,2.462f,0.055f),
                    0.027f,MaterialFactory.Lit(Color.white,0.2f,0f,null,new Color(1f,0.93f,0.78f),1.5f),24);
            }
            foreach (float x in new[]{-1.05f,1.05f})
            {
                Color neon = x < 0 ? new Color(0.13f,0.72f,0.81f) : new Color(0.96f,0.72f,0.18f);
                MeshFactory.Box("NeonStrip",root.transform,new Vector3(x,1.72f,-0.06f),new Vector3(0.035f,1.72f,0.025f),
                    MaterialFactory.Lit(neon,0.3f,0.1f,null,neon,0.8f));
                MeshFactory.Box("SidePanel",root.transform,new Vector3(x*1.28f,1.66f,-0.085f),new Vector3(0.62f,1.9f,0.035f),
                    MaterialFactory.Lit(x<0?new Color(0.02f,0.07f,0.11f):new Color(0.09f,0.06f,0.02f),0.72f,0.08f));
            }
            // Broadcast LED boards flanking the stage, angled to camera.
            foreach (float side in new[]{-1f,1f})
            {
                var ledTex = TextureFactory.LedPanel(side < 0);
                var screenMat = MaterialFactory.Lit(Color.white,0.92f,0f,ledTex);
                screenMat.EnableKeyword("_EMISSION");
                if (screenMat.HasProperty("_EmissionMap")) screenMat.SetTexture("_EmissionMap", ledTex);
                if (screenMat.HasProperty("_EmissionColor")) screenMat.SetColor("_EmissionColor", new Color(0.55f,0.55f,0.55f));
                var frame = MeshFactory.Box("LedFrame",root.transform,new Vector3(side*0.67f,1.98f,0.10f),
                    new Vector3(0.52f,0.38f,0.035f),
                    MaterialFactory.Lit(new Color(0.04f,0.045f,0.06f),0.4f,0.6f));
                frame.transform.localEulerAngles = new Vector3(0f,side*-16f,0f);
                var screen = MeshFactory.Box("LedScreen",root.transform,new Vector3(side*0.665f,1.98f,0.125f),
                    new Vector3(0.48f,0.34f,0.012f),screenMat);
                screen.transform.localEulerAngles = new Vector3(0f,side*-16f,0f);
                // Support leg down to the stage.
                MeshFactory.Cylinder("LedLeg",root.transform,new Vector3(side*0.62f,0.95f,-0.06f),
                    0.022f,1.75f,MaterialFactory.Lit(new Color(0.16f,0.18f,0.22f),0.35f,0.85f),null,12);
            }
            AddBottles(root.transform);
            AddPeople(root.transform);
            refs.opponent = opponentRef;
            refs.referee = refereeRef;

            int division = profile != null ? profile.divisionIndex : 0;
            Color surroundColor = division >= 6 ? new Color(0.05f,0.10f,0.28f)
                : division >= 3 ? new Color(0.10f,0.05f,0.18f) : new Color(0.055f,0.06f,0.075f);
            var surroundMat = MaterialFactory.Lit(Color.white,0.92f,0.02f,
                TextureFactory.SurroundBrand(surroundColor));
            if (surroundMat.HasProperty("_Cull")) surroundMat.SetFloat("_Cull", (float)CullMode.Off);
            MeshFactory.Ring("Surround",root.transform,new Vector3(0,DartboardDimensions.BullHeight,-0.014f),
                DartboardDimensions.BoardRadius,0.288f,surroundMat);
            MeshFactory.Torus("SurroundEdge",root.transform,new Vector3(0,DartboardDimensions.BullHeight,-0.010f),
                0.288f,0.010f,MaterialFactory.Lit(new Color(0.025f,0.03f,0.045f),0.62f,0.18f));

            var body = MeshFactory.Cylinder("BoardBody",root.transform,
                new Vector3(0,DartboardDimensions.BullHeight,-DartboardDimensions.BoardDepth*0.5f),
                DartboardDimensions.BoardRadius,DartboardDimensions.BoardDepth,
                MaterialFactory.Lit(new Color(0.06f,0.06f,0.075f),0.94f),new Vector3(90,0,0),96);
            body.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            body.GetComponent<Renderer>().receiveShadows = true;

            int boardTextureSize = profile != null && profile.quality == 0 ? 1024 : 2048;
            var boardTexture = TextureFactory.Board(boardTextureSize);
            // No normal map on the face: the procedural sisal normal turned
            // the board black under the spots; fibre/wire shading is already
            // baked into the board texture.
            var boardMat = MaterialFactory.Lit(Color.white,0.94f,0f,boardTexture);
            if (boardMat.HasProperty("_Cull")) boardMat.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
            // Slight self-illumination like a TV-lit board: sectors and numbers
            // stay readable even where the spots fall off.
            boardMat.EnableKeyword("_EMISSION");
            if (boardMat.HasProperty("_EmissionMap")) boardMat.SetTexture("_EmissionMap", boardTexture);
            if (boardMat.HasProperty("_EmissionColor")) boardMat.SetColor("_EmissionColor", new Color(0.30f,0.30f,0.30f));
            var face = MeshFactory.Circle("BoardFace",root.transform,
                new Vector3(0,DartboardDimensions.BullHeight,0.0007f),DartboardDimensions.BoardRadius,boardMat,160);
            face.GetComponent<Renderer>().receiveShadows = true;

            var wireMat = MaterialFactory.Lit(new Color(0.82f,0.87f,0.93f),0.22f,0.94f);
            float[] rings = { DartboardDimensions.InnerBullRadius,DartboardDimensions.OuterBullRadius,
                DartboardDimensions.TrebleInner,DartboardDimensions.TrebleOuter,
                DartboardDimensions.DoubleInner,DartboardDimensions.DoubleOuter };
            foreach (float ring in rings)
                MeshFactory.Torus("WireRing",root.transform,new Vector3(0,DartboardDimensions.BullHeight,0.0024f),
                    ring,0.00072f,wireMat,128,8);
            for (int i = 0; i < 20; i++)
            {
                float angle = (i * 18f + 9f) * Mathf.Deg2Rad;
                float length = DartboardDimensions.DoubleOuter - DartboardDimensions.OuterBullRadius;
                float mid = (DartboardDimensions.DoubleOuter + DartboardDimensions.OuterBullRadius) * 0.5f;
                var wire = MeshFactory.Box("WireRadial",root.transform,
                    new Vector3(-Mathf.Sin(angle)*mid,DartboardDimensions.BullHeight+Mathf.Cos(angle)*mid,0.0024f),
                    new Vector3(0.00135f,length,0.00135f),wireMat);
                wire.transform.localEulerAngles = new Vector3(0,0,angle*Mathf.Rad2Deg);
            }

            refs.ledMaterial = MaterialFactory.Lit(Color.white,0.28f,0.05f,null,new Color(1f,0.93f,0.78f),0.55f);
            MeshFactory.Torus("LedRing",root.transform,new Vector3(0,DartboardDimensions.BullHeight,0.055f),
                0.309f,0.0048f,refs.ledMaterial,144,12);
            MeshFactory.Torus("LedHousing",root.transform,new Vector3(0,DartboardDimensions.BullHeight,0.038f),
                0.320f,0.008f,MaterialFactory.Lit(new Color(0.035f,0.045f,0.065f),0.38f,0.55f),144,10);

            refs.targetRing = MeshFactory.Torus("TargetRing",root.transform,
                new Vector3(0,DartboardDimensions.BullHeight+0.1034f,0.006f),0.016f,0.0016f,
                MaterialFactory.Lit(new Color(1f,0.83f,0.36f),0.3f,0f,null,new Color(1f,0.72f,0.18f),1.4f),64,10).transform;
            refs.aimRing = MeshFactory.Torus("AimRing",root.transform,
                new Vector3(0,DartboardDimensions.BullHeight+0.1034f,0.007f),0.0075f,0.0009f,
                MaterialFactory.Lit(Color.white,0.3f,0f,null,Color.white,1.1f),48,8).transform;

            var dartsRoot = new GameObject("BoardDarts");
            dartsRoot.transform.SetParent(root.transform,false);
            refs.boardDartsRoot = dartsRoot.transform;
            return refs;
        }

        static void AddLight(Transform parent,string name,LightType type,Vector3 position,Color color,float intensity,float range,float spotAngle,bool shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent,false); go.transform.position = position;
            go.transform.LookAt(new Vector3(0,DartboardDimensions.BullHeight,0));
            var light = go.AddComponent<Light>();
            light.type = type; light.color = color; light.intensity = intensity; light.range = range;
            if (type == LightType.Spot) light.spotAngle = spotAngle;
            light.shadows = shadows && !GameController.IsEmulator ? LightShadows.Soft : LightShadows.None;
            light.shadowBias = 0.02f; light.shadowNormalBias = 0.02f;
        }

        static GameObject AddCharacter(Transform parent, Vector3 pos, Color shirt, Color skinTone, float scale = 1f, bool holdingDart = false, bool detailed = true)
        {
            var person = new GameObject("Person");
            person.transform.SetParent(parent,false);
            person.transform.localPosition = pos;
            person.transform.localScale = Vector3.one * scale;
            var shirtMat = MaterialFactory.Lit(shirt,0.85f);
            var skinMat = MaterialFactory.Lit(skinTone,0.65f);
            var pantsMat = MaterialFactory.Lit(new Color(0.05f,0.05f,0.08f),0.9f);
            var torso = MeshFactory.Cylinder("Torso",person.transform,new Vector3(0,1.08f,0),0.17f,0.62f,shirtMat,null,20);
            torso.transform.localScale = new Vector3(0.36f,0.31f,0.24f);
            if (detailed)
            {
                // Shirt stripe, collar and shoes break the mannequin look.
                var stripe = MeshFactory.Cylinder("ShirtStripe",person.transform,new Vector3(0,1.16f,0),0.175f,0.09f,
                    MaterialFactory.Lit(Color.Lerp(shirt, Color.white, 0.55f),0.8f),null,20);
                stripe.transform.localScale = new Vector3(0.365f,0.045f,0.245f);
                var collar = MeshFactory.Torus("Collar",person.transform,new Vector3(0,1.40f,0),0.075f,0.018f,
                    MaterialFactory.Lit(Color.Lerp(shirt, Color.black, 0.35f),0.85f),24,8);
                collar.transform.localEulerAngles = new Vector3(90f,0f,0f);
                foreach (float side in new[]{-1f,1f})
                {
                    var shoe = MeshFactory.Box("Shoe",person.transform,new Vector3(side*0.09f,0.035f,0.055f),
                        new Vector3(0.11f,0.07f,0.27f),MaterialFactory.Lit(new Color(0.92f,0.92f,0.95f),0.55f));
                    shoe.transform.localEulerAngles = new Vector3(0f,side*4f,0f);
                }
            }
            var head = MeshFactory.Sphere("Head",person.transform,new Vector3(0,1.58f,0),0.115f,skinMat);
            head.transform.localScale = new Vector3(0.21f,0.25f,0.22f);
            var hair = MeshFactory.Sphere("Hair",person.transform,new Vector3(0,1.65f,-0.012f),0.118f,
                MaterialFactory.Lit(new Color(0.08f,0.05f,0.03f),0.95f));
            hair.transform.localScale = new Vector3(0.22f,0.17f,0.23f);
            if (detailed)
            {
                // Eyes, brows and nose: tiny geometry, big readability win
                // at the distance the opponent/referee are seen from.
                var eyeMat = MaterialFactory.Lit(new Color(0.02f,0.02f,0.03f),0.35f);
                foreach (float side in new[]{-1f,1f})
                {
                    MeshFactory.Sphere("Eye",person.transform,new Vector3(side*0.038f,1.60f,0.103f),0.011f,eyeMat);
                    var brow = MeshFactory.Box("Brow",person.transform,new Vector3(side*0.040f,1.635f,0.105f),
                        new Vector3(0.045f,0.008f,0.008f),eyeMat);
                    brow.transform.localEulerAngles = new Vector3(0f,0f,side*-6f);
                }
                MeshFactory.Sphere("Nose",person.transform,new Vector3(0f,1.555f,0.112f),0.016f,skinMat);
            }
            foreach (float side in new[]{-1f,1f})
            {
                if (!detailed && side < 0) continue; // crowd: torso/head/arms only
                var leg = MeshFactory.Cylinder("Leg",person.transform,new Vector3(side*0.09f,0.38f,0),0.065f,0.76f,pantsMat,null,14);
                leg.transform.localScale = new Vector3(0.13f,0.38f,0.13f);
                var arm = MeshFactory.Cylinder("Arm",person.transform,
                    new Vector3(side*0.24f,holdingDart && side > 0 ? 1.22f : 1.02f,holdingDart && side > 0 ? 0.10f : 0f),
                    0.048f,0.58f,shirtMat,new Vector3(holdingDart && side > 0 ? 55f : 8f,0,side*14f),14);
                arm.transform.localScale = new Vector3(0.096f,0.29f,0.096f);
                var hand = MeshFactory.Sphere("Hand",person.transform,
                    new Vector3(side*0.30f,holdingDart && side > 0 ? 1.38f : 0.74f,holdingDart && side > 0 ? 0.24f : 0.02f),0.05f,skinMat);
                hand.transform.localScale = new Vector3(0.09f,0.10f,0.09f);
            }
            if (holdingDart)
            {
                var dartMat = MaterialFactory.Lit(new Color(0.85f,0.10f,0.14f),0.4f,0.3f);
                MeshFactory.Cylinder("HeldDart",person.transform,new Vector3(0.30f,1.42f,0.30f),
                    0.006f,0.16f,dartMat,new Vector3(90,0,0),10);
            }
            return person;
        }

        static void AddPeople(Transform parent)
        {
            // Opponent waiting at the side of the oche, referee on the other side.
            opponentRef = AddCharacter(parent,new Vector3(-1.02f,0f,0.72f),new Color(0.55f,0.06f,0.10f),
                new Color(0.80f,0.56f,0.40f),1f,true).transform;
            refereeRef = AddCharacter(parent,new Vector3(1.02f,0f,0.55f),new Color(0.04f,0.04f,0.06f),
                new Color(0.62f,0.42f,0.30f),0.98f,false).transform;
            // Crowd in tiered rows behind barriers on both sides.
            var rng = new System.Random(7);
            Color[] shirts = {
                new Color(0.65f,0.10f,0.12f), new Color(0.08f,0.22f,0.55f), new Color(0.90f,0.75f,0.15f),
                new Color(0.10f,0.45f,0.25f), new Color(0.85f,0.85f,0.88f), new Color(0.35f,0.12f,0.45f),
                new Color(0.90f,0.45f,0.08f), new Color(0.06f,0.35f,0.45f) };
            Color[] skins = {
                new Color(0.88f,0.66f,0.50f), new Color(0.78f,0.54f,0.38f),
                new Color(0.60f,0.40f,0.28f), new Color(0.42f,0.28f,0.20f) };
            foreach (float side in new[]{-1f,1f})
            {
                MeshFactory.Box("Barrier",parent,new Vector3(side*1.55f,0.55f,0.95f),
                    new Vector3(0.06f,1.1f,2.6f),MaterialFactory.Lit(new Color(0.03f,0.05f,0.10f),0.5f,0.2f,
                    null,new Color(0.02f,0.10f,0.16f),0.6f));
                for (int row = 0; row < 3; row++)
                for (int i = 0; i < 6; i++)
                {
                    float x = side * (1.85f + row * 0.42f);
                    float z = 0.05f + i * 0.38f + (float)rng.NextDouble() * 0.06f;
                    float y = row * 0.34f;
                    int before = parent.childCount;
                    AddCharacter(parent,new Vector3(x,y,z),
                        shirts[rng.Next(shirts.Length)],skins[rng.Next(skins.Length)],
                        0.92f + (float)rng.NextDouble() * 0.14f,false,false);
                    if (parent.childCount > before)
                    {
                        crowd.Add(parent.GetChild(parent.childCount - 1));
                        crowdBaseY.Add(y);
                    }
                }
            }
        }

        static void AddBottles(Transform parent)
        {
            var rng = new System.Random(42);
            foreach (float side in new[]{-1.55f,1.55f})
            {
                MeshFactory.Box("Shelf",parent,new Vector3(side,1.18f,-0.055f),new Vector3(0.72f,0.035f,0.16f),
                    MaterialFactory.Lit(new Color(0.12f,0.07f,0.035f),0.8f));
                for (int i = 0; i < 7; i++)
                {
                    float x = side - 0.27f + i * 0.09f;
                    float h = 0.20f + (float)rng.NextDouble() * 0.10f;
                    Color c = Color.HSVToRGB((float)rng.NextDouble(),0.55f,0.38f);
                    MeshFactory.Cylinder("Bottle",parent,new Vector3(x,1.20f+h*0.5f,-0.055f),0.026f,h,
                        MaterialFactory.Lit(c,0.18f,0.05f),null,20);
                    MeshFactory.Cylinder("BottleNeck",parent,new Vector3(x,1.20f+h+0.035f,-0.055f),0.010f,0.07f,
                        MaterialFactory.Lit(c,0.18f,0.05f),null,16);
                }
            }
        }
    }

    static class TextureExtensions
    {
        public static void repeatScale(this Texture2D texture) { }
    }
}
