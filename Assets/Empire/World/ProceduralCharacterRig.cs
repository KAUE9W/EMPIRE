using System.Collections.Generic;
using UnityEngine;

namespace Empire.World
{
    /// <summary>
    /// Gerador procedural de personagens articulados com hierarquia esquelética,
    /// malhas suavizadas (subdivisão radial/vertical) e materiais físicos (PBR).
    /// </summary>
    public sealed class ProceduralCharacterRig
    {
        public Transform Root;
        public Transform Spine;
        public Transform Head;
        public Transform LeftUpperArm;
        public Transform LeftForearm;
        public Transform RightUpperArm;
        public Transform RightForearm;
        public Transform LeftThigh;
        public Transform LeftShin;
        public Transform RightThigh;
        public Transform RightShin;
        public float Phase;
        public float BaseY;
        public bool Seated;

        private static readonly Dictionary<string, Mesh> MeshCache = new();
        private static readonly Dictionary<(Color, float, float, bool), Material> MatCache = new();

        public static void ClearCache()
        {
            foreach (var m in MatCache.Values)
                if (m != null) Object.Destroy(m);
            MatCache.Clear();
        }

        public static Material GetPbrMaterial(Color color, float metallic = 0f, float smoothness = 0.45f, bool glow = false)
        {
            var key = (color, metallic, smoothness, glow);
            if (MatCache.TryGetValue(key, out var mat) && mat != null) return mat;

            var source = Resources.Load<Material>(glow ? "OfficeGlow" : "OfficeLit");
            if (source != null)
            {
                mat = new Material(source) { color = color };
            }
            else
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader) { color = color };
            }

            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (glow)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", color * 1.15f);
            }
            MatCache[key] = mat;
            return mat;
        }

        private static Mesh GetSmoothCapsule(int radial = 14, int rings = 6)
        {
            string key = $"cap_{radial}_{rings}";
            if (MeshCache.TryGetValue(key, out var cached) && cached != null) return cached;

            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var tris = new List<int>();
            float radius = 0.5f;
            float cylHalf = 0.5f;

            // Hemisfério superior + cilindro + hemisfério inferior (malha suavizada tipo escultura).
            int totalRings = rings * 2 + 2;
            for (int r = 0; r <= totalRings; r++)
            {
                float y, rad, ny;
                if (r <= rings)
                {
                    float a = (Mathf.PI * 0.5f) * (1f - (float)r / rings);
                    rad = Mathf.Cos(a) * radius;
                    ny = Mathf.Sin(a);
                    y = cylHalf + ny * radius;
                }
                else
                {
                    int br = r - (rings + 1);
                    float a = (Mathf.PI * 0.5f) * ((float)br / (rings + 1));
                    rad = Mathf.Cos(a) * radius;
                    ny = -Mathf.Sin(a);
                    y = -cylHalf + ny * radius;
                }

                for (int s = 0; s <= radial; s++)
                {
                    float theta = (Mathf.PI * 2f) * s / radial;
                    float cx = Mathf.Cos(theta);
                    float cz = Mathf.Sin(theta);
                    verts.Add(new Vector3(cx * rad, y, cz * rad));
                    normals.Add(new Vector3(cx * Mathf.Sqrt(Mathf.Max(0f, 1f - ny * ny)), ny, cz * Mathf.Sqrt(Mathf.Max(0f, 1f - ny * ny))).normalized);
                }
            }

            int stride = radial + 1;
            for (int r = 0; r < totalRings; r++)
            {
                for (int s = 0; s < radial; s++)
                {
                    int a = r * stride + s;
                    int b = a + stride;
                    tris.Add(a); tris.Add(a + 1); tris.Add(b);
                    tris.Add(b); tris.Add(a + 1); tris.Add(b + 1);
                }
            }

            var mesh = new Mesh { name = key };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            MeshCache[key] = mesh;
            return mesh;
        }

        private static GameObject Part(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, bool sphere = false)
        {
            GameObject go;
            if (sphere)
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                var col = go.GetComponent<Collider>();
                if (col != null) Object.Destroy(col);
            }
            else
            {
                go = new GameObject(name);
                go.AddComponent<MeshFilter>().sharedMesh = GetSmoothCapsule();
                go.AddComponent<MeshRenderer>();
            }
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        public static ProceduralCharacterRig Build(string name, Vector3 worldPos, float yaw, Color shirt, Color pants, Color skin, Color hair, float phase, bool seated = false)
        {
            var root = new GameObject(name).transform;
            root.position = worldPos;
            root.rotation = Quaternion.Euler(0f, yaw, 0f);

            Material mShirt = GetPbrMaterial(shirt, 0.04f, 0.30f);
            Material mPants = GetPbrMaterial(pants, 0.02f, 0.25f);
            Material mSkin = GetPbrMaterial(skin, 0.0f, 0.38f);
            Material mHair = GetPbrMaterial(hair, 0.05f, 0.55f);
            Material mShoe = GetPbrMaterial(new Color(.10f, .10f, .12f), 0.12f, 0.60f);

            // Quadril / raiz esquelética
            var pelvis = new GameObject("Pelvis").transform;
            pelvis.SetParent(root, false);
            pelvis.localPosition = new Vector3(0f, seated ? 0.52f : 0.88f, 0f);
            Part(pelvis, "HipMesh", Vector3.zero, new Vector3(0.30f, 0.10f, 0.20f), mPants);

            // Coluna / torso esculpido
            var spine = new GameObject("Spine").transform;
            spine.SetParent(pelvis, false);
            spine.localPosition = new Vector3(0f, 0.08f, 0f);
            Part(spine, "TorsoMesh", new Vector3(0f, 0.24f, 0f), new Vector3(0.36f, 0.28f, 0.22f), mShirt);

            // Pescoço + cabeça + cabelo
            var head = new GameObject("Head").transform;
            head.SetParent(spine, false);
            head.localPosition = new Vector3(0f, 0.54f, 0f);
            Part(head, "Neck", new Vector3(0f, -0.06f, 0f), new Vector3(0.11f, 0.07f, 0.11f), mSkin);
            Part(head, "Cranium", new Vector3(0f, 0.07f, 0f), new Vector3(0.24f, 0.27f, 0.25f), mSkin, sphere: true);
            Part(head, "HairCap", new Vector3(0f, 0.12f, -0.02f), new Vector3(0.25f, 0.19f, 0.24f), mHair, sphere: true);

            // Braços articulados (ombro -> braço -> antebraço -> mão)
            var lSh = new GameObject("LeftShoulder").transform;
            lSh.SetParent(spine, false);
            lSh.localPosition = new Vector3(-0.22f, 0.41f, 0f);
            Part(lSh, "LUpperArm", new Vector3(0f, -0.13f, 0f), new Vector3(0.105f, 0.14f, 0.105f), mShirt);
            var lElb = new GameObject("LeftElbow").transform;
            lElb.SetParent(lSh, false);
            lElb.localPosition = new Vector3(0f, -0.27f, 0f);
            Part(lElb, "LForearm", new Vector3(0f, -0.12f, 0f), new Vector3(0.088f, 0.13f, 0.088f), mSkin);
            Part(lElb, "LHand", new Vector3(0f, -0.25f, 0f), new Vector3(0.075f, 0.085f, 0.075f), mSkin, sphere: true);

            var rSh = new GameObject("RightShoulder").transform;
            rSh.SetParent(spine, false);
            rSh.localPosition = new Vector3(0.22f, 0.41f, 0f);
            Part(rSh, "RUpperArm", new Vector3(0f, -0.13f, 0f), new Vector3(0.105f, 0.14f, 0.105f), mShirt);
            var rElb = new GameObject("RightElbow").transform;
            rElb.SetParent(rSh, false);
            rElb.localPosition = new Vector3(0f, -0.27f, 0f);
            Part(rElb, "RForearm", new Vector3(0f, -0.12f, 0f), new Vector3(0.088f, 0.13f, 0.088f), mSkin);
            Part(rElb, "RHand", new Vector3(0f, -0.25f, 0f), new Vector3(0.075f, 0.085f, 0.075f), mSkin, sphere: true);

            // Pernas articuladas (quadril -> coxa -> canela -> sapato)
            var lHip = new GameObject("LeftHip").transform;
            lHip.SetParent(pelvis, false);
            lHip.localPosition = new Vector3(-0.095f, -0.04f, 0f);
            Part(lHip, "LThigh", new Vector3(0f, -0.19f, 0f), new Vector3(0.13f, 0.19f, 0.13f), mPants);
            var lKnee = new GameObject("LeftKnee").transform;
            lKnee.SetParent(lHip, false);
            lKnee.localPosition = new Vector3(0f, -0.39f, 0f);
            Part(lKnee, "LShin", new Vector3(0f, -0.18f, 0f), new Vector3(0.105f, 0.18f, 0.105f), mPants);
            Part(lKnee, "LShoe", new Vector3(0f, -0.38f, 0.05f), new Vector3(0.11f, 0.08f, 0.22f), mShoe, sphere: true);

            var rHip = new GameObject("RightHip").transform;
            rHip.SetParent(pelvis, false);
            rHip.localPosition = new Vector3(0.095f, -0.04f, 0f);
            Part(rHip, "RThigh", new Vector3(0f, -0.19f, 0f), new Vector3(0.13f, 0.19f, 0.13f), mPants);
            var rKnee = new GameObject("RightKnee").transform;
            rKnee.SetParent(rHip, false);
            rKnee.localPosition = new Vector3(0f, -0.39f, 0f);
            Part(rKnee, "RShin", new Vector3(0f, -0.18f, 0f), new Vector3(0.105f, 0.18f, 0.105f), mPants);
            Part(rKnee, "RShoe", new Vector3(0f, -0.38f, 0.05f), new Vector3(0.11f, 0.08f, 0.22f), mShoe, sphere: true);

            var rig = new ProceduralCharacterRig
            {
                Root = root,
                Spine = spine,
                Head = head,
                LeftUpperArm = lSh,
                LeftForearm = lElb,
                RightUpperArm = rSh,
                RightForearm = rElb,
                LeftThigh = lHip,
                LeftShin = lKnee,
                RightThigh = rHip,
                RightShin = rKnee,
                Phase = phase,
                BaseY = worldPos.y,
                Seated = seated
            };

            if (seated) rig.AnimateWork(0f);
            return rig;
        }

        public void AnimateWalk(float time, float speed)
        {
            float swing = Mathf.Sin(time * (speed * 4.4f) + Phase);
            float bounce = Mathf.Abs(swing) * 0.04f;
            var p = Root.position;
            p.y = BaseY + bounce;
            Root.position = p;

            LeftThigh.localRotation = Quaternion.Euler(swing * 28f, 0f, 0f);
            RightThigh.localRotation = Quaternion.Euler(-swing * 28f, 0f, 0f);
            LeftShin.localRotation = Quaternion.Euler(Mathf.Max(0f, -swing) * 26f, 0f, 0f);
            RightShin.localRotation = Quaternion.Euler(Mathf.Max(0f, swing) * 26f, 0f, 0f);

            LeftUpperArm.localRotation = Quaternion.Euler(-swing * 22f, 0f, 6f);
            RightUpperArm.localRotation = Quaternion.Euler(swing * 22f, 0f, -6f);
            LeftForearm.localRotation = Quaternion.Euler(-14f, 0f, 0f);
            RightForearm.localRotation = Quaternion.Euler(-14f, 0f, 0f);

            Spine.localRotation = Quaternion.Euler(3f, swing * 4f, 0f);
            Head.localRotation = Quaternion.Euler(0f, -swing * 3f, 0f);
        }

        public void AnimateWork(float time)
        {
            float breathe = Mathf.Sin(time * 2.1f + Phase);
            float typeL = Mathf.Sin(time * 8.5f + Phase);
            float typeR = Mathf.Sin(time * 9.2f + Phase + 1.4f);

            Spine.localRotation = Quaternion.Euler(8f + breathe * 1.6f, Mathf.Sin(time * 0.8f + Phase) * 3f, 0f);
            Head.localRotation = Quaternion.Euler(10f + breathe * 1.2f, Mathf.Sin(time * 0.6f + Phase) * 8f, 0f);

            LeftUpperArm.localRotation = Quaternion.Euler(-48f + typeL * 4f, 12f, 8f);
            RightUpperArm.localRotation = Quaternion.Euler(-48f + typeR * 4f, -12f, -8f);
            LeftForearm.localRotation = Quaternion.Euler(-58f + typeL * 9f, 0f, 0f);
            RightForearm.localRotation = Quaternion.Euler(-58f + typeR * 9f, 0f, 0f);

            if (Seated)
            {
                LeftThigh.localRotation = Quaternion.Euler(-88f, 0f, 0f);
                RightThigh.localRotation = Quaternion.Euler(-88f, 0f, 0f);
                LeftShin.localRotation = Quaternion.Euler(88f, 0f, 0f);
                RightShin.localRotation = Quaternion.Euler(88f, 0f, 0f);
            }
            else
            {
                LeftThigh.localRotation = Quaternion.identity;
                RightThigh.localRotation = Quaternion.identity;
                LeftShin.localRotation = Quaternion.identity;
                RightShin.localRotation = Quaternion.identity;
            }
        }
    }
}
