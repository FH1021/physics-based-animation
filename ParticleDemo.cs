using UnityEngine;

namespace PhysicsDemo
{
    /// <summary>
    /// 粒子系统演示：1000 个彩虹粒子，加性混合，寿命渐隐，重力牵引
    /// 复刻参考工程 particleSystem（OpenGL 点精灵 -> Unity 动态网格公告板）
    /// </summary>
    public class ParticleDemo : MonoBehaviour
    {
        public const int MAX_PARTICLES = 1000;

        struct Particle
        {
            public Vector3 pos;
            public Vector3 vel;
            public float life;
            public float fade;
            public Color color;
        }

        Particle[] particles = new Particle[MAX_PARTICLES];

        Mesh mesh;
        Material mat;
        Texture2D tex;
        Camera cam;
        DemoController ctrl;

        Vector3[] verts = new Vector3[MAX_PARTICLES * 4];
        Vector2[] uvs = new Vector2[MAX_PARTICLES * 4];
        Color[] cols = new Color[MAX_PARTICLES * 4];
        int[] tris = new int[MAX_PARTICLES * 6];

        public float slowdown = 2.0f;
        public float xspeed = 0f;
        public float yspeed = 0f;
        public float pullY = -0.8f;
        public int col = 0;
        public bool autoColor = true;
        float colorTimer = 0f;

        static readonly Color[] palette = new Color[]
        {
            new Color(1.00f, 0.50f, 0.50f),
            new Color(1.00f, 0.75f, 0.50f),
            new Color(1.00f, 1.00f, 0.50f),
            new Color(0.75f, 1.00f, 0.50f),
            new Color(0.50f, 1.00f, 0.50f),
            new Color(0.50f, 1.00f, 0.75f),
            new Color(0.50f, 1.00f, 1.00f),
            new Color(0.50f, 0.75f, 1.00f),
            new Color(0.50f, 0.50f, 1.00f),
            new Color(0.75f, 0.50f, 1.00f),
            new Color(1.00f, 0.50f, 1.00f),
            new Color(1.00f, 0.50f, 0.75f)
        };

        public void Init(Camera c, DemoController dc)
        {
            cam = c;
            ctrl = dc;

            Shader sh = Resources.Load<Shader>("ParticleAdditive");
            if (sh == null) sh = Shader.Find("PhysicsDemo/ParticleAdditive");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            mat = new Material(sh);
            mat.mainTexture = CreateGlowTexture();

            GameObject go = new GameObject("粒子网格");
            go.transform.SetParent(transform, false);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mesh = new Mesh();
            mesh.MarkDynamic();
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 500f);
            mf.mesh = mesh;
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;

            // 三角形/UV 只需构建一次
            for (int i = 0; i < MAX_PARTICLES; i++)
            {
                int v = i * 4;
                int t = i * 6;
                tris[t + 0] = v + 0; tris[t + 1] = v + 1; tris[t + 2] = v + 2;
                tris[t + 3] = v + 0; tris[t + 4] = v + 2; tris[t + 5] = v + 3;

                uvs[v + 0] = new Vector2(0f, 1f);
                uvs[v + 1] = new Vector2(1f, 1f);
                uvs[v + 2] = new Vector2(1f, 0f);
                uvs[v + 3] = new Vector2(0f, 0f);
            }
            // 必须先给顶点，再设置 UV / 三角形，否则索引会被丢弃
            mesh.vertices = verts;
            mesh.colors = cols;
            mesh.uv = uvs;
            mesh.triangles = tris;

            ResetParticles();
        }

        Texture2D CreateGlowTexture()
        {
            int size = 64;
            tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color[] px = new Color[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half + 0.5f) / half;
                    float dy = (y - half + 0.5f) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * a * 1.6f;
                    px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        public void ResetParticles()
        {
            for (int i = 0; i < MAX_PARTICLES; i++)
            {
                Particle p = new Particle();
                p.pos = Vector3.zero;
                p.life = 1f;
                p.fade = Random.Range(0f, 100f) / 1000f + 0.003f;
                p.color = palette[0];
                p.vel = new Vector3(
                    (Random.Range(0, 50) - 26f) * 10f,
                    (Random.Range(0, 50) - 25f) * 10f,
                    (Random.Range(0, 50) - 25f) * 10f);
                particles[i] = p;
            }
            xspeed = 0f;
            yspeed = 0f;
            slowdown = 2f;
            col = 0;
        }

        void HandleInput()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            if (Input.GetKey(KeyCode.Alpha3))
                slowdown = Mathf.Max(0.5f, slowdown - 1.2f * dt);
            if (Input.GetKey(KeyCode.Alpha4))
                slowdown = Mathf.Min(5f, slowdown + 1.2f * dt);

            if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W))
                yspeed = Mathf.Min(200f, yspeed + 120f * dt);
            if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S))
                yspeed = Mathf.Max(-200f, yspeed - 120f * dt);
            if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D))
                xspeed = Mathf.Min(200f, xspeed + 120f * dt);
            if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A))
                xspeed = Mathf.Max(-200f, xspeed - 120f * dt);

            if (Input.GetKeyDown(KeyCode.Space))
            {
                col++;
                if (col > 11) col = 0;
            }

            if (Input.GetKeyDown(KeyCode.R))
                ResetParticles();
        }

        void Update()
        {
            if (mesh == null) return;

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            // 参考工程按帧更新，这里换算成秒以保证不同刷新率下观感一致
            float frame = dt * 60f;

            HandleInput();

            float speed = slowdown * 300f;

            if (autoColor)
            {
                colorTimer += dt;
                if (colorTimer >= 2.0f)
                {
                    colorTimer = 0f;
                    col++;
                    if (col > 11) col = 0;
                }
            }
            else colorTimer = 0f;

            for (int i = 0; i < MAX_PARTICLES; i++)
            {
                Particle p = particles[i];

                p.pos += p.vel * (frame / speed);
                p.vel += new Vector3(0f, pullY, 0f) * frame;
                p.life -= p.fade * frame;

                if (p.life < 0f)
                {
                    p.life = 1f;
                    p.fade = Random.Range(0f, 100f) / 1000f + 0.003f;
                    p.pos = Vector3.zero;
                    p.vel = new Vector3(
                        xspeed + (Random.Range(0, 60) - 32f),
                        yspeed + (Random.Range(0, 60) - 30f),
                        (Random.Range(0, 60) - 30f));
                    p.color = palette[col];
                }

                particles[i] = p;
            }

            BuildMesh();
        }

        void BuildMesh()
        {
            Vector3 right = cam.transform.right * 0.65f;
            Vector3 up = cam.transform.up * 0.65f;

            for (int i = 0; i < MAX_PARTICLES; i++)
            {
                Vector3 c = particles[i].pos;
                int v = i * 4;

                verts[v + 0] = c - right + up;
                verts[v + 1] = c + right + up;
                verts[v + 2] = c + right - up;
                verts[v + 3] = c - right - up;

                Color pc = particles[i].color;
                pc.a = Mathf.Clamp01(particles[i].life);
                cols[v + 0] = pc;
                cols[v + 1] = pc;
                cols[v + 2] = pc;
                cols[v + 3] = pc;
            }

            mesh.vertices = verts;
            mesh.colors = cols;
        }
    }
}
