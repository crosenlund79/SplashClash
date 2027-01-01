using UnityEngine;

namespace SplashClash
{
    /// <summary>The handful of materials the whole game shares.</summary>
    public static class MaterialLibrary
    {
        static Material s_toy, s_paint0, s_paint1, s_water, s_sky, s_stream, s_foliage;
        static readonly Material[] s_particles = new Material[7];

        static Material Make(string shader) { return new Material(Resources.Load<Shader>("Shaders/" + shader)) { name = "SC " + shader }; }

        public static Material Toy { get { return s_toy ? s_toy : s_toy = Make("Toy"); } }
        public static Material NewToy() { return Make("Toy"); }
        public static Material NewBubble() { return Make("Bubble"); }
        public static Material Water { get { if (!s_water) { s_water = Make("Water"); s_water.enableInstancing = true; } return s_water; } }
        public static Material Stream { get { return s_stream ? s_stream : s_stream = Make("Stream"); } }
        public static Material Foliage { get { if (!s_foliage) { s_foliage = Make("Foliage"); if (SystemInfo.supports2DArrayTextures) s_foliage.SetTexture("_Leaves", LeafAtlas.Texture); } return s_foliage; } }
        public static Material NewGrass() { return Make("Grass"); }
        public static Material Sky { get { return s_sky ? s_sky : s_sky = Make("Sky"); } }

        public static Material Paint(int layer)
        {
            if (!s_paint0)
            {
                s_paint0 = Make("PaintSurface"); s_paint1 = Make("PaintSurface"); s_paint1.SetFloat("_PaintLayer", 1f);
                for (int i = 0; i < Teams.Max; i++) Shader.SetGlobalVector("_SCTeam" + i, Palette.Team[i].linear);
            }
            return layer == 0 ? s_paint0 : s_paint1;
        }

        public static Material Particle(int shape)
        {
            if (!s_particles[shape]) { s_particles[shape] = Make("Particle"); s_particles[shape].SetFloat("_Shape", shape); }
            return s_particles[shape];
        }
    }
}
