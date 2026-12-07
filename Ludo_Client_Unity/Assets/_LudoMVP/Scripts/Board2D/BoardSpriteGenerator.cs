using System.Collections.Generic;
using UnityEngine;

namespace Ludo.Board2D
{
    public static class BoardSpriteGenerator
    {
        public static Sprite CreateSquareSprite(int size = 64, Color? fillColor = null, Color? borderColor = null, int borderWidth = 2)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var fill = fillColor ?? Color.white;
            var border = borderColor ?? new Color(0.2f, 0.2f, 0.2f, 0.35f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isBorder = x < borderWidth || x >= size - borderWidth || y < borderWidth || y >= size - borderWidth;
                    tex.SetPixel(x, y, isBorder ? border : fill);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        
        public static Sprite CreateCircleSprite(int size = 128, bool isRing = false)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float radius = (size / 2f) - 2f;
            Vector2 center = new(size / 2f, size / 2f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                    if (isRing)
                    {
                        bool inRing = dist <= radius && dist >= radius * 0.72f;
                        tex.SetPixel(x, y, inRing ? Color.white : Color.clear);
                    }
                    else
                    {
                        tex.SetPixel(x, y, (dist <= radius) ? Color.white : Color.clear);
                    }
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

public static Sprite CreateRoundedSquareSprite(int size = 128, int cornerRadius = 16, Color? fillColor = null, Color? borderColor = null, int borderWidth = 3)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var fill = fillColor ?? Color.white;
            var border = borderColor ?? new Color(0.15f, 0.15f, 0.15f, 0.4f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = GetRoundedBoxDistance(x, y, size, size, cornerRadius);
                    if (dist > 0f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else if (dist > -borderWidth)
                    {
                        tex.SetPixel(x, y, border);
                    }
                    else
                    {
                        tex.SetPixel(x, y, fill);
                    }
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        public static Sprite CreateStarTileSprite(Color baseColor, Color starColor, int size = 128)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 center = new(size / 2f, size / 2f);
            float outerR = size * 0.36f;
            float innerR = size * 0.16f;
            var starVerts = GetStarVertices(center, outerR, innerR);
            var starBorderVerts = GetStarVertices(center, outerR + 2.5f, innerR + 1.5f);
            var starBorderColor = new Color(starColor.r * 0.6f, starColor.g * 0.5f, 0.1f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new(x + 0.5f, y + 0.5f);

                    // Tile border
                    bool isBorder = x < 3 || x >= size - 3 || y < 3 || y >= size - 3;
                    if (isBorder)
                    {
                        tex.SetPixel(x, y, new Color(0.2f, 0.2f, 0.2f, 0.4f));
                        continue;
                    }

                    if (IsPointInPolygon(p, starVerts))
                    {
                        // Star fill with subtle highlight
                        float grad = 1.0f - (Vector2.Distance(p, center) / outerR) * 0.25f;
                        tex.SetPixel(x, y, starColor * grad);
                    }
                    else if (IsPointInPolygon(p, starBorderVerts))
                    {
                        tex.SetPixel(x, y, starBorderColor);
                    }
                    else
                    {
                        tex.SetPixel(x, y, baseColor);
                    }
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        public static Sprite CreateArrowTileSprite(Color baseColor, Color arrowColor, int direction, int size = 128)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 center = new(size / 2f, size / 2f);
            float angleDeg = -direction * 90f;
            float cos = Mathf.Cos(angleDeg * Mathf.Deg2Rad);
            float sin = Mathf.Sin(angleDeg * Mathf.Deg2Rad);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isBorder = x < 3 || x >= size - 3 || y < 3 || y >= size - 3;
                    if (isBorder)
                    {
                        tex.SetPixel(x, y, new Color(0.2f, 0.2f, 0.2f, 0.45f));
                        continue;
                    }

                    Vector2 local = new(x + 0.5f - center.x, y + 0.5f - center.y);
                    Vector2 rot = new(local.x * cos - local.y * sin, local.x * sin + local.y * cos);

                    bool insideArrow = IsInsideArrow(rot, size, 0f);
                    bool insideBorder = IsInsideArrow(rot, size, 2.5f);

                    if (insideArrow)
                    {
                        tex.SetPixel(x, y, arrowColor);
                    }
                    else if (insideBorder)
                    {
                        tex.SetPixel(x, y, new Color(0.15f, 0.15f, 0.15f, 0.8f));
                    }
                    else
                    {
                        tex.SetPixel(x, y, baseColor);
                    }
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        public static Sprite CreateCenterHomeSprite(Color red, Color green, Color yellow, Color blue, int size = 256)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 center = new(size / 2f, size / 2f);
            float starRadius = size * 0.12f;
            var starVerts = GetStarVertices(center, starRadius, starRadius * 0.45f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - center.x;
                    float dy = (y + 0.5f) - center.y;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    // Central Gold Star & Disk
                    if (dist <= size * 0.16f)
                    {
                        if (IsPointInPolygon(new Vector2(x + 0.5f, y + 0.5f), starVerts))
                        {
                            tex.SetPixel(x, y, Color.white);
                        }
                        else if (dist <= size * 0.14f)
                        {
                            tex.SetPixel(x, y, new Color(0.95f, 0.80f, 0.20f));
                        }
                        else
                        {
                            tex.SetPixel(x, y, new Color(0.3f, 0.25f, 0.1f));
                        }
                        continue;
                    }

                    // Seam divider line along diagonals
                    if (Mathf.Abs(Mathf.Abs(dx) - Mathf.Abs(dy)) < 2.0f)
                    {
                        tex.SetPixel(x, y, new Color(0.18f, 0.18f, 0.20f));
                        continue;
                    }

                    // 4 Colored Quadrants
                    Color wedgeColor;
                    if (dy < 0 && Mathf.Abs(dx) < -dy) wedgeColor = red;
                    else if (dx < 0 && Mathf.Abs(dy) < -dx) wedgeColor = green;
                    else if (dy > 0 && Mathf.Abs(dx) < dy) wedgeColor = yellow;
                    else wedgeColor = blue;

                    // Subtle radial vignette towards edges
                    float vignette = 1.0f - (dist / (size * 0.7f)) * 0.15f;
                    tex.SetPixel(x, y, wedgeColor * vignette);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        public static Sprite CreatePawnSprite(Color color, int size = 128)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 center = new(size / 2f, size / 2f);
            float maxR = (size / 2f) - 4f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - center.x;
                    float dy = (y + 0.5f) - center.y;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    if (dist > maxR)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    // Outer dark drop rim
                    if (dist >= maxR - 4f)
                    {
                        tex.SetPixel(x, y, new Color(0.1f, 0.1f, 0.12f, 0.85f));
                        continue;
                    }

                    // Metallic rim
                    if (dist >= maxR - 8f)
                    {
                        tex.SetPixel(x, y, new Color(0.92f, 0.88f, 0.75f, 1f));
                        continue;
                    }

                    // Inner golden ring
                    if (dist >= maxR * 0.50f && dist <= maxR * 0.58f)
                    {
                        tex.SetPixel(x, y, new Color(1.0f, 0.95f, 0.70f, 0.95f));
                        continue;
                    }

                    // 3D Spherical body lighting (light from top-left)
                    float lx = dx + maxR * 0.35f;
                    float ly = dy - maxR * 0.35f;
                    float lightDist = Mathf.Sqrt(lx * lx + ly * ly);
                    float lightFactor = Mathf.Clamp01(1.25f - (lightDist / (maxR * 1.2f)));

                    Color shaded = color * (0.6f + 0.55f * lightFactor);

                    // Specular highlight spot
                    if (lightDist < maxR * 0.22f)
                    {
                        float spec = 1.0f - (lightDist / (maxR * 0.22f));
                        shaded = Color.Lerp(shaded, Color.white, spec * 0.85f);
                    }

                    // Central gem core
                    if (dist < maxR * 0.30f)
                    {
                        float coreLight = Mathf.Clamp01(1.3f - (lightDist / (maxR * 0.5f)));
                        shaded = Color.Lerp(shaded * 1.15f, Color.white, (1.0f - dist / (maxR * 0.30f)) * 0.35f);
                    }

                    tex.SetPixel(x, y, shaded);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        public static Sprite CreateSelectionRingSprite(int size = 128)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 center = new(size / 2f, size / 2f);
            float outerR = (size / 2f) - 2f;
            float innerR = outerR * 0.75f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                    if (dist <= outerR && dist >= innerR)
                    {
                        float angle = Mathf.Atan2(y - center.y, x - center.x);
                        // Dashed golden glowing ring
                        bool dash = Mathf.Sin(angle * 6f) > -0.2f;
                        if (dash)
                        {
                            tex.SetPixel(x, y, new Color(1.0f, 0.90f, 0.25f, 0.95f));
                        }
                        else
                        {
                            tex.SetPixel(x, y, Color.clear);
                        }
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        public static Sprite CreateSelectionArrowSprite(Color color, int size = 64)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 center = new(size / 2f, size / 2f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 local = new(x + 0.5f - center.x, y + 0.5f - center.y);
                    // Arrow pointing DOWN towards pawn
                    Vector2 rot = new(local.x, -local.y);

                    bool insideArrow = IsInsideArrow(rot, size, 0f);
                    bool insideBorder = IsInsideArrow(rot, size, 2f);

                    if (insideArrow)
                    {
                        tex.SetPixel(x, y, color);
                    }
                    else if (insideBorder)
                    {
                        tex.SetPixel(x, y, new Color(0.1f, 0.1f, 0.1f, 0.85f));
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        public static Sprite CreateDiceFaceSprite(int pipCount, int size = 128)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pipCenters = GetDicePipCenters(pipCount, size);
            float pipRadius = (pipCount == 1) ? (size * 0.13f) : (size * 0.09f);
            Color pipColor = (pipCount == 1 || pipCount == 5)
                ? new Color(0.85f, 0.18f, 0.18f)
                : new Color(0.18f, 0.22f, 0.28f);

            int cornerRadius = 20;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = GetRoundedBoxDistance(x, y, size, size, cornerRadius);
                    if (dist > 0f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    // Border & 3D shadow on bottom edge
                    if (dist > -3.5f)
                    {
                        tex.SetPixel(x, y, new Color(0.70f, 0.74f, 0.80f));
                        continue;
                    }
                    if (y < 6)
                    {
                        tex.SetPixel(x, y, new Color(0.78f, 0.80f, 0.85f));
                        continue;
                    }

                    // Check if inside any pip
                    bool isPip = false;
                    for (int p = 0; p < pipCenters.Count; p++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), pipCenters[p]);
                        if (d <= pipRadius)
                        {
                            // Inset spherical pip shading
                            float pipLight = 0.85f + 0.35f * ((y - pipCenters[p].y) / pipRadius);
                            Color pCol = (pipCount == 5 && p == 2) ? new Color(0.85f, 0.18f, 0.18f) : pipColor;
                            tex.SetPixel(x, y, pCol * pipLight);
                            isPip = true;
                            break;
                        }
                    }

                    if (isPip) continue;

                    // Clean white-ivory gradient
                    float bgGrad = 0.95f + 0.05f * (y / (float)size);
                    tex.SetPixel(x, y, new Color(bgGrad, bgGrad, bgGrad * 0.98f));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static List<Vector2> GetDicePipCenters(int count, int size)
        {
            var list = new List<Vector2>();
            float c = size / 2f;
            float left = size * 0.28f;
            float right = size * 0.72f;
            float bot = size * 0.28f;
            float top = size * 0.72f;

            switch (count)
            {
                case 1:
                    list.Add(new Vector2(c, c));
                    break;
                case 2:
                    list.Add(new Vector2(left, top));
                    list.Add(new Vector2(right, bot));
                    break;
                case 3:
                    list.Add(new Vector2(left, top));
                    list.Add(new Vector2(c, c));
                    list.Add(new Vector2(right, bot));
                    break;
                case 4:
                    list.Add(new Vector2(left, top));
                    list.Add(new Vector2(right, top));
                    list.Add(new Vector2(left, bot));
                    list.Add(new Vector2(right, bot));
                    break;
                case 5:
                    list.Add(new Vector2(left, top));
                    list.Add(new Vector2(right, top));
                    list.Add(new Vector2(c, c));
                    list.Add(new Vector2(left, bot));
                    list.Add(new Vector2(right, bot));
                    break;
                case 6:
                    list.Add(new Vector2(left, top));
                    list.Add(new Vector2(right, top));
                    list.Add(new Vector2(left, c));
                    list.Add(new Vector2(right, c));
                    list.Add(new Vector2(left, bot));
                    list.Add(new Vector2(right, bot));
                    break;
            }
            return list;
        }

        private static bool IsInsideArrow(Vector2 p, float size, float margin)
        {
            float halfW = (size * 0.24f) + margin;
            float tipY = (size * 0.38f) + margin;
            float headBaseY = -margin;
            float shaftW = (size * 0.10f) + margin;
            float shaftBottomY = -(size * 0.36f) - margin;

            // Head triangle
            if (p.y >= headBaseY && p.y <= tipY)
            {
                float progress = (tipY - p.y) / (tipY - headBaseY);
                if (Mathf.Abs(p.x) <= halfW * progress) return true;
            }

            // Shaft rectangle
            if (p.y >= shaftBottomY && p.y <= headBaseY)
            {
                if (Mathf.Abs(p.x) <= shaftW) return true;
            }

            return false;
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

        private static Vector2[] GetStarVertices(Vector2 center, float outerR, float innerR)
        {
            var verts = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = (i * 36f - 90f) * Mathf.Deg2Rad;
                float r = (i % 2 == 0) ? outerR : innerR;
                verts[i] = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            }
            return verts;
        }

        private static bool IsPointInPolygon(Vector2 p, Vector2[] vertices)
        {
            bool inside = false;
            for (int i = 0, j = vertices.Length - 1; i < vertices.Length; j = i++)
            {
                if (((vertices[i].y > p.y) != (vertices[j].y > p.y)) &&
                    (p.x < (vertices[j].x - vertices[i].x) * (p.y - vertices[i].y) / (vertices[j].y - vertices[i].y) + vertices[i].x))
                {
                    inside = !inside;
                }
            }
            return inside;
        }
    }
}
