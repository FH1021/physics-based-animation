using UnityEngine;
using PhysicsDemo;

namespace PhysicsDemo
{
    /// <summary>
    /// 绳索柔体演示：质点-弹簧链 + 欧拉积分 + 重力/空气阻力/地面碰撞
    /// 复刻参考工程 RopeSimulation（80 个质点，每段 5cm，总长 4m）
    /// </summary>
    public class RopeDemo : MonoBehaviour
    {
        public RopeSimulation sim;

        LineRenderer ropeLine;
        LineRenderer shadowLine;
        Transform pivot;

        Material vcMat;
        Material colorMat;

        public bool autoSwing = true;
        public int massCount = 80;
        public float springK = 10000f;
        public float springDamp = 0.2f;
        public float airFriction = 0.02f;
        public float gravityMag = 9.81f;
        public float groundFriction = 0.2f;

        float swingPhase = 0f;
        Vector3[] linePoints = new Vector3[0];
        Vector3[] shadowPoints = new Vector3[0];

        Camera cam;
        DemoController ctrl;

        public void Init(Camera c, DemoController dc)
        {
            cam = c;
            ctrl = dc;
            Shader vc = Resources.Load<Shader>("VertexColorUnlit");
            if (vc == null) vc = Shader.Find("Unlit/Color");
            vcMat = new Material(vc);
            Shader cc = Resources.Load<Shader>("ColorUnlit");
            if (cc == null) cc = Shader.Find("Unlit/Color");
            colorMat = new Material(cc);

            BuildScene();
            RebuildSim();
        }

        void BuildScene()
        {
            // ---------- 地面 ----------
            GameObject groundGo = new GameObject("地面");
            groundGo.transform.SetParent(transform, false);
            MeshFilter gmF = groundGo.AddComponent<MeshFilter>();
            MeshRenderer gmR = groundGo.AddComponent<MeshRenderer>();
            gmR.sharedMaterial = vcMat;
            gmR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            gmR.receiveShadows = false;

            Mesh gm = new Mesh();
            float half = 20f;
            float y = -1.52f; // 比地面高度低 2cm，避免绳索贴地时被地面遮住（参考工程同样处理）
            gm.vertices = new Vector3[]
            {
                new Vector3(-half, y, -half),
                new Vector3( half, y, -half),
                new Vector3( half, y,  half),
                new Vector3(-half, y,  half)
            };
            gm.colors = new Color[]
            {
                new Color(0.06f, 0.24f, 0.80f, 1f),
                new Color(0.06f, 0.24f, 0.80f, 1f),
                new Color(0.00f, 0.00f, 0.00f, 1f),
                new Color(0.00f, 0.00f, 0.00f, 1f)
            };
            gm.uv = new Vector2[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            gm.triangles = new int[] { 0, 1, 2, 0, 2, 3 };
            gm.RecalculateNormals();
            gm.RecalculateBounds();
            gmF.mesh = gm;

            // ---------- 地面网格线 ----------
            GameObject gridGo = new GameObject("地面网格");
            gridGo.transform.SetParent(transform, false);
            MeshFilter gf = gridGo.AddComponent<MeshFilter>();
            MeshRenderer gr = gridGo.AddComponent<MeshRenderer>();
            gr.sharedMaterial = vcMat;
            gr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            gr.receiveShadows = false;

            const int n = 20;
            float step = 1f;
            int vertCount = (n * 2 + 1) * 4;
            var verts = new Vector3[vertCount];
            var cols = new Color[vertCount];
            int vi = 0;
            Color gridColor = new Color(0.45f, 0.70f, 1f, 0.22f);
            for (int i = -n; i <= n; i++)
            {
                float t = i * step;
                verts[vi] = new Vector3(t, y + 0.002f, -n * step); cols[vi++] = gridColor;
                verts[vi] = new Vector3(t, y + 0.002f, n * step); cols[vi++] = gridColor;
                verts[vi] = new Vector3(-n * step, y + 0.002f, t); cols[vi++] = gridColor;
                verts[vi] = new Vector3(n * step, y + 0.002f, t); cols[vi++] = gridColor;
            }

            var gmesh = new Mesh();
            gmesh.vertices = verts;
            gmesh.colors = cols;
            gmesh.SetIndices(BuildLineIndices(verts.Length), MeshTopology.Lines, 0);
            gmesh.RecalculateBounds();
            gf.mesh = gmesh;

            // ---------- 绳索 ----------
            GameObject ropeGo = new GameObject("绳索");
            ropeGo.transform.SetParent(transform, false);
            ropeLine = ropeGo.AddComponent<LineRenderer>();
            ropeLine.sharedMaterial = vcMat;
            ropeLine.useWorldSpace = true;
            ropeLine.startWidth = 0.045f;
            ropeLine.endWidth = 0.045f;
            ropeLine.numCornerVertices = 2;
            ropeLine.numCapVertices = 2;
            ropeLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ropeLine.receiveShadows = false;
            ropeLine.startColor = new Color(1f, 0.88f, 0.12f, 1f);
            ropeLine.endColor = new Color(1f, 0.72f, 0.05f, 1f);

            // ---------- 影子 ----------
            GameObject shadowGo = new GameObject("影子");
            shadowGo.transform.SetParent(transform, false);
            shadowLine = shadowGo.AddComponent<LineRenderer>();
            shadowLine.sharedMaterial = vcMat;
            shadowLine.useWorldSpace = true;
            shadowLine.startWidth = 0.03f;
            shadowLine.endWidth = 0.03f;
            shadowLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            shadowLine.receiveShadows = false;
            shadowLine.startColor = new Color(0f, 0f, 0f, 0.65f);
            shadowLine.endColor = new Color(0f, 0f, 0f, 0.65f);

            // ---------- 固定点 ----------
            GameObject pivotGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            pivotGo.name = "固定点";
            pivotGo.transform.SetParent(transform, false);
            pivotGo.transform.localScale = Vector3.one * 0.11f;
            Object.Destroy(pivotGo.GetComponent<Collider>());
            var pvR = pivotGo.GetComponent<MeshRenderer>();
            pvR.sharedMaterial = colorMat;
            pvR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            colorMat.SetColor("_Color", new Color(0.85f, 0.9f, 1f, 1f));
            pivot = pivotGo.transform;
        }

        static int[] BuildLineIndices(int vertexCount)
        {
            int[] idx = new int[vertexCount];
            for (int i = 0; i < vertexCount; i++) idx[i] = i;
            return idx;
        }

        public void RebuildSim()
        {
            sim = new RopeSimulation(Mathf.Clamp(massCount, 10, 240));
            sim.massValue = 0.05f;
            sim.springLength = 0.05f;
            sim.groundHeight = -1.5f;
            sim.groundRepulsion = 100f;
            sim.groundAbsorption = 2f;
            sim.ApplyParams(springK, springDamp, airFriction, gravityMag, groundFriction);

            int n = sim.numOfMasses;
            ropeLine.positionCount = n;
            shadowLine.positionCount = n;
            linePoints = new Vector3[n];
            shadowPoints = new Vector3[n];
            swingPhase = 0f;
            autoSwing = true;
            UpdateVisuals();
        }

        public void ResetRope()
        {
            sim.Reset();
            swingPhase = 0f;
            autoSwing = false;
            UpdateVisuals();
        }

        public void GiveImpulse()
        {
            Mass last = sim.masses[sim.numOfMasses - 1];
            last.vel.z = 10f;
            last.vel.y = 3f;
        }

        void HandleInput()
        {
            Vector3 v = Vector3.zero;
            bool key = false;

            if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) { v.x -= 3f; key = true; }
            if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) { v.x += 3f; key = true; }
            if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W)) { v.z -= 3f; key = true; }
            if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S)) { v.z += 3f; key = true; }
            if (Input.GetKey(KeyCode.Home) || Input.GetKey(KeyCode.Q)) { v.y += 3f; key = true; }
            if (Input.GetKey(KeyCode.End) || Input.GetKey(KeyCode.E)) { v.y -= 3f; key = true; }

            if (key) autoSwing = false;

            if (Input.GetKeyDown(KeyCode.Space))
                GiveImpulse();

            if (Input.GetKeyDown(KeyCode.R))
                ResetRope();

            if (Input.GetKeyDown(KeyCode.F))
            {
                autoSwing = true;
                swingPhase = 0f;
            }

            if (autoSwing)
            {
                sim.externallyDrivenAnchor = true;
                float px = 1.15f * Mathf.Sin(swingPhase);
                float py = 0.28f * Mathf.Sin(swingPhase * 2f);
                float pz = 1.0f * Mathf.Sin(swingPhase * 1.7f);
                sim.anchorPos = new Vector3(px, py, pz);

                const float w = 1.2f;
                sim.anchorVel = new Vector3(
                    1.15f * w * Mathf.Cos(swingPhase),
                    0.28f * 2f * w * Mathf.Cos(swingPhase * 2f),
                    1.0f * 1.7f * w * Mathf.Cos(swingPhase * 1.7f));
            }
            else
            {
                sim.externallyDrivenAnchor = false;
                if (!key) sim.anchorVel = Vector3.zero;
                else sim.anchorVel = v;
            }
        }

        void Update()
        {
            if (sim == null) return;

            int wanted = Mathf.Clamp(massCount, 10, 240);
            if (wanted != sim.numOfMasses)
            {
                massCount = wanted;
                RebuildSim();
                return;
            }

            sim.ApplyParams(springK, springDamp, airFriction, gravityMag, groundFriction);

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (autoSwing) swingPhase += dt * 1.2f;
            HandleInput();

            // 参考工程把 33ms 拆成约 17 个不超过 2ms 的子步，这里保持一致
            int iterations = Mathf.Clamp(Mathf.CeilToInt(dt / 0.002f), 1, 60);
            float h = dt / iterations;
            for (int i = 0; i < iterations; i++)
                sim.Operate(h);

            UpdateVisuals();
        }

        void UpdateVisuals()
        {
            if (sim == null) return;
            int n = sim.numOfMasses;
            if (linePoints.Length != n)
            {
                linePoints = new Vector3[n];
                shadowPoints = new Vector3[n];
                ropeLine.positionCount = n;
                shadowLine.positionCount = n;
            }

            for (int i = 0; i < n; i++)
            {
                Vector3 p = sim.masses[i].pos;
                linePoints[i] = p;
                shadowPoints[i] = new Vector3(p.x, sim.groundHeight - 0.008f, p.z);
            }

            ropeLine.SetPositions(linePoints);
            shadowLine.SetPositions(shadowPoints);
            pivot.position = sim.anchorPos;
        }
    }
}
