using System.Collections.Generic;
using UnityEngine;

namespace MisionBotanica.Core
{
    public static class GameAssets
    {
        private static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();
        private static Font cachedFont;

        public static Font DefaultFont
        {
            get
            {
                if (cachedFont == null)
                {
                    cachedFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
                    if (cachedFont == null)
                        cachedFont = Font.CreateDynamicFontFromOSFont("Arial", 18);
                }
                return cachedFont;
            }
        }

        public static Sprite GetSprite(string spriteName)
        {
            if (string.IsNullOrEmpty(spriteName)) return null;
            if (SpriteCache.TryGetValue(spriteName, out Sprite cached) && cached != null)
                return cached;

            Sprite sp = Resources.Load<Sprite>("Sprites/" + spriteName);
            if (sp == null)
            {
                Texture2D tex = Resources.Load<Texture2D>("Sprites/" + spriteName);
                if (tex != null)
                {
                    sp = Sprite.Create(
                        tex,
                        new Rect(0, 0, tex.width, tex.height),
                        new Vector2(0.5f, 0.5f),
                        100f
                    );
                }
            }

            if (sp != null)
                SpriteCache[spriteName] = sp;
            return sp;
        }

        public static void SpawnBurst(Vector3 position, Color color, int count = 14, string spriteName = "leaf_particle", float speed = 3.2f)
        {
            var go = new GameObject("BurstFX");
            go.transform.position = position;
            var ps = go.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.duration = 0.6f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.45f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.36f);
            main.startColor = color;
            main.gravityModifier = 0.45f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.enabled = true;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            emission.rateOverTime = 0;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.25f;

            var colorOverLife = ps.colorOverLifetime;
            colorOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            colorOverLife.color = grad;

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            var shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                var mat = new Material(shader);
                Sprite sp = GetSprite(spriteName);
                if (sp != null) mat.mainTexture = sp.texture;
                renderer.material = mat;
            }
            renderer.sortingOrder = 50;

            ps.Play();
        }

        public static GameObject CreateAmbientLeaves(Transform parent, Vector3 center, float width = 18f)
        {
            var go = new GameObject("AmbientLeafParticles");
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = center;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.42f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startColor = new Color(0.65f, 0.90f, 0.45f, 0.55f);
            main.gravityModifier = 0.04f;

            var emission = ps.emission;
            emission.rateOverTime = 3.5f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(width, 0.5f, 0.1f);

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            var shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                var mat = new Material(shader);
                Sprite sp = GetSprite("leaf_particle");
                if (sp != null) mat.mainTexture = sp.texture;
                renderer.material = mat;
            }
            renderer.sortingOrder = 5;

            ps.Play();
            return go;
        }
    }
}
