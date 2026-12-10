using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastFrontier.EditorTools
{
    /// <summary>
    /// Construye los lugares del mapa con piezas simples combinadas en una sola malla por estructura
    /// (pocas llamadas de dibujo) y colisionadores de caja independientes.
    /// </summary>
    public class StructureBuilder
    {
        private readonly ArtFactory art;
        private readonly IslandBuilder island;
        private readonly Transform root;

        public StructureBuilder(ArtFactory art, IslandBuilder island, Transform root)
        {
            this.art = art;
            this.island = island;
            this.root = root;
        }

        // =================================================================== Kit de construcción

        private class Kit
        {
            public readonly GameObject Root;
            private readonly MeshKit mesh;
            private readonly Material[] materials;
            private readonly Transform colliders;

            public Kit(string name, Transform parent, Vector3 position, float yaw, params Material[] mats)
            {
                Root = new GameObject(name);
                Root.transform.SetParent(parent, false);
                Root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
                materials = mats;
                mesh = new MeshKit(mats.Length);
                colliders = new GameObject("Colliders").transform;
                colliders.SetParent(Root.transform, false);
            }

            public void Box(Vector3 center, Vector3 size, int mat, bool collider = true, Vector3 euler = default)
            {
                Quaternion rot = Quaternion.Euler(euler);
                mesh.Add(MeshKit.Cube, mat, center, rot, size);
                if (!collider) return;
                var c = new GameObject("C");
                c.transform.SetParent(colliders, false);
                c.transform.localPosition = center;
                c.transform.localRotation = rot;
                c.AddComponent<BoxCollider>().size = size;
            }

            public void Mesh(Mesh m, int mat, Vector3 pos, Vector3 euler, Vector3 scale) =>
                mesh.Add(m, mat, pos, Quaternion.Euler(euler), scale);

            public void Collider(Vector3 center, Vector3 size, Vector3 euler = default)
            {
                var c = new GameObject("C");
                c.transform.SetParent(colliders, false);
                c.transform.localPosition = center;
                c.transform.localRotation = Quaternion.Euler(euler);
                c.AddComponent<BoxCollider>().size = size;
            }

            public GameObject Finish()
            {
                Mesh m = mesh.Build(Root.name);
                LFEditorUtil.SaveAsset(m, $"{LFEditorUtil.GeneratedMeshes}/Structures/{Root.name}_{Root.GetInstanceID()}.asset");
                var visual = new GameObject("Visual");
                visual.transform.SetParent(Root.transform, false);
                visual.AddComponent<MeshFilter>().sharedMesh = m;
                visual.AddComponent<MeshRenderer>().sharedMaterials = materials;
                GameObjectUtility.SetStaticEditorFlags(Root, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
                foreach (Transform t in Root.GetComponentsInChildren<Transform>())
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
                return Root;
            }
        }

        private Vector3 G(Vector2 p) => island.Ground(p);

        private static Vector2 Offset(Vector2 origin, float yaw, Vector2 local)
        {
            Vector3 r = Quaternion.Euler(0f, yaw, 0f) * new Vector3(local.x, 0f, local.y);
            return origin + new Vector2(r.x, r.z);
        }

        private static float FacingYaw(Vector2 from, Vector2 to)
        {
            Vector2 d = to - from;
            return Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
        }

        // =================================================================== Todo

        public void BuildAll()
        {
            LFEditorUtil.EnsureFolder($"{LFEditorUtil.GeneratedMeshes}/Structures");
            BuildVilla();
            BuildVillage();
            BuildRuins();
            BuildCave();
            BuildCrashSite();
            BuildBridges();
        }

        // =================================================================== Casas

        /// <summary>Casa colonial de adobe con techo de teja. El frente (puerta) mira hacia +Z local.</summary>
        private void AdobeHouse(Transform parent, string name, Vector2 p, float yaw, bool collapsed)
        {
            const float w = 7f, d = 5.5f, h = 3f, t = 0.3f, door = 1.3f, doorH = 2.2f;
            var k = new Kit(name, parent, G(p) - Vector3.up * 0.15f, yaw, art.Adobe, art.RoofTile, art.DarkWood, art.Whitewash);
            float seg = (w - door) * 0.5f;
            // Frente con puerta.
            k.Box(new Vector3(-(door + seg) * 0.5f, h * 0.5f, d * 0.5f), new Vector3(seg, h, t), 0);
            k.Box(new Vector3((door + seg) * 0.5f, h * 0.5f, d * 0.5f), new Vector3(seg, h, t), 0);
            k.Box(new Vector3(0f, (h + doorH) * 0.5f, d * 0.5f), new Vector3(door, h - doorH, t), 0);
            // Fondo y lados.
            k.Box(new Vector3(0f, h * 0.5f, -d * 0.5f), new Vector3(w, h, t), 0);
            float sideH = collapsed ? h * 0.6f : h;
            k.Box(new Vector3(-w * 0.5f, sideH * 0.5f, 0f), new Vector3(t, sideH, d), 0);
            k.Box(new Vector3(w * 0.5f, h * 0.5f, 0f), new Vector3(t, h, d), 0);
            // Zócalo encalado.
            k.Box(new Vector3(0f, 0.35f, d * 0.5f + 0.17f), new Vector3(w + 0.05f, 0.7f, 0.05f), 3, false);
            // Ventana (contraventana de madera).
            k.Box(new Vector3(w * 0.5f + 0.17f, 1.7f, 0f), new Vector3(0.05f, 0.9f, 1f), 2, false);

            if (!collapsed)
            {
                k.Mesh(MeshKit.Gable(), 1, new Vector3(0f, h, 0f), new Vector3(0f, 90f, 0f), new Vector3(d + 1.2f, 1.7f, w + 1f));
                k.Collider(new Vector3(0f, h + 0.4f, 0f), new Vector3(w + 1f, 0.8f, d + 1.2f));
                // Corredor con postes.
                for (int i = -1; i <= 1; i++) k.Box(new Vector3(i * 2.8f, 1.2f, d * 0.5f + 1.6f), new Vector3(0.18f, 2.4f, 0.18f), 2);
                k.Box(new Vector3(0f, 2.45f, d * 0.5f + 1f), new Vector3(w + 0.6f, 0.12f, 2.2f), 1, false, new Vector3(-8f, 0f, 0f));
            }
            else
            {
                // Techo hundido y escombros.
                k.Box(new Vector3(1f, h - 0.6f, 0f), new Vector3(w * 0.7f, 0.15f, d + 0.8f), 1, true, new Vector3(0f, 0f, 22f));
                k.Box(new Vector3(-2f, 0.3f, -0.5f), new Vector3(2f, 0.15f, 1.6f), 1, true, new Vector3(5f, 20f, 8f));
                k.Box(new Vector3(-w * 0.5f - 1f, 0.2f, 1f), new Vector3(0.6f, 0.4f, 0.4f), 0);
                k.Box(new Vector3(-w * 0.5f - 0.6f, 0.15f, -1.2f), new Vector3(0.5f, 0.3f, 0.35f), 0);
            }
            k.Finish();
            island.Occupy(p, 6.5f);
        }

        /// <summary>Rancho de bajareque con techo de paja a cuatro aguas.</summary>
        private void Rancho(Transform parent, string name, Vector2 p, float yaw)
        {
            const float w = 5.5f, d = 4.5f, h = 2.5f, t = 0.22f, door = 1.1f;
            var k = new Kit(name, parent, G(p) - Vector3.up * 0.1f, yaw, art.Wood, art.Thatch, art.DarkWood, art.Adobe);
            float seg = (w - door) * 0.5f;
            k.Box(new Vector3(-(door + seg) * 0.5f, h * 0.5f, d * 0.5f), new Vector3(seg, h, t), 3);
            k.Box(new Vector3((door + seg) * 0.5f, h * 0.5f, d * 0.5f), new Vector3(seg, h, t), 3);
            k.Box(new Vector3(0f, h - 0.2f, d * 0.5f), new Vector3(door, 0.4f, t), 3);
            k.Box(new Vector3(0f, h * 0.5f, -d * 0.5f), new Vector3(w, h, t), 3);
            k.Box(new Vector3(-w * 0.5f, h * 0.5f, 0f), new Vector3(t, h, d), 3);
            k.Box(new Vector3(w * 0.5f, h * 0.5f, 0f), new Vector3(t, h, d), 3);
            // Postes de esquina.
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                k.Box(new Vector3(sx * w * 0.5f, h * 0.5f, sz * d * 0.5f), new Vector3(0.25f, h + 0.1f, 0.25f), 2, false);
            k.Mesh(MeshKit.Pyramid(), 1, new Vector3(0f, h - 0.1f, 0f), Vector3.zero, new Vector3(w + 1.6f, 2.6f, d + 1.6f));
            k.Collider(new Vector3(0f, h + 0.5f, 0f), new Vector3(w + 1.2f, 1f, d + 1.2f));
            k.Finish();
            island.Occupy(p, 5f);
        }

        // =================================================================== Villa Abandonada

        private void BuildVilla()
        {
            var parent = new GameObject("Villa_Abandonada").transform;
            parent.SetParent(root, false);
            Vector2 c = IslandLayout.Villa;

            // Capilla colonial al norte de la plaza, mirando al sur.
            Vector2 chapelPos = c + new Vector2(0f, 20f);
            var k = new Kit("Capilla", parent, G(chapelPos) - Vector3.up * 0.2f, 180f, art.Whitewash, art.RoofTile, art.DarkWood, art.Adobe);
            const float cw = 8f, cl = 16f, ch = 6f, t = 0.4f;
            k.Box(new Vector3(-cw * 0.5f, ch * 0.5f, 0f), new Vector3(t, ch, cl), 0);
            k.Box(new Vector3(cw * 0.5f, ch * 0.5f, 0f), new Vector3(t, ch, cl), 0);
            k.Box(new Vector3(0f, ch * 0.5f, -cl * 0.5f), new Vector3(cw, ch, t), 0);
            // Fachada: más alta, con puerta.
            k.Box(new Vector3(-2.6f, 4f, cl * 0.5f), new Vector3(2.8f, 8f, 0.6f), 0);
            k.Box(new Vector3(2.6f, 4f, cl * 0.5f), new Vector3(2.8f, 8f, 0.6f), 0);
            k.Box(new Vector3(0f, 6f, cl * 0.5f), new Vector3(2.4f, 4f, 0.6f), 0);
            k.Mesh(MeshKit.Gable(), 0, new Vector3(0f, 8f, cl * 0.5f), Vector3.zero, new Vector3(8f, 2.2f, 0.6f));
            k.Box(new Vector3(0f, 1.6f, cl * 0.5f + 0.25f), new Vector3(2.3f, 0.1f, 0.1f), 2, false);
            k.Box(new Vector3(0f, 9.8f, cl * 0.5f), new Vector3(0.25f, 1.6f, 0.25f), 2, false); // cruz
            k.Box(new Vector3(0f, 10f, cl * 0.5f), new Vector3(1f, 0.25f, 0.25f), 2, false);
            // Campanario.
            k.Box(new Vector3(cw * 0.5f + 1.6f, 5.5f, cl * 0.5f - 1.5f), new Vector3(3f, 11f, 3f), 0);
            k.Box(new Vector3(cw * 0.5f + 1.6f, 9.5f, cl * 0.5f + 0.02f), new Vector3(1.2f, 1.6f, 0.05f), 2, false);
            k.Mesh(MeshKit.Pyramid(), 1, new Vector3(cw * 0.5f + 1.6f, 11f, cl * 0.5f - 1.5f), Vector3.zero, new Vector3(3.4f, 2.2f, 3.4f));
            // Techo de teja.
            k.Mesh(MeshKit.Gable(), 1, new Vector3(0f, ch, -0.3f), Vector3.zero, new Vector3(cw + 1f, 2.4f, cl - 0.2f));
            k.Collider(new Vector3(0f, ch + 0.6f, 0f), new Vector3(cw + 1f, 1.2f, cl));
            k.Finish();
            island.Occupy(chapelPos, 11f);

            // Casas alrededor de la plaza.
            Vector2[] houses = { new Vector2(-19f, 2f), new Vector2(19f, 0f), new Vector2(-17f, -19f), new Vector2(17f, -21f), new Vector2(0f, -30f) };
            for (int i = 0; i < houses.Length; i++)
            {
                Vector2 hp = c + houses[i];
                AdobeHouse(parent, "Casa_" + (i + 1), hp, FacingYaw(hp, c), i == 2 || i == 4);
            }

            // Pila (fuente) en el centro de la plaza.
            var pila = new Kit("Pila", parent, G(c) - Vector3.up * 0.1f, 0f, art.Whitewash, art.Lake, art.MossStone);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f;
                Vector3 pos = Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.45f, 2.1f);
                pila.Box(pos, new Vector3(1.8f, 0.9f, 0.3f), 0, true, new Vector3(0f, a, 0f));
            }
            pila.Mesh(MeshKit.Cylinder, 2, new Vector3(0f, 0.8f, 0f), Vector3.zero, new Vector3(0.6f, 0.8f, 0.6f));
            pila.Mesh(MeshKit.Disc(2.05f, 2.05f, 16, "PilaWater"), 1, new Vector3(0f, 0.7f, 0f), Vector3.zero, Vector3.one);
            pila.Finish();
            island.Occupy(c, 3.5f);
        }

        // =================================================================== Aldea Rural

        private void BuildVillage()
        {
            var parent = new GameObject("Aldea_Rural").transform;
            parent.SetParent(root, false);
            Vector2 c = IslandLayout.Village;

            Vector2[] ranchos = { new Vector2(-10f, 8f), new Vector2(9f, 12f), new Vector2(14f, -6f), new Vector2(-6f, -12f), new Vector2(-16f, -3f) };
            for (int i = 0; i < ranchos.Length; i++)
            {
                Vector2 rp = c + ranchos[i];
                Rancho(parent, "Rancho_" + (i + 1), rp, FacingYaw(rp, c));
            }

            // Pozo.
            var pozo = new Kit("Pozo", parent, G(c), 0f, art.MossStone, art.DarkWood, art.Thatch);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f;
                pozo.Box(Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.45f, 0.75f), new Vector3(0.85f, 0.9f, 0.25f), 0, true, new Vector3(0f, a, 0f));
            }
            pozo.Box(new Vector3(-0.8f, 1.2f, 0f), new Vector3(0.12f, 2.4f, 0.12f), 1);
            pozo.Box(new Vector3(0.8f, 1.2f, 0f), new Vector3(0.12f, 2.4f, 0.12f), 1);
            pozo.Mesh(MeshKit.Gable(), 2, new Vector3(0f, 2.4f, 0f), new Vector3(0f, 90f, 0f), new Vector3(1.6f, 0.7f, 2.2f));
            pozo.Finish();
            island.Occupy(c, 2f);

            // Milpas (maíz) con cercas.
            Field(parent, "Milpa_1", c + new Vector2(-32f, 26f), 12f, 18f, 20f, false);
            Field(parent, "Milpa_2", c + new Vector2(30f, 22f), 14f, 16f, -10f, true);
            Field(parent, "Milpa_3", c + new Vector2(28f, -30f), 18f, 12f, 35f, false);
            Field(parent, "Milpa_4", c + new Vector2(-30f, -32f), 14f, 14f, 5f, true);
        }

        private void Field(Transform parent, string name, Vector2 p, float width, float length, float yaw, bool dry)
        {
            var k = new Kit(name, parent, G(p), yaw, dry ? art.CornDry : art.Corn, art.DarkWood, art.Soil);
            var rnd = new System.Random(name.GetHashCode());
            k.Box(new Vector3(0f, -0.02f, 0f), new Vector3(width, 0.08f, length), 2, false);
            for (float x = -width * 0.5f + 0.6f; x < width * 0.5f; x += 1.1f)
            for (float z = -length * 0.5f + 0.5f; z < length * 0.5f; z += 0.8f)
            {
                Vector2 wp = Offset(p, yaw, new Vector2(x, z));
                float localY = island.GroundY(wp.x, wp.y) - island.GroundY(p.x, p.y);
                float h = 1.5f + (float)rnd.NextDouble() * 0.6f;
                k.Box(new Vector3(x, localY + h * 0.5f, z), new Vector3(0.07f, h, 0.07f), 0, false);
                k.Box(new Vector3(x, localY + h * 0.65f, z), new Vector3(0.6f, 0.04f, 0.12f), 0, false,
                    new Vector3(0f, (float)rnd.NextDouble() * 180f, 25f));
            }
            // Cerca de postes y travesaños.
            float hw = width * 0.5f + 0.6f, hl = length * 0.5f + 0.6f;
            for (float x = -hw; x <= hw + 0.01f; x += 2.5f)
            {
                k.Box(new Vector3(x, 0.6f, -hl), new Vector3(0.12f, 1.2f, 0.12f), 1);
                k.Box(new Vector3(x, 0.6f, hl), new Vector3(0.12f, 1.2f, 0.12f), 1);
            }
            for (float z = -hl; z <= hl + 0.01f; z += 2.5f)
            {
                k.Box(new Vector3(-hw, 0.6f, z), new Vector3(0.12f, 1.2f, 0.12f), 1);
                k.Box(new Vector3(hw, 0.6f, z), new Vector3(0.12f, 1.2f, 0.12f), 1);
            }
            k.Box(new Vector3(0f, 0.9f, -hl), new Vector3(hw * 2f, 0.08f, 0.06f), 1, false);
            k.Box(new Vector3(0f, 0.9f, hl), new Vector3(hw * 2f, 0.08f, 0.06f), 1, false);
            k.Box(new Vector3(-hw, 0.9f, 0f), new Vector3(0.06f, 0.08f, hl * 2f), 1, false);
            k.Box(new Vector3(hw, 0.9f, 0f), new Vector3(0.06f, 0.08f, hl * 2f), 1, false);
            k.Finish();
            island.Occupy(p, Mathf.Max(width, length) * 0.6f);
        }

        // =================================================================== Ruinas Mayas

        private void BuildRuins()
        {
            var parent = new GameObject("Ruinas_Mayas").transform;
            parent.SetParent(root, false);
            Vector2 c = IslandLayout.Ruins;
            float yaw = -90f; // escalinata hacia el oeste (hacia el lago)
            var k = new Kit("Piramide", parent, G(c) - Vector3.up * 0.3f, yaw, art.MayaStone, art.MossStone, art.DarkRock);

            const int tiers = 5;
            const float tierH = 3f, baseSize = 24f, shrink = 2.4f;
            for (int i = 0; i < tiers; i++)
            {
                float s = baseSize - i * shrink * 2f;
                k.Box(new Vector3(0f, tierH * (i + 0.5f), 0f), new Vector3(s, tierH, s), i % 2 == 0 ? 0 : 1);
                // Cornisa.
                k.Box(new Vector3(0f, tierH * (i + 1) - 0.15f, 0f), new Vector3(s + 0.4f, 0.3f, s + 0.4f), 2, false);
            }
            // Templo superior.
            float top = tierH * tiers;
            k.Box(new Vector3(-2.5f, top + 2f, 0f), new Vector3(1f, 4f, 7f), 0);
            k.Box(new Vector3(2.5f, top + 2f, 0f), new Vector3(1f, 4f, 7f), 0);
            k.Box(new Vector3(0f, top + 2f, -3f), new Vector3(6f, 4f, 1f), 0);
            k.Box(new Vector3(-1.9f, top + 2f, 3f), new Vector3(2.2f, 4f, 1f), 0);
            k.Box(new Vector3(1.9f, top + 2f, 3f), new Vector3(2.2f, 4f, 1f), 0);
            k.Box(new Vector3(0f, top + 3.4f, 3f), new Vector3(1.6f, 1.2f, 1f), 0);
            k.Box(new Vector3(0f, top + 4.3f, 0f), new Vector3(6.4f, 0.6f, 7.4f), 1);
            k.Box(new Vector3(0f, top + 5.6f, 0f), new Vector3(3f, 2f, 5f), 0); // crestería

            // Escalinata (la dirección +Z local apunta al oeste tras la rotación).
            const int steps = 50;
            float stepH = top / steps;
            float run = 18f / steps;
            for (int i = 0; i < steps; i++)
            {
                float y = stepH * (i + 1);
                float zFront = baseSize * 0.5f + 6f - i * run;
                float depth = run + 0.05f;
                k.Box(new Vector3(0f, y * 0.5f, zFront - depth * 0.5f), new Vector3(5f, y, depth), 2);
            }
            k.Box(new Vector3(-2.9f, top * 0.5f, baseSize * 0.5f - 3f), new Vector3(0.8f, top, 18f), 1, false, new Vector3(-40f, 0f, 0f));
            k.Box(new Vector3(2.9f, top * 0.5f, baseSize * 0.5f - 3f), new Vector3(0.8f, top, 18f), 1, false, new Vector3(-40f, 0f, 0f));
            k.Finish();
            island.Occupy(c, 18f);

            // Estelas y bloques caídos.
            var rnd = new System.Random(42);
            var extras = new Kit("Estelas", parent, G(c), 0f, art.MayaStone, art.MossStone);
            for (int i = 0; i < 6; i++)
            {
                float a = -60f + i * 24f;
                Vector2 sp = c + (Vector2)(Quaternion.Euler(0f, 0f, -a) * new Vector2(-26f, 0f));
                Vector3 local = G(sp) - G(c);
                extras.Box(local + new Vector3(0f, 1.4f, 0f), new Vector3(1.2f, 2.8f, 0.45f), 0, true, new Vector3(0f, (float)rnd.NextDouble() * 30f, (float)rnd.NextDouble() * 8f));
            }
            for (int i = 0; i < 14; i++)
            {
                Vector2 bp = c + new Vector2(((float)rnd.NextDouble() - 0.5f) * 50f, ((float)rnd.NextDouble() - 0.5f) * 50f);
                if (Vector2.Distance(bp, c) < 16f) continue;
                Vector3 local = G(bp) - G(c);
                Vector3 size = new Vector3(0.8f + (float)rnd.NextDouble() * 1.4f, 0.5f + (float)rnd.NextDouble() * 0.6f, 0.6f + (float)rnd.NextDouble());
                extras.Box(local + new Vector3(0f, size.y * 0.4f, 0f), size, 1, true,
                    new Vector3((float)rnd.NextDouble() * 15f, (float)rnd.NextDouble() * 360f, (float)rnd.NextDouble() * 15f));
            }
            extras.Finish();

            // Plataforma secundaria (juego de pelota simplificado).
            Vector2 ball = c + new Vector2(-6f, -30f);
            var bk = new Kit("Plataforma", parent, G(ball) - Vector3.up * 0.2f, 0f, art.MayaStone, art.MossStone);
            bk.Box(new Vector3(-5f, 1.2f, 0f), new Vector3(3f, 2.4f, 16f), 0, true, new Vector3(0f, 0f, -12f));
            bk.Box(new Vector3(5f, 1.2f, 0f), new Vector3(3f, 2.4f, 16f), 1, true, new Vector3(0f, 0f, 12f));
            bk.Finish();
            island.Occupy(ball, 9f);
        }

        // =================================================================== Cueva del Eco

        private void BuildCave()
        {
            var parent = new GameObject("Cueva_del_Eco").transform;
            parent.SetParent(root, false);
            Vector2 entrance = IslandLayout.CaveEntrance;
            Vector3 origin = G(entrance + new Vector2(12f, 0f));
            // Local: +X hacia el interior (este), entrada en x = -9.
            var k = new Kit("Camara", parent, origin, 90f, art.DarkRock, art.Rock);
            const float len = 18f, wid = 9f, hgt = 4.6f, t = 1.2f;
            // Tras girar 90°, +Z local apunta al este: la cueva se alarga en Z.
            k.Box(new Vector3(-wid * 0.5f - t * 0.5f, hgt * 0.5f - 0.5f, 0f), new Vector3(t, hgt + 1f, len), 0);
            k.Box(new Vector3(wid * 0.5f + t * 0.5f, hgt * 0.5f - 0.5f, 0f), new Vector3(t, hgt + 1f, len), 0);
            k.Box(new Vector3(0f, hgt * 0.5f - 0.5f, len * 0.5f + t * 0.5f), new Vector3(wid + t * 2f, hgt + 1f, t), 0);
            k.Box(new Vector3(0f, hgt + t * 0.5f, 0f), new Vector3(wid + t * 2f, t, len + t), 0);
            // Arco de entrada.
            k.Box(new Vector3(0f, hgt - 0.4f, -len * 0.5f), new Vector3(wid + t * 2f, 1.2f, 1.2f), 0);
            // Estalagmitas.
            Mesh cone = MeshKit.Cone(7, 0f);
            var rnd = new System.Random(5);
            for (int i = 0; i < 9; i++)
            {
                float x = ((float)rnd.NextDouble() - 0.5f) * (wid - 2f), z = (float)rnd.NextDouble() * len * 0.8f - len * 0.25f;
                float h = 0.6f + (float)rnd.NextDouble() * 1.4f;
                k.Mesh(cone, 1, new Vector3(x, -0.1f, z), Vector3.zero, new Vector3(0.6f, h, 0.6f));
                k.Mesh(cone, 0, new Vector3(x * 0.8f, hgt, z + 0.5f), new Vector3(180f, 0f, 0f), new Vector3(0.5f, h * 0.7f, 0.5f));
            }
            k.Finish();

            // Exterior: grandes rocas que forman la colina alrededor de la cámara.
            var rocks = new GameObject("Rocas_Exteriores").transform;
            rocks.SetParent(parent, false);
            Quaternion rot = Quaternion.Euler(0f, 90f, 0f);
            Vector3[] placements =
            {
                new Vector3(-wid * 0.5f - 7f, 2f, -len * 0.5f + 1f), new Vector3(wid * 0.5f + 7f, 2f, -len * 0.5f + 1f),
                new Vector3(-wid * 0.5f - 7f, 3f, 3f), new Vector3(wid * 0.5f + 7f, 3f, 2f),
                new Vector3(-wid * 0.5f - 7f, 3f, len * 0.5f), new Vector3(wid * 0.5f + 7f, 3f, len * 0.5f),
                new Vector3(0f, hgt + 5.5f, -4f), new Vector3(0f, hgt + 5.5f, 4f), new Vector3(-3f, hgt + 5f, len * 0.5f),
                new Vector3(3f, hgt + 5.2f, -len * 0.5f + 3f), new Vector3(0f, 3f, len * 0.5f + 6f)
            };
            for (int i = 0; i < placements.Length; i++)
            {
                var go = new GameObject("Roca_" + i);
                go.transform.SetParent(rocks, false);
                go.transform.position = origin + rot * placements[i];
                go.transform.rotation = Quaternion.Euler((float)rnd.NextDouble() * 30f, (float)rnd.NextDouble() * 360f, 0f);
                go.transform.localScale = new Vector3(7f + (float)rnd.NextDouble() * 2f, 6f + (float)rnd.NextDouble() * 2f, 8f + (float)rnd.NextDouble() * 2f);
                Mesh m = art.RockMeshes[i % art.RockMeshes.Count];
                go.AddComponent<MeshFilter>().sharedMesh = m;
                go.AddComponent<MeshRenderer>().sharedMaterial = art.DarkRock;
                go.AddComponent<MeshCollider>().sharedMesh = m;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            }

            // Luz tenue en el interior.
            var lightGo = new GameObject("Luz_Cueva");
            lightGo.transform.SetParent(parent, false);
            lightGo.transform.position = origin + rot * new Vector3(0f, 2.5f, 5f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 12f;
            light.intensity = 1.2f;
            light.color = new Color(0.55f, 0.75f, 1f);
            light.shadows = LightShadows.None;

            island.Occupy(entrance + new Vector2(12f, 0f), 16f);
        }

        // =================================================================== Restos del accidente

        private void BuildCrashSite()
        {
            var parent = new GameObject("Restos_del_Accidente").transform;
            parent.SetParent(root, false);
            Vector2 c = IslandLayout.CrashSite;
            var k = new Kit("Avioneta", parent, G(c) - Vector3.up * 0.3f, 35f, art.PlanePaint, art.PlaneStripe, art.Metal, art.DarkRock, art.Wood);

            // Fuselaje (inclinado, medio enterrado).
            k.Mesh(MeshKit.Cylinder, 0, new Vector3(0f, 0.9f, 0f), new Vector3(84f, 0f, 0f), new Vector3(1.7f, 3.6f, 1.7f));
            k.Collider(new Vector3(0f, 0.9f, 0f), new Vector3(1.6f, 1.6f, 7f), new Vector3(-6f, 0f, 0f));
            k.Mesh(MeshKit.Sphere, 0, new Vector3(0f, 1.25f, 3.5f), Vector3.zero, new Vector3(1.7f, 1.6f, 2f));
            k.Box(new Vector3(0f, 1.6f, 2.8f), new Vector3(1.3f, 0.5f, 0.9f), 3, false, new Vector3(-20f, 0f, 0f)); // parabrisas
            k.Box(new Vector3(0f, 0.95f, 0f), new Vector3(1.72f, 0.25f, 6.6f), 1, false, new Vector3(-6f, 0f, 0f)); // franja
            // Cola.
            k.Box(new Vector3(0f, 1.2f, -4.2f), new Vector3(0.9f, 0.9f, 2.4f), 0, true, new Vector3(-12f, 0f, 0f));
            k.Box(new Vector3(0f, 2.3f, -5f), new Vector3(0.15f, 1.8f, 1.4f), 1, true, new Vector3(-15f, 0f, 0f));
            k.Box(new Vector3(0f, 1.5f, -5.1f), new Vector3(3.4f, 0.1f, 0.9f), 0, false, new Vector3(0f, 0f, 8f));
            // Ala derecha unida, ala izquierda arrancada.
            k.Box(new Vector3(4f, 1.5f, 0.6f), new Vector3(6.5f, 0.16f, 1.5f), 0, true, new Vector3(0f, 0f, 6f));
            k.Box(new Vector3(-6.5f, 0.25f, -2.5f), new Vector3(5.5f, 0.16f, 1.5f), 0, true, new Vector3(4f, 38f, -10f));
            k.Box(new Vector3(-6.4f, 0.3f, -2.4f), new Vector3(1.6f, 0.17f, 1.52f), 1, false, new Vector3(4f, 38f, -10f));
            // Hélice en el suelo.
            for (int i = 0; i < 3; i++)
                k.Box(new Vector3(2.5f, 0.12f, 6f), new Vector3(0.18f, 0.06f, 1.9f), 2, false, new Vector3(0f, i * 120f, 0f));
            // Restos y equipaje.
            k.Box(new Vector3(-2.5f, 0.3f, 3.5f), new Vector3(0.8f, 0.6f, 0.5f), 4);
            k.Box(new Vector3(-3.2f, 0.2f, 4.4f), new Vector3(0.6f, 0.4f, 0.35f), 1);
            k.Box(new Vector3(3.2f, 0.15f, -2f), new Vector3(1.2f, 0.06f, 0.8f), 2, false, new Vector3(0f, 25f, 4f));
            k.Box(new Vector3(1.8f, 0.1f, 4f), new Vector3(0.9f, 0.05f, 0.6f), 2, false, new Vector3(0f, 70f, 8f));
            k.Finish();
            island.Occupy(c, 9f);

            Vector3 smokePos = G(c) + Quaternion.Euler(0f, 35f, 0f) * new Vector3(0f, 1.5f, 3.4f);
            IslandBuilder.CreateParticles("Humo_Motor", parent, smokePos, art.Smoke, new Color(0.35f, 0.35f, 0.35f, 0.55f), 1.6f, 6f, 1.2f, 0.3f, 6f);

            // Fogata apagada: el primer "refugio" improvisado.
            Vector2 fire = c + new Vector2(5f, -9f);
            var f = new Kit("Fogata_Apagada", parent, G(fire), 0f, art.Rock, art.Ember, art.Wood);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f;
                f.Mesh(art.RockMeshes[i % 4], 0, Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.1f, 0.7f), new Vector3(0f, a, 0f), new Vector3(0.35f, 0.25f, 0.3f));
            }
            f.Box(new Vector3(0f, 0.04f, 0f), new Vector3(1f, 0.05f, 1f), 1, false);
            f.Box(new Vector3(0f, 0.15f, 0f), new Vector3(0.12f, 0.12f, 1f), 2, false, new Vector3(0f, 30f, 0f));
            f.Box(new Vector3(0f, 0.15f, 0f), new Vector3(0.12f, 0.12f, 1f), 2, false, new Vector3(0f, -40f, 0f));
            f.Finish();
            island.Occupy(fire, 2f);
        }

        // =================================================================== Puentes

        private void BuildBridges()
        {
            var parent = new GameObject("Puentes").transform;
            parent.SetParent(root, false);
            var built = new List<Vector2>();
            int count = 0;

            foreach (var trail in island.TrailLines)
            foreach (var river in island.Rivers)
            {
                for (int i = 0; i < trail.Count - 1; i++)
                for (int j = 0; j < river.Samples.Count - 1; j++)
                {
                    if (!SegmentIntersection(trail[i], trail[i + 1], river.Samples[j], river.Samples[j + 1], out Vector2 hit)) continue;
                    if (river.Surface[j] < IslandLayout.SeaLevel + 0.5f) continue;
                    if (IslandLayout.LakeMetric(hit.x, hit.y) < 1.1f) continue;
                    bool duplicate = false;
                    foreach (var b in built) if (Vector2.Distance(b, hit) < 15f) duplicate = true;
                    if (duplicate) continue;
                    built.Add(hit);

                    Vector2 dir = (trail[i + 1] - trail[i]).normalized;
                    Bridge(parent, "Puente_" + (++count), hit, dir, river.HalfWidth, river.Surface[j]);
                }
            }
        }

        private void Bridge(Transform parent, string name, Vector2 center, Vector2 dir, float riverHalf, float surface)
        {
            float half = riverHalf + 3.5f;
            Vector2 a = center - dir * half, b = center + dir * half;
            float ya = Mathf.Max(island.GroundY(a.x, a.y), surface + 0.5f);
            float yb = Mathf.Max(island.GroundY(b.x, b.y), surface + 0.5f);
            float mid = Mathf.Max((ya + yb) * 0.5f, surface + 0.9f);
            float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(yb - ya, half * 2f) * Mathf.Rad2Deg;

            var k = new Kit(name, parent, new Vector3(center.x, mid, center.y), yaw, art.Wood, art.DarkWood);
            float length = half * 2f + 1f;
            k.Box(new Vector3(0f, 0f, 0f), new Vector3(2.6f, 0.25f, length), 0, true, new Vector3(pitch, 0f, 0f));
            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(new Vector3(s * 1.25f, 0.6f, 0f), new Vector3(0.1f, 0.1f, length), 1, true, new Vector3(pitch, 0f, 0f));
                for (float z = -half; z <= half + 0.01f; z += 2.5f)
                {
                    float y = -z * Mathf.Tan(pitch * Mathf.Deg2Rad);
                    k.Box(new Vector3(s * 1.25f, y + 0.3f, z), new Vector3(0.14f, 0.8f, 0.14f), 1, false);
                }
            }
            // Pilotes.
            k.Box(new Vector3(-1.1f, -1.2f, 0f), new Vector3(0.25f, 2.4f, 0.25f), 1, false);
            k.Box(new Vector3(1.1f, -1.2f, 0f), new Vector3(0.25f, 2.4f, 0.25f), 1, false);
            k.Finish();
        }

        private static bool SegmentIntersection(Vector2 p1, Vector2 p2, Vector2 p3, Vector2 p4, out Vector2 hit)
        {
            hit = Vector2.zero;
            Vector2 r = p2 - p1, s = p4 - p3;
            float denom = r.x * s.y - r.y * s.x;
            if (Mathf.Abs(denom) < 1e-5f) return false;
            Vector2 qp = p3 - p1;
            float t = (qp.x * s.y - qp.y * s.x) / denom;
            float u = (qp.x * r.y - qp.y * r.x) / denom;
            if (t < 0f || t > 1f || u < 0f || u > 1f) return false;
            hit = p1 + r * t;
            return true;
        }
    }
}
