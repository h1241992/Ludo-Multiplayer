using UnityEngine;

namespace Ludo.UI
{
    public static class UiSpriteGenerator
    {
        public static Sprite CreatePanelSprite(
            int width = 256,
            int height = 128,
            int cornerRadius = 20,
            Color? fillColor = null,
            Color? borderColor = null,
            int borderWidth = 3,
            bool addTopHighlight = true)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            var fill = fillColor ?? new Color(0.10f, 0.13f, 0.18f, 0.95f);
            var border = borderColor ?? new Color(0.25f, 0.32f, 0.44f, 0.85f);

            for (int y = 0; y < height; y++)
            {
                float v = y / (float)height;
                // Subtle vertical gradient (lighter at top for soft volume)
                Color gradFill = new Color(
                    fill.r * (0.85f + 0.25f * v),
                    fill.g * (0.85f + 0.25f * v),
                    fill.b * (0.85f + 0.25f * v),
                    fill.a
                );

                for (int x = 0; x < width; x++)
                {
                    float dist = GetRoundedBoxDistance(x, y, width, height, cornerRadius);
                    if (dist > 0.5f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else if (dist > -0.5f)
                    {
                        // Anti-aliased outer edge
                        float alpha = Mathf.Clamp01(0.5f - dist);
                        tex.SetPixel(x, y, new Color(border.r, border.g, border.b, border.a * alpha));
                    }
                    else if (dist > -borderWidth)
                    {
                        tex.SetPixel(x, y, border);
                    }
                    else if (addTopHighlight && y >= height - cornerRadius && dist > -borderWidth - 2.5f)
                    {
                        // Glassmorphic top rim highlight
                        tex.SetPixel(x, y, Color.Lerp(gradFill, Color.white, 0.30f));
                    }
                    else
                    {
                        tex.SetPixel(x, y, gradFill);
                    }
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100);
        }

        public static Sprite CreateButtonSprite(
            int width = 256,
            int height = 64,
            int cornerRadius = 14,
            Color? topColor = null,
            Color? botColor = null,
            Color? borderColor = null,
            int borderWidth = 2)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            var top = topColor ?? new Color(0.22f, 0.78f, 0.38f, 1f);
            var bot = botColor ?? new Color(0.12f, 0.52f, 0.24f, 1f);
            var border = borderColor ?? new Color(0.35f, 0.90f, 0.50f, 0.9f);

            for (int y = 0; y < height; y++)
            {
                float t = Mathf.Clamp01(y / (float)height);
                Color bodyColor = Color.Lerp(bot, top, t);

                for (int x = 0; x < width; x++)
                {
                    float dist = GetRoundedBoxDistance(x, y, width, height, cornerRadius);
                    if (dist > 0.5f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else if (dist > -0.5f)
                    {
                        float alpha = Mathf.Clamp01(0.5f - dist);
                        tex.SetPixel(x, y, new Color(border.r, border.g, border.b, border.a * alpha));
                    }
                    else if (dist > -borderWidth)
                    {
                        tex.SetPixel(x, y, border);
                    }
                    else if (y >= height - borderWidth - 3)
                    {
                        // 3D Top bevel shine
                        tex.SetPixel(x, y, Color.Lerp(bodyColor, Color.white, 0.45f));
                    }
                    else if (y <= borderWidth + 2)
                    {
                        // 3D Bottom shadow
                        tex.SetPixel(x, y, Color.Lerp(bodyColor, Color.black, 0.30f));
                    }
                    else
                    {
                        tex.SetPixel(x, y, bodyColor);
                    }
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100);
        }

        public static Sprite CreateAvatarPlateSprite(int size = 128, Color? ringColor = null)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            var ring = ringColor ?? new Color(0.95f, 0.80f, 0.25f);
            Vector2 center = new(size / 2f, size / 2f);
            float maxR = (size / 2f) - 2f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                    if (dist > maxR)
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else if (dist >= maxR - 4f)
                    {
                        tex.SetPixel(x, y, ring);
                    }
                    else if (dist >= maxR - 6f)
                    {
                        tex.SetPixel(x, y, new Color(0.08f, 0.08f, 0.12f, 0.8f));
                    }
                    else
                    {
                        float v = (y - center.y) / maxR;
                        Color bg = new Color(0.14f + 0.06f * v, 0.18f + 0.08f * v, 0.25f + 0.10f * v, 1f);

                        // Stylized person silhouette: head circle + shoulder arc
                        float headDist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center + new Vector2(0f, size * 0.10f));
                        float shoulderDist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center - new Vector2(0f, size * 0.40f));

                        bool isHead = headDist < size * 0.18f;
                        bool isShoulder = y < center.y && shoulderDist < size * 0.38f;

                        if (isHead || isShoulder)
                        {
                            tex.SetPixel(x, y, Color.Lerp(ring, Color.white, 0.35f));
                        }
                        else
                        {
                            tex.SetPixel(x, y, bg);
                        }
                    }
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100);
        }

        public static Sprite CreateDicePedestalSprite(int size = 160)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Vector2 center = new(size / 2f, size / 2f);
            float maxR = (size / 2f) - 3f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                    if (dist > maxR)
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else if (dist >= maxR - 4f)
                    {
                        tex.SetPixel(x, y, new Color(0.08f, 0.08f, 0.10f, 0.9f));
                    }
                    else if (dist >= maxR - 10f)
                    {
                        // Gold metallic beveled ring with specular shine
                        float angle = Mathf.Atan2(y - center.y, x - center.x);
                        float shine = 0.85f + 0.30f * Mathf.Cos(angle * 2f);
                        tex.SetPixel(x, y, new Color(0.95f * shine, 0.80f * shine, 0.25f * shine, 1f));
                    }
                    else if (dist >= maxR - 13f)
                    {
                        tex.SetPixel(x, y, new Color(0.05f, 0.05f, 0.08f, 0.95f));
                    }
                    else
                    {
                        float vignette = 1.0f - (dist / maxR) * 0.4f;
                        tex.SetPixel(x, y, new Color(0.10f * vignette, 0.12f * vignette, 0.16f * vignette, 0.95f));
                    }
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100);
        }

        public static Sprite CreateJewelPipSprite(int size = 32, Color? jewelColor = null)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            var col = jewelColor ?? new Color(1.0f, 0.85f, 0.20f);
            Vector2 c = new(size / 2f, size / 2f);
            float r = (size / 2f) - 1.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - c.x);
                    float dy = Mathf.Abs(y + 0.5f - c.y);
                    float diamondDist = dx + dy;

                    if (diamondDist > r)
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else if (diamondDist >= r - 1.5f)
                    {
                        tex.SetPixel(x, y, new Color(0.1f, 0.1f, 0.1f, 0.8f));
                    }
                    else
                    {
                        float facet = 0.75f;
                        if (x + 0.5f < c.x && y + 0.5f >= c.y) facet = 1.15f;
                        else if (x + 0.5f >= c.x && y + 0.5f >= c.y) facet = 0.95f;
                        else if (x + 0.5f < c.x && y + 0.5f < c.y) facet = 0.85f;
                        else facet = 0.65f;

                        Color fc = col * facet;
                        if (diamondDist < 3f) fc = Color.Lerp(fc, Color.white, 0.7f);
                        tex.SetPixel(x, y, fc);
                    }
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100);
        }

        public static Sprite CreateTrophySprite(int size = 96)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Color goldLight = new(1.0f, 0.90f, 0.35f);
            Color goldDark = new(0.65f, 0.45f, 0.10f);
            Vector2 c = new(size / 2f, size / 2f);

            for (int y = 0; y < size; y++)
            {
                float ny = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float nx = Mathf.Abs((x + 0.5f - c.x) / (size / 2f));
                    bool inside = false;

                    if (ny >= 0.40f && ny <= 0.85f)
                    {
                        float cupW = 0.20f + 0.35f * Mathf.Pow((ny - 0.40f) / 0.45f, 0.6f);
                        if (nx <= cupW) inside = true;
                    }
                    if (ny >= 0.52f && ny <= 0.80f)
                    {
                        float handleDist = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.48f, 0.66f));
                        if (handleDist <= 0.14f && handleDist >= 0.08f) inside = true;
                    }
                    if (ny >= 0.20f && ny < 0.40f)
                    {
                        if (nx <= 0.12f) inside = true;
                    }
                    if (ny >= 0.08f && ny < 0.20f)
                    {
                        float baseW = 0.20f + 0.25f * (0.20f - ny) / 0.12f;
                        if (nx <= baseW) inside = true;
                    }

                    if (inside)
                    {
                        float light = 1.0f - nx * 0.6f + (x < c.x ? 0.25f : -0.1f);
                        Color cupColor = Color.Lerp(goldDark, goldLight, Mathf.Clamp01(light));
                        tex.SetPixel(x, y, cupColor);
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100);
        }

        public static Sprite CreateCrownSprite(int size = 48)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Color goldLight = new(1.0f, 0.92f, 0.35f);
            Color goldDark = new(0.70f, 0.50f, 0.10f);
            Vector2 c = new(size / 2f, size / 2f);

            for (int y = 0; y < size; y++)
            {
                float ny = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float nx = Mathf.Abs((x + 0.5f - c.x) / (size / 2f));
                    bool inside = false;

                    if (ny >= 0.20f && ny <= 0.38f && nx <= 0.85f)
                    {
                        inside = true;
                    }

                    if (ny > 0.38f && ny <= 0.88f)
                    {
                        if (nx <= 0.20f * (1.0f - (ny - 0.38f) / 0.50f)) inside = true;

                        float peakX = Mathf.Abs(nx - 0.65f);
                        if (ny <= 0.75f && peakX <= 0.20f * (1.0f - (ny - 0.38f) / 0.37f)) inside = true;
                    }

                    if (inside)
                    {
                        float light = 1.0f - nx * 0.4f + (y / (float)size) * 0.3f;
                        tex.SetPixel(x, y, Color.Lerp(goldDark, goldLight, Mathf.Clamp01(light)));
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100);
        }

        private static float GetRoundedBoxDistance(float px, float py, float w, float h, float r)
        {
            float hx = (w / 2f) - r;
            float hy = (h / 2f) - r;
            float dx = Mathf.Abs(px - w / 2f) - hx;
            float dy = Mathf.Abs(py - h / 2f) - hy;

            float ax = Mathf.Max(dx, 0f);
            float ay = Mathf.Max(dy, 0f);
            float outsideDist = Mathf.Sqrt(ax * ax + ay * ay);
            float insideDist = Mathf.Min(Mathf.Max(dx, dy), 0f);

            return (outsideDist + insideDist) - r;
        }
    }
}

