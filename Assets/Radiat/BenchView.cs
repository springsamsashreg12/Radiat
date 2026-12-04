using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

namespace Radiat
{
    public class BenchView : MonoBehaviour
    {
        public Bench bench;
        public Mesh particle;
        public Material particleMaterial, deviceMaterial;

        readonly List<Transform> particlePool = new List<Transform>();
        Transform particleRoot;
        int visibleParticles;
        Material particleRuntime, equipmentRuntime;

        void Awake()
        {
            if (!bench) bench = GetComponent<Bench>();
            var labCamera = Camera.main;
            if (!labCamera) labCamera = FindFirstObjectByType<Camera>();
            if (labCamera) labCamera.backgroundColor = new Color(.032f, .071f, .049f);

            if (!particle)
            {
                var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sphere.SetActive(false);
                particle = sphere.GetComponent<MeshFilter>().sharedMesh;
                Destroy(sphere);
            }

            equipmentRuntime = MakeRuntimeMaterial(deviceMaterial, "Radiat Equipment");
            particleRuntime = MakeRuntimeMaterial(particleMaterial, "Radiat Particles");
            particleRoot = new GameObject("Particles").transform;
            particleRoot.SetParent(transform, false);
            var green = new Color(.43f, 1, .54f);
            particleRuntime.color = green;
            if (particleRuntime.HasProperty("_EmissionColor"))
            {
                particleRuntime.EnableKeyword("_EMISSION");
                particleRuntime.SetColor("_EmissionColor", green * .65f);
            }
        }

        static Material MakeRuntimeMaterial(Material source, string materialName)
        {
            // Resources keeps the fallback available even when old scene references are broken.
            Shader shader = Resources.Load<Shader>("Radiat/SurfaceFallback");
            if (shader && shader.isSupported)
                return new Material(shader) { name = materialName };
            if (source && source.shader && source.shader.isSupported)
                return new Material(source) { name = materialName };
            return new Material(Shader.Find("Unlit/Color")) { name = materialName };
        }

        void OnEnable()
        {
            if (particleRoot) particleRoot.gameObject.SetActive(true);
        }

        void OnDisable()
        {
            if (particleRoot) particleRoot.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (particleRoot) Destroy(particleRoot.gameObject);
            Destroy(particleRuntime);
            Destroy(equipmentRuntime);
        }

        internal void RefreshDevice(BenchDevice device, bool selected)
        {
            var skin = device.GetComponent<DeviceView>();
            if (!skin)
            {
                skin = device.gameObject.AddComponent<DeviceView>();
                skin.Init(device, particle, equipmentRuntime);
            }
            skin.Refresh(selected);
        }

        void LateUpdate()
        {
            if (!bench) return;

            var list = bench.Grains;
            for (int i = particlePool.Count; i < list.Count; i++)
            {
                var sphere = new GameObject($"Particle {i + 1}");
                sphere.SetActive(false);
                sphere.transform.SetParent(particleRoot, false);
                sphere.transform.localScale = Vector3.one * .088f;
                sphere.AddComponent<MeshFilter>().sharedMesh = particle;
                var renderer = sphere.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = particleRuntime;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                particlePool.Add(sphere.transform);
            }
            for (int i = list.Count; i < visibleParticles; i++)
                particlePool[i].gameObject.SetActive(false);
            for (int i = 0; i < list.Count; i++)
            {
                particlePool[i].position = list[i].Position;
                if (i >= visibleParticles) particlePool[i].gameObject.SetActive(true);
            }
            visibleParticles = list.Count;

            foreach (var device in bench.Equipment)
                RefreshDevice(device, device == bench.Selected);
        }
    }
}
