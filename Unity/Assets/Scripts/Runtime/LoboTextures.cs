using System;
using UnityEngine;

namespace Lobo.UnityRuntime
{
    // Procedural runtime textures for the 3D noir office and UI suspect cards.
    // Eliminates heavy external image assets and guarantees crisp WebGL loading.
    public static class LoboTextures
    {
        public static Texture2D CreateWood(int size = 128)
        {
            var tex = NewTex("LOBO Wood", size, size, TextureWrapMode.Repeat, true);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float v = y / (float)size;
                    float grain = Mathf.PerlinNoise(u * 3.5f, v * 22f) * 0.6f
                                + Mathf.Sin((v * 28f + Mathf.PerlinNoise(u * 4f, v * 4f) * 4f)) * 0.12f;
                    float streak = Mathf.PerlinNoise(u * 14f, v * 2.5f) * 0.18f;
                    float lum = Mathf.Clamp01(0.28f + grain * 0.45f + streak * 0.35f);
                    px[y * size + x] = new Color32(
                        ToByte(lum * 0.48f),
                        ToByte(lum * 0.29f),
                        ToByte(lum * 0.17f),
                        255);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        public static Texture2D CreateCork(int size = 128)
        {
            var tex = NewTex("LOBO Cork", size, size, TextureWrapMode.Repeat, true);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float v = y / (float)size;
                    float coarse = Mathf.PerlinNoise(u * 10f, v * 10f);
                    float fine = Hash2(x, y);
                    float v1 = Mathf.Clamp01(0.25f + coarse * 0.42f + fine * 0.22f);
                    px[y * size + x] = new Color32(
                        ToByte(v1 * 0.56f),
                        ToByte(v1 * 0.36f),
                        ToByte(v1 * 0.22f),
                        255);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        public static Texture2D CreatePaper(int size = 128)
        {
            var tex = NewTex("LOBO Paper", size, size, TextureWrapMode.Clamp);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                bool rule = (y > 14 && y < size - 10 && y % 12 == 0);
                for (int x = 0; x < size; x++)
                {
                    float edge = Mathf.Min(
                        Mathf.Min(x, size - 1 - x),
                        Mathf.Min(y, size - 1 - y)) / 18f;
                    float vignette = Mathf.Lerp(0.76f, 1.0f, Mathf.Clamp01(edge));
                    float fiber = 0.94f + (Hash2(x, y) - 0.5f) * 0.08f;
                    float r = 0.86f * fiber * vignette;
                    float g = 0.80f * fiber * vignette;
                    float b = 0.66f * fiber * vignette;
                    if (rule && x > 10 && x < size - 10)
                    {
                        r *= 0.82f;
                        g *= 0.82f;
                        b *= 0.80f;
                    }
                    px[y * size + x] = new Color32(ToByte(r), ToByte(g), ToByte(b), 255);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        public static Texture2D CreateConcrete(int size = 128)
        {
            var tex = NewTex("LOBO Concrete", size, size, TextureWrapMode.Repeat, true);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float v = y / (float)size;
                    float patch = Mathf.PerlinNoise(u * 6f, v * 6f);
                    float grit = Hash2(x, y) * 0.14f;
                    float val = Mathf.Clamp01(0.08f + patch * 0.14f + grit);
                    px[y * size + x] = new Color32(
                        ToByte(val * 0.88f),
                        ToByte(val * 0.96f),
                        ToByte(val * 1.12f),
                        255);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        public static Texture2D CreateWornEnamel(int size = 192)
        {
            var tex = NewTex("LOBO Worn Enamel", size, size, TextureWrapMode.Repeat, true);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size, v = y / (float)size;
                float patch = Mathf.PerlinNoise(u * 7.5f, v * 8.5f);
                float grain = Hash2(x, y) * .16f;
                bool scratch = Hash2(x / 2, y / 17) > .986f && patch > .38f;
                float shade = Mathf.Clamp01(.34f + patch * .31f + grain);
                Color c = scratch
                    ? new Color(.53f,.59f,.57f)
                    : new Color(shade*.58f,shade*.72f,shade*.69f);
                px[y * size + x] = new Color32(ToByte(c.r),ToByte(c.g),ToByte(c.b),255);
            }
            tex.SetPixels32(px);tex.Apply(true,true);return tex;
        }

        public static Texture2D CreateFrost(int size = 128)
        {
            var tex = NewTex("LOBO Courtyard Frost", size, size, TextureWrapMode.Repeat, true);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u=x/(float)size,v=y/(float)size;
                float cloud=Mathf.PerlinNoise(u*9f,v*9f);
                float grain=Hash2(x,y)*.12f;
                float frost=Mathf.Clamp01(.72f+cloud*.19f+grain);
                if (Hash2(x/3,y/3)>.91f) frost=Mathf.Min(1f,frost+.08f);
                px[y*size+x]=new Color32(ToByte(frost*.82f),ToByte(frost*.91f),ToByte(frost),255);
            }
            tex.SetPixels32(px);tex.Apply(true,true);return tex;
        }

        public static Texture2D CreateParkPavers(int size = 192)
        {
            var tex = NewTex("LOBO Park Pavers", size, size, TextureWrapMode.Repeat, true);
            var px = new Color32[size * size];
            int tile = Mathf.Max(12,size/4);
            for (int y=0;y<size;y++)
            for (int x=0;x<size;x++)
            {
                int row=y/tile, col=(x/tile)+(row%2);
                int dx=x%tile,dy=y%tile;
                bool grout=dx<3||dy<3;
                float weather=Mathf.PerlinNoise(x/(float)size*8f,y/(float)size*8f);
                float grain=(Hash2(x,y)-.5f)*.10f;
                float lum=Mathf.Clamp01(.43f+weather*.20f+grain);
                if(grout)lum*=.53f;
                if(Hash2(x/3,y/3)>.992f)lum*=.72f;
                px[y*size+x]=new Color32(ToByte(lum*.94f),ToByte(lum*.96f),ToByte(lum),255);
            }
            tex.SetPixels32(px);tex.Apply(true,true);return tex;
        }

        public static Texture2D CreatePlaygroundRubber(int size = 160)
        {
            var tex = NewTex("LOBO Playground Rubber", size, size, TextureWrapMode.Repeat, true);
            var px = new Color32[size * size];
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                float u=x/(float)size,v=y/(float)size;
                float cloud=Mathf.PerlinNoise(u*12f,v*12f);
                float speck=Hash2(x,y);
                float wear=Mathf.PerlinNoise(u*3f,v*21f)*.08f;
                float lum=Mathf.Clamp01(.36f+cloud*.20f+wear+(speck>.985f?.12f:0f));
                px[y*size+x]=new Color32(ToByte(lum*.58f),ToByte(lum*.77f),ToByte(lum*.56f),255);
            }
            tex.SetPixels32(px);tex.Apply(true,true);return tex;
        }

        // 2x2 worn terrazzo squares per repeat. Mips and anisotropic sampling
        // stop the small floor pattern shimmering when seen at a shallow angle.
        public static Texture2D CreateOfficeTiles(int size=256)
        {
            var tex=new Texture2D(size,size,TextureFormat.RGBA32,true,false);
            tex.name="LOBO Urząd / lastryko";tex.wrapMode=TextureWrapMode.Repeat;
            tex.filterMode=FilterMode.Trilinear;tex.anisoLevel=4;
            var px=new Color32[size*size];int tile=size/2;
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                int dx=x%tile,dy=y%tile;bool grout=dx<2||dy<2||dx>=tile-2||dy>=tile-2;
                float noise=(Hash2(x,y)-.5f)*.10f;
                float pebble=Hash2(x/2,y/2) > .78f ? .08f : 0f;
                float luminance=grout ? .25f : ((x/tile+y/tile)%2==0 ? .58f : .49f)+noise+pebble;
                px[y*size+x]=new Color32(ToByte(luminance*.99f),ToByte(luminance*.98f),ToByte(luminance*.92f),255);
            }
            tex.SetPixels32(px);tex.Apply(true,true);return tex;
        }

        public static Texture2D CreateRainStreaks(int width = 128, int height = 256)
        {
            var tex = NewTex("LOBO Rain", width, height, TextureWrapMode.Repeat);
            var px = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float colSeed = Hash2(x / 2, 13);
                    float streak = 0f;
                    if (colSeed > 0.72f)
                    {
                        float phase = ((y + Mathf.RoundToInt(colSeed * height * 2f)) % 64) / 64f;
                        if (phase > 0.35f) streak = Mathf.InverseLerp(0.35f, 0.98f, phase);
                    }
                    float shimmer = Hash2(x, y) * 0.08f;
                    byte a = ToByte(Mathf.Clamp01(streak * 0.72f + shimmer));
                    px[y * width + x] = new Color32(190, 224, 240, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        public static Texture2D CreatePortrait(string seed, Color accent, int size = 72)
        {
            var tex = NewTex("LOBO Portrait " + (seed ?? "x"), size, size, TextureWrapMode.Clamp);
            var px = new Color32[size * size];
            int h = StableHash(seed);
            float headWidth = 0.16f + (h % 5) * 0.012f;
            float headHeight = 0.21f + ((h / 7) % 4) * 0.012f;
            float shoulderWidth = 0.36f + ((h / 13) % 4) * 0.025f;
            bool hasHat = (h % 3) == 0;
            bool hasCollar = ((h / 5) % 2) == 0;
            Color bgTop = new Color(0.06f, 0.07f, 0.09f);
            Color bgBot = new Color(accent.r * 0.22f, accent.g * 0.22f, accent.b * 0.24f);
            Color silhouette = new Color(0.03f, 0.03f, 0.04f);
            Color rim = Color.Lerp(new Color(0.85f, 0.82f, 0.75f), accent, 0.55f);

            for (int y = 0; y < size; y++)
            {
                float ny = y / (float)(size - 1);
                bool stripe = (y % 9 == 0) && (ny > 0.12f && ny < 0.88f);
                for (int x = 0; x < size; x++)
                {
                    float nx = x / (float)(size - 1);
                    float dx = nx - 0.5f;
                    Color c = Color.Lerp(bgBot, bgTop, ny);
                    if (stripe) c = Color.Lerp(c, new Color(1f, 1f, 1f), 0.035f);

                    // Radial rim halo behind suspect
                    float distCenter = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.5f, 0.58f));
                    c = Color.Lerp(c, rim * 0.35f, Mathf.Clamp01(1f - distCenter * 2.1f) * 0.55f);

                    // Shoulders
                    float sy = ny / 0.38f;
                    bool inBody = ny < 0.38f && Mathf.Abs(dx) < shoulderWidth * (1.0f - sy * 0.35f);
                    // Head oval
                    float hx = dx / headWidth;
                    float hy = (ny - 0.60f) / headHeight;
                    float headDist = hx * hx + hy * hy;
                    bool inHead = headDist < 1.0f;
                    bool inHat = hasHat && ((ny > 0.74f && ny < 0.79f && Mathf.Abs(dx) < headWidth * 1.48f)
                                         || (ny >= 0.79f && ny < 0.88f && Mathf.Abs(dx) < headWidth * 0.92f));
                    bool inCollar = hasCollar && ny > 0.25f && ny < 0.40f && Mathf.Abs(dx) < 0.11f;

                    if (inBody || inHead || inHat)
                    {
                        c = silhouette;
                        if (inHead && dx > headWidth * 0.45f && headDist > 0.62f)
                            c = Color.Lerp(silhouette, rim, 0.72f);
                        if (inCollar)
                            c = Color.Lerp(silhouette, new Color(0.84f, 0.82f, 0.78f), 0.65f);
                    }

                    // Thin sepia border frame
                    if (x < 2 || y < 2 || x >= size - 2 || y >= size - 2)
                        c = Color.Lerp(accent, new Color(0.18f, 0.15f, 0.12f), 0.55f);

                    px[y * size + x] = new Color32(ToByte(c.r), ToByte(c.g), ToByte(c.b), 255);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        // --- Rich procedural surface textures for Bulwar Ikara (0 bytes in WebGL .data) ---

        public static Texture2D CreatePanelBlock(int size = 256)
        {
            var tex = NewTex("LOBO Wielka Plyta", size, size, TextureWrapMode.Repeat, true);
            var px = new Color32[size * size];
            int seamX = size / 2;
            int seamY = size / 2;
            // Runoff starts at panel joints. Sample one rain mask per column.
            var runoff=new float[size];
            for(int x=0;x<size;x++)runoff[x]=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.48f,.78f,Mathf.PerlinNoise(x*.095f,8.2f)));
            for (int y = 0; y < size; y++)
            {
                int dy = y % seamY;
                float streakSeed = Mathf.PerlinNoise(0.3f, y * 0.02f);
                for (int x = 0; x < size; x++)
                {
                    int dx = x % seamX;
                    float u = x / (float)size, v = y / (float)size;
                    bool joint = dx < 3 || dx > seamX - 2 || dy < 3 || dy > seamY - 2;
                    float panelVar = (((x / seamX) * 13 + (y / seamY) * 7) % 5 - 2) * 0.018f;
                    float macro = Mathf.PerlinNoise(u * 5.2f, v * 5.2f) * 0.14f;
                    float grit = (Hash2(x, y) - 0.5f) * 0.07f;
                    float drip = Mathf.PerlinNoise(u * 18f, v * 2.2f) * 0.11f * (1f - v);
                    float lum = Mathf.Clamp01(0.46f + panelVar + macro + grit - drip * 0.65f + streakSeed * 0.03f);
                    float moss = Mathf.Max(0f, Mathf.PerlinNoise(u * 9f + 4f, v * 9f) - 0.62f) * (dy < 16 ? 0.55f : 0.12f);
                    float edge=Mathf.Min(Mathf.Min(dx,seamX-dx),Mathf.Min(dy,seamY-dy));
                    float wet=runoff[x]*Mathf.Pow((float)dy/seamY,3f);
                    lum-=wet*(.057f+.025f*grit);
                    if (joint) lum *= 0.54f;
                    else if(edge<5f)lum+=dy<5||dx<5?.047f:-.027f;
                    float r = lum * (0.98f - moss * 0.25f);
                    float g = lum * (0.96f + moss * 0.08f);
                    float b = lum * (0.89f - moss * 0.30f);
                    px[y * size + x] = new Color32(ToByte(r), ToByte(g), ToByte(b), 255);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        public static Texture2D CreateWindowTexture(int size = 128, bool lit = true, int variant = 0)
        {
            var tex = NewTex("LOBO Window " + (lit ? "Lit" : "Dark") + variant, size, size, TextureWrapMode.Clamp, true);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = y / (float)(size - 1);
                for (int x = 0; x < size; x++)
                {
                    float nx = x / (float)(size - 1);
                    bool frame = x < 6 || x >= size - 6 || y < 6 || y >= size - 6 || Mathf.Abs(x - size / 2) < 3 || (ny > 0.66f && ny < 0.70f);
                    if (frame)
                    {
                        px[y * size + x] = new Color32(52, 58, 62, 255);
                        continue;
                    }
                    if (lit)
                    {
                        float glow = Mathf.Clamp01(1.05f - Vector2.Distance(new Vector2(nx, ny), new Vector2(0.5f, 0.38f)) * 0.95f);
                        float curtain = (variant % 2 == 0 && (nx < 0.22f || nx > 0.78f))
                            ? 0.58f + 0.14f * Mathf.Sin(nx * 55f)
                            : (variant % 3 == 1 && ny > 0.58f + 0.05f * Mathf.Sin(nx * 40f)) ? 0.52f : 1.0f;
                        float blind = (variant == 2 && ny > 0.4f && (y % 6 < 2)) ? 0.42f : 1.0f;
                        float r = Mathf.Lerp(0.44f, 1.00f, glow) * curtain * blind;
                        float g = Mathf.Lerp(0.24f, 0.74f, glow) * curtain * blind;
                        float b = Mathf.Lerp(0.10f, 0.36f, glow) * curtain * blind;
                        px[y * size + x] = new Color32(ToByte(r), ToByte(g), ToByte(b), 255);
                    }
                    else
                    {
                        float reflect = Mathf.Clamp01(0.18f + (1f - ny) * 0.22f + Mathf.PerlinNoise(nx * 4f + variant, ny * 6f) * 0.15f);
                        bool glint = Mathf.Abs((nx * 1.1f + ny * 0.9f) - 0.85f) < 0.08f;
                        float r = reflect * 0.35f + (glint ? 0.10f : 0f);
                        float g = reflect * 0.58f + (glint ? 0.14f : 0f);
                        float b = reflect * 0.80f + (glint ? 0.18f : 0f);
                        px[y * size + x] = new Color32(ToByte(r), ToByte(g), ToByte(b), 255);
                    }
                }
            }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        // Four domestic window scenes in one padded atlas. Frame and mullion
        // dimensions remain proportional at every device tier. Same two
        // facade material draws, not a separate texture/renderer per flat.
        public static Texture2D CreateResidentialWindowAtlas(int tileSize,bool lit)
        {
            tileSize=Mathf.Clamp(tileSize,64,256);
            const int pad=4;
            int size=tileSize*2;
            var tex=NewTex(lit?"LOBO / mieszkania po zmroku":"LOBO / zamknięte okna",size,size,TextureWrapMode.Clamp,true);
            var px=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                int variant=(x/tileSize)+2*(y/tileSize);
                float u=Mathf.Clamp01((x%tileSize-pad)/(float)(tileSize-2*pad-1));
                float v=Mathf.Clamp01((y%tileSize-pad)/(float)(tileSize-2*pad-1));
                bool frame=u<.036f||u>.964f||v<.04f||v>.96f||Mathf.Abs(u-.5f)<.013f||
                    Mathf.Abs(v-.68f)<.013f;
                Color c;
                if(frame)c=new Color(.14f,.16f,.16f);
                else if(lit){
                    float warmth=variant==2?.82f:variant==3?.94f:1f;
                    float glow=Mathf.Clamp01(1.02f-Vector2.Distance(new Vector2(u,v),new Vector2(.53f,.47f))*.92f);
                    c=Color.Lerp(new Color(.35f,.20f,.105f),new Color(.97f,.71f,.38f),glow)*warmth;
                    // Half-open lace, closed drapes, Venetian blinds and a
                    // small apartment lamp behind the glass look distinct.
                    float fold=.82f+.15f*Mathf.Sin(u*73f+v*.45f);
                    if(variant==0&&(u<.21f+v*.055f||u>.79f-v*.055f))
                        c*=.77f*fold;
                    else if(variant==1)
                        c*=.48f+fold*.29f+.07f*Mathf.Sin(v*21f);
                    else if(variant==2&&v>.40f)
                        c*=Mathf.Repeat(v*19f,1f)<.27f?.31f:.76f;
                    else if(variant==3){
                        float lamp=Mathf.Abs(u-.69f);
                        if(v>.34f&&v<.55f&&lamp<Mathf.Lerp(.123f,.075f,(v-.34f)/.21f))
                            c=Color.Lerp(c,new Color(.99f,.85f,.55f),.8f);
                        else if(v>.10f&&v<.34f&&lamp<.02f)c*=.38f;
                        if(v<.18f)c*=.64f;
                    }
                    c=Color.Lerp(c,new Color(.38f,.43f,.50f),Mathf.Clamp01((u+v*.43f-.99f)*.39f));
                }
                else{
                    float t=(1f-v)*.55f+Mathf.PerlinNoise(u*4f+variant*3.1f,v*5f)*.25f;
                    c=Color.Lerp(new Color(.065f,.105f,.17f),new Color(.25f,.37f,.50f),t);
                    float gleam=Mathf.Pow(Mathf.Clamp01(1f-Mathf.Abs(u*.91f+v*.57f-.88f)*9f),2f);
                    c+=new Color(.065f,.090f,.12f)*gleam;
                    if(variant==1&&(u<.28f||u>.76f))c*=.66f+.18f*Mathf.Sin(u*63f);
                    if(variant==2&&v>.25f)c*=Mathf.Repeat(v*21f,1f)<.25f?.53f:.85f;
                    if(variant==3&&(u<.50f||v<.20f))c*=.59f;
                }
                float grain=(Hash2(x,y)-.5f)*.018f;
                px[y*size+x]=new Color32(ToByte(c.r+grain),ToByte(c.g+grain),ToByte(c.b+grain),255);
            }
            tex.SetPixels32(px);tex.Apply(true,true);return tex;
        }

        // Soft lens feather, only for the nearest active street lamps.
        // Zero alpha outside the circle avoids a rectangular sprite artifact.
        public static Texture2D CreateStreetHalo(int size=64)
        {
            size=Mathf.Clamp(size,32,128);
            var tex=NewTex("LOBO / soczewka światła",size,size,TextureWrapMode.Clamp);
            var px=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                float r=new Vector2((x+.5f-size*.5f)/(size*.5f),(y+.5f-size*.5f)/(size*.5f)).magnitude;
                float alpha=Mathf.Pow(Mathf.Clamp01(1f-r),2.6f)*.48f;
                float core=Mathf.Clamp01(1f-r*2.7f);
                var c=Color.Lerp(new Color(1f,.57f,.22f),new Color(1f,.87f,.62f),core);
                px[y*size+x]=new Color32(ToByte(c.r),ToByte(c.g),ToByte(c.b),ToByte(alpha));
            }
            tex.SetPixels32(px);tex.Apply(false,true);return tex;
        }

        // Shared, periodic ripple texture and tangent-space normal map for
        // fountain and pond. No screen-space reflection/render texture.
        public static Texture2D CreateParkWaterSurface(int size=128,bool normal=false)
        {
            size=Mathf.Clamp(size,64,256);
            var tex=new Texture2D(size,size,TextureFormat.RGBA32,true,normal){
                name=normal?"LOBO / normalna wody":"LOBO / spokojna woda",
                wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=4
            };
            var px=new Color32[size*size];const float tau=6.28318530718f;
            float Height(float u,float v)
            {
                return .12f*Mathf.Sin(tau*(u*3f+v*2f+.17f*Mathf.Sin(tau*v)))+
                    .065f*Mathf.Sin(tau*(u*7f-v*3f+.08f*Mathf.Cos(tau*u*2f)))+
                    .035f*Mathf.Cos(tau*(u*11f+v*6f));
            }
            float step=1f/size;
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                float u=(x+.5f)/size,v=(y+.5f)/size;
                if(normal){
                    float dx=(Height(u+step,v)-Height(u-step,v))*size*.5f;
                    float dy=(Height(u,v+step)-Height(u,v-step))*size*.5f;
                    var n=new Vector3(-dx*.056f,-dy*.056f,1f).normalized;
                    px[y*size+x]=new Color32(ToByte(n.x*.5f+.5f),ToByte(n.y*.5f+.5f),ToByte(n.z*.5f+.5f),255);
                }
                else{
                    float h=Height(u,v);float ripple=Mathf.Clamp01(h*.85f+.37f);
                    var c=Color.Lerp(new Color(.075f,.22f,.25f),new Color(.28f,.47f,.49f),ripple);
                    c+=new Color(.09f,.12f,.14f)*Mathf.Pow(Mathf.Clamp01(h*3f+.15f),3f);
                    px[y*size+x]=new Color32(ToByte(c.r),ToByte(c.g),ToByte(c.b),255);
                }
            }
            tex.SetPixels32(px);tex.Apply(true,true);return tex;
        }

        public static Texture2D CreateBrickWall(int size = 256)
        {
            var tex = NewTex("LOBO Brick Wall", size, size, TextureWrapMode.Repeat, true);
            var px = new Color32[size * size];
            int rowH = size / 8;
            int brickW = size / 4;
            for (int y = 0; y < size; y++)
            {
                int row = y / rowH;
                int dy = y % rowH;
                int offset = (row % 2) * (brickW / 2);
                for (int x = 0; x < size; x++)
                {
                    int col = (x + offset) / brickW;
                    int dx = (x + offset) % brickW;
                    bool mortar = dy < 3 || dx < 3;
                    float noise = (Hash2(x, y) - 0.5f) * 0.09f;
                    if (mortar)
                    {
                        float m = Mathf.Clamp01(0.38f + noise);
                        px[y * size + x] = new Color32(ToByte(m * 0.95f), ToByte(m * 0.91f), ToByte(m * 0.84f), 255);
                        continue;
                    }
                    float vary = ((col * 17 + row * 29) % 11) / 11f;
                    float r = Mathf.Clamp01(0.46f + vary * 0.22f + noise);
                    float g = Mathf.Clamp01(0.22f + vary * 0.10f + noise * 0.6f);
                    float b = Mathf.Clamp01(0.16f + vary * 0.06f + noise * 0.5f);
                    px[y * size + x] = new Color32(ToByte(r), ToByte(g), ToByte(b), 255);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        public static Texture2D CreateWetAsphalt(int size = 256)
        {
            var tex = NewTex("LOBO Wet Asphalt", size, size, TextureWrapMode.Repeat, true);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (float)size;
                    float basePatch = Mathf.PerlinNoise(u * 4.5f, v * 4.5f);
                    float aggregate = Hash2(x, y) * 0.12f;
                    float crack = Mathf.Abs(Mathf.PerlinNoise(u * 7.5f + 2f, v * 7.5f) - 0.5f) < 0.012f ? -0.08f : 0f;
                    float lum = Mathf.Clamp01(0.16f + basePatch * 0.13f + aggregate + crack);
                    bool puddle = basePatch > 0.66f;
                    byte r = ToByte(lum * (puddle ? 0.72f : 0.90f));
                    byte g = ToByte(lum * (puddle ? 0.85f : 0.96f));
                    byte b = ToByte(lum * (puddle ? 1.18f : 1.06f));
                    px[y * size + x] = new Color32(r, g, b, 255);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        public static Texture2D CreateCorrugatedMetal(int size = 192)
        {
            var tex = NewTex("LOBO Corrugated Metal", size, size, TextureWrapMode.Repeat, true);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float wave=y*(Mathf.PI*2f*12/size);
                float rib=.81f+.15f*Mathf.Sin(wave)+.04f*Mathf.Sin(2*wave);
                float lip=Mathf.Pow(Mathf.Max(0,Mathf.Cos(wave)),8f);
                for (int x = 0; x < size; x++)
                {
                    float wear = Mathf.PerlinNoise(x * 0.04f, y * 0.04f) * 0.16f;
                    float grit = (Hash2(x, y) - 0.5f) * 0.05f;
                    float rust = Mathf.Max(0f, Mathf.PerlinNoise(x * 0.03f + 9f, y * 0.02f) - 0.68f) * 0.9f;
                    float v = Mathf.Clamp01((0.40f + wear + grit) * rib + lip*.066f);
                    rust*=.42f+1.8f*(1f-(float)y/size);
                    px[y * size + x] = new Color32(
                        ToByte(v * 0.86f + rust * 0.28f),
                        ToByte(v * 0.98f + rust * 0.05f),
                        ToByte(v * 1.05f - rust * 0.10f), 255);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        public static Texture2D CreateNoticeBoardCollage(int size = 256)
        {
            var tex = NewTex("LOBO Notice Collage", size, size, TextureWrapMode.Clamp, true);
            var px = new Color32[size * size];
            // Cork base
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float c = 0.28f + Mathf.PerlinNoise(x * 0.08f, y * 0.08f) * 0.18f + Hash2(x, y) * 0.08f;
                px[y * size + x] = new Color32(ToByte(c * 0.95f), ToByte(c * 0.66f), ToByte(c * 0.40f), 255);
            }
            void Flyer(int fx, int fy, int fw, int fh, Color bg, Color accent)
            {
                for (int y = Mathf.Max(0, fy); y < Mathf.Min(size, fy + fh); y++)
                for (int x = Mathf.Max(0, fx); x < Mathf.Min(size, fx + fw); x++)
                {
                    bool header = y > fy + fh - 12 && y < fy + fh - 3 && x > fx + 4 && x < fx + fw - 4;
                    bool line = !header && y > fy + 8 && y < fy + fh - 16 && (y % 8 < 2) && x > fx + 6 && x < fx + fw - 8 - ((y * 7) % 14);
                    bool pin = Vector2.Distance(new Vector2(x, y), new Vector2(fx + fw / 2f, fy + fh - 5f)) < 4f;
                    Color c = pin ? new Color(0.85f, 0.16f, 0.14f) : header ? accent : line ? new Color(0.20f, 0.22f, 0.24f) : bg;
                    px[y * size + x] = new Color32(ToByte(c.r), ToByte(c.g), ToByte(c.b), 255);
                }
            }
            Flyer(12, 132, 68, 108, new Color(0.92f, 0.88f, 0.75f), new Color(0.75f, 0.18f, 0.14f));
            Flyer(92, 146, 76, 94, new Color(0.96f, 0.84f, 0.42f), new Color(0.18f, 0.24f, 0.30f));
            Flyer(180, 124, 62, 114, new Color(0.84f, 0.90f, 0.86f), new Color(0.12f, 0.42f, 0.36f));
            Flyer(22, 18, 96, 96, new Color(0.95f, 0.92f, 0.84f), new Color(0.14f, 0.30f, 0.56f));
            Flyer(132, 22, 104, 88, new Color(0.92f, 0.78f, 0.62f), new Color(0.62f, 0.14f, 0.14f));
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        public static Texture2D CreateTreeBark(int size = 128)
        {
            var tex = NewTex("LOBO Tree Bark", size, size, TextureWrapMode.Repeat, true);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float groove = Mathf.PerlinNoise(x * 0.22f, y * 0.04f) * 0.5f + Mathf.PerlinNoise(x * 0.08f, y * 0.12f) * 0.3f;
                float lum = Mathf.Clamp01(0.22f + groove * 0.42f + (Hash2(x, y) - 0.5f) * 0.08f);
                px[y * size + x] = new Color32(ToByte(lum * 0.85f), ToByte(lum * 0.62f), ToByte(lum * 0.42f), 255);
            }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        // A single mipmapped sheet shared by the three bus shelter panes.
        public static Texture2D CreateStopGlass()
        {
            const int size=128;
            var tex=NewTex("LOBO / szkło przystanku",size,size,TextureWrapMode.Clamp,true);
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                float u=(x+.5f)/size,v=(y+.5f)/size;
                float edge=Mathf.Min(Mathf.Min(u,1-u),Mathf.Min(v,1-v));
                float seal=Mathf.Clamp01(1-23*edge);
                float streak=Hash2(x,17)*Mathf.Clamp01((v-.43f)*2f);
                float mist=Mathf.Clamp01(1-4*v);
                float reflection=Mathf.Max(0,1-7*Mathf.Abs(u-v*.42f-.29f));
                float bead=Hash2(x,y)>.99f?.18f:0;
                float alpha=.067f+.13f*seal+.035f*streak+.1f*mist+.059f*reflection+bead;
                pixels[y*size+x]=new Color32(87,151,179,ToByte(alpha));
            }
            tex.SetPixels32(pixels);tex.Apply(true,true);return tex;
        }

        // Subtle, tileable micro-surface maps for the Adventure estate.
        // The map stays close to white so the existing material tint remains authoritative.
        // 0 concrete/plaster, 1 painted metal, 2 timber, 3 fabric, 4 foliage.
        public static Texture2D CreateEstateSurfaceDetail(int kind, int size = 256)
        {
            kind = Mathf.Clamp(kind, 0, 4);
            size = Mathf.Clamp(size, 64, 1024);
            var tex = NewTex("LOBO Estate Surface " + kind, size, size, TextureWrapMode.Repeat, true);
            var pixels = tex.GetPixelData<Color32>(0);
            const float tau = 6.28318530718f;

            for (int y = 0; y < size; y++)
            {
                float v = (y + .5f) / size;
                float drift = Mathf.Sin(v * tau * 3f) * .035f;
                for (int x = 0; x < size; x++)
                {
                    float u = (x + .5f) / size;
                    float grain = (Hash2(x, y) - .5f);
                    float broad = Mathf.Sin(tau * (u * 3f + drift));
                    float cross = kind==0||kind==4 ? Mathf.Sin(tau * (v * 5f + Mathf.Sin(u * tau * 2f) * .025f)) : 0f;
                    float fine = kind==1||kind==3 ? Mathf.Sin(tau * (u * 37f + v * 19f)) : 0f;
                    float value = .94f;

                    switch (kind)
                    {
                        case 0: // Mineral plaster and concrete: soft patches, grain and tiny pits.
                        {
                            float stain = Mathf.Sin(tau * (v * 2f + Mathf.Sin(u * tau * 3f) * .04f));
                            float pits = grain > .493f ? -.12f : grain < -.493f ? .055f : 0f;
                            float aggregate = Hash2(x / 4, y / 4) - .5f;
                            value += broad * .041f + cross * .022f + stain * .016f + grain * .115f + pits + .047f*aggregate;
                            break;
                        }
                        case 1: // Painted metal: directional brushing and sparse fine scratches.
                        {
                            float brush = Mathf.Sin(tau * (v * 54f + Mathf.Sin(u * tau * 2f) * .06f));
                            float scratch = Hash2(x / 2, y / 13);
                            value += brush * .026f + broad * .018f + grain * .045f;
                            if (scratch > .994f && Mathf.Abs(fine) > .25f) value -= .11f;
                            break;
                        }
                        case 2: // Timber: long flowing grain with quiet knots.
                        {
                            float flow = Mathf.Sin(tau * (v * 23f + Mathf.Sin(u * tau * 4f) * .12f));
                            float knot = Mathf.Sin(tau * (u * 2f + v * 2f));
                            float fibre = Mathf.Sin(tau * (v * 47f + .27f*flow + .08f*knot));
                            value += .025f*fibre;
                            value += flow * .052f + knot * .018f + broad * .025f + grain * .035f;
                            if (Mathf.Abs(knot) > .985f && Hash2(x / 7, y / 7) > .62f) value -= .075f;
                            break;
                        }
                        case 3: // Fabric: fine woven structure, deliberately low contrast.
                        {
                            float weave = ((x & 3) == 0 ? -.026f : .012f) + ((y & 3) == 0 ? -.022f : .010f);
                            weave += .021f*Hash2(x/3,y/2)-.012f;
                            value += weave + fine * .012f + broad * .012f + grain * .018f;
                            break;
                        }
                        default: // Foliage and organic props: irregular clustered variation.
                        {
                            float leaf = Mathf.Sin(tau * (u * 13f + Mathf.Sin(v * tau * 7f) * .09f));
                            value += leaf * .035f + cross * .025f + broad * .025f + grain * .055f;
                            break;
                        }
                    }

                    value = Mathf.Clamp(value, .72f, 1.08f);
                    // A restrained chromatic bias makes the map read naturally when tinted.
                    float red = kind == 2 ? value * 1.025f : kind == 1 ? value * .985f : value;
                    float green = kind == 4 ? value * 1.012f : value;
                    float blue = kind == 2 ? value * .955f : kind == 1 ? value * 1.012f : value;
                    pixels[y * size + x] = new Color32(ToByte(red), ToByte(green), ToByte(blue), 255);
                }
            }

            tex.filterMode = FilterMode.Trilinear;
            tex.anisoLevel = 8;
            tex.Apply(true, true);
            return tex;
        }

        // Tangent-space normal maps generated from the same material families.
        // Generated in linear space and tileable so the Standard shader can use them
        // without an image-import step or an external texture package.
        public static Texture2D CreateEstateSurfaceNormal(int kind, int size = 256, float strength = .075f)
        {
            kind = Mathf.Clamp(kind, 0, 4);
            size = Mathf.Clamp(size, 64, 512);
            strength = Mathf.Clamp(strength, .015f, .16f);
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
            tex.name = "LOBO Estate Normal " + kind;
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Trilinear;
            tex.anisoLevel = 8;
            var pixels = tex.GetPixelData<Color32>(0);
            const float tau = 6.28318530718f;
            float step = 1f / size;

            float Height(float u, float v)
            {
                float a = Mathf.Sin(tau * (u * 3f + Mathf.Sin(tau * v * 3f) * .035f));
                float b = kind==0||kind==4 ? Mathf.Sin(tau * (v * 5f + Mathf.Sin(tau * u * 2f) * .025f)) : 0f;
                float c = kind==2 ? Mathf.Sin(tau * (u * 2f + v * 2f)) : 0f;
                switch (kind)
                {
                    case 0: // Aggregate pores in plaster / concrete.
                        return a * .025f + b * .014f + Mathf.Sin(tau * (u * 7f + v * 4f)) * .008f;
                    case 1: // Fine directional brushed-metal grooves.
                        return Mathf.Sin(tau * (v * 54f + Mathf.Sin(tau * u * 2f) * .06f)) * .018f + a * .006f;
                    case 2: // Timber grain and soft knots.
                        return Mathf.Sin(tau * (v * 23f + Mathf.Sin(tau * u * 4f) * .12f)) * .031f + c * .012f + a * .008f;
                    case 3: // Woven cloth, intentionally restrained.
                        return (Mathf.Sin(tau * u * 64f) * Mathf.Sin(tau * v * 64f)) * .009f + a * .004f;
                    default: // Organic leaf clusters.
                        return Mathf.Sin(tau * (u * 13f + Mathf.Sin(tau * v * 7f) * .09f)) * .022f + b * .015f + a * .008f;
                }
            }

            // Sample each height once, carrying only three wrapped scan lines.
            // Keep normal and albedo texel centres aligned across mip levels.
            void Row(float[] row,int y){
                for(int x=0;x<size;x++)row[x]=Height((x+.5f)*step,(y+.5f)*step);
            }
            var prev=new float[size];var centre=new float[size];var next=new float[size];
            Row(prev,size-1);Row(centre,0);
            for (int y = 0; y < size; y++)
            {
                Row(next,(y+1)%size);
                for (int x = 0; x < size; x++)
                {
                    float left=centre[x==0?size-1:x-1],right=centre[x+1==size?0:x+1];
                    float down=prev[x],up=next[x];
                    float dx = (right - left) * size * .5f;
                    float dy = (up - down) * size * .5f;
                    Vector3 n = new Vector3(-dx * strength, -dy * strength, 1f).normalized;
                    pixels[y * size + x] = new Color32(
                        ToByte(n.x * .5f + .5f),
                        ToByte(n.y * .5f + .5f),
                        ToByte(n.z * .5f + .5f), 255);
                }
                var spare=prev;prev=centre;centre=next;next=spare;
            }
            tex.Apply(true, true);
            return tex;
        }

        public static Texture2D CreateSkyGradient(int width = 64, int height = 128)
        {
            var tex = NewTex("LOBO Wroclaw Night Sky", width, height, TextureWrapMode.Clamp);
            var px = new Color32[width * height];
            Color zenith = new Color(0.025f, 0.042f, 0.095f);
            Color mid = new Color(0.075f, 0.115f, 0.225f);
            Color horizon = new Color(0.26f, 0.20f, 0.24f);
            Color glow = new Color(0.40f, 0.25f, 0.19f);
            for (int y = 0; y < height; y++)
            {
                float t = y / (float)(height - 1);
                Color band = t < 0.22f ? Color.Lerp(glow, horizon, t / 0.22f)
                    : t < 0.55f ? Color.Lerp(horizon, mid, (t - 0.22f) / 0.33f)
                    : Color.Lerp(mid, zenith, (t - 0.55f) / 0.45f);
                for (int x = 0; x < width; x++)
                {
                    float wisp = Mathf.PerlinNoise(x * 0.14f, y * 0.09f);
                    float cloud = (t > 0.18f && t < 0.62f && wisp > 0.58f) ? (wisp - 0.58f) * 0.32f : 0f;
                    Color c = Color.Lerp(band, new Color(0.32f, 0.36f, 0.46f), cloud);
                    px[y * width + x] = new Color32(ToByte(c.r), ToByte(c.g), ToByte(c.b), 255);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D NewTex(string name, int w, int h, TextureWrapMode wrap, bool mipmaps = false)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, mipmaps, false);
            tex.name = name;
            tex.wrapMode = wrap;
            tex.filterMode = mipmaps ? FilterMode.Trilinear : FilterMode.Bilinear;
            tex.anisoLevel = mipmaps ? 4 : 1;
            return tex;
        }

        private static byte ToByte(float v) => (byte)Mathf.Clamp(Mathf.RoundToInt(v * 255f), 0, 255);

        private static float Hash2(int x, int y)
        {
            int n = x * 374761393 + y * 668265263;
            n = (n ^ (n >> 13)) * 1274126177;
            return ((n ^ (n >> 16)) & 0x7fffffff) / 2147483647f;
        }

        private static int StableHash(string text)
        {
            unchecked
            {
                int hash = 23;
                foreach (char ch in text ?? "") hash = hash * 31 + ch;
                return Math.Abs(hash == int.MinValue ? 17 : hash);
            }
        }
    }
}
