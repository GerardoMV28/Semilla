using System;
using UnityEngine;
using MisionBotanica.Core;

namespace MisionBotanica.Level2
{
    public enum ElementKind
    {
        Agua = 0,
        Sol = 1,
        Tierra = 2,
        DistractorSmog = 3,
        DistractorPlaga = 4
    }

    public enum MovementBehavior
    {
        StraightFall,
        ZigZag,
        PatrolDescend
    }

    public class BotanicalTarget : MonoBehaviour
    {
        public ElementKind kind;
        public MovementBehavior behavior;
        public float fallSpeed = 1.6f;
        public float horizontalAmp = 1.4f;
        public float horizontalFreq = 2.1f;

        public Action<BotanicalTarget> OnReachedBottom;

        private float spawnX;
        private float age;
        private float patrolDir = 1f;
        private bool resolved;

        public bool IsDistractor => kind == ElementKind.DistractorSmog || kind == ElementKind.DistractorPlaga;

        public string DisplayTag
        {
            get
            {
                switch (kind)
                {
                    case ElementKind.Agua: return "AGUA";
                    case ElementKind.Sol: return "SOL";
                    case ElementKind.Tierra: return "TIERRA";
                    case ElementKind.DistractorSmog: return "SMOG";
                    default: return "PLAGA";
                }
            }
        }

        public static Color GetElementColor(ElementKind k)
        {
            switch (k)
            {
                case ElementKind.Agua: return UIFactory.BlueAccent;
                case ElementKind.Sol: return UIFactory.YellowAccent;
                case ElementKind.Tierra: return new Color(0.68f, 0.45f, 0.32f, 1f);
                case ElementKind.DistractorSmog: return new Color(0.55f, 0.48f, 0.65f, 1f);
                default: return UIFactory.RedDanger;
            }
        }

        public static string GetSpriteName(ElementKind k)
        {
            switch (k)
            {
                case ElementKind.Agua: return "water_drop";
                case ElementKind.Sol: return "sun_ray";
                case ElementKind.Tierra: return "soil_clod";
                case ElementKind.DistractorSmog: return "distractor_smog";
                default: return "distractor_plaga";
            }
        }

        public void Initialize(ElementKind elementKind, MovementBehavior moveBehavior, float speed)
        {
            kind = elementKind;
            behavior = moveBehavior;
            fallSpeed = speed;
            spawnX = transform.position.x;
            patrolDir = UnityEngine.Random.value > 0.5f ? 1f : -1f;

            // World-space label below falling item
            var labelGo = new GameObject("TagLabel");
            labelGo.transform.SetParent(transform, false);
            labelGo.transform.localPosition = new Vector3(0f, -0.78f, 0f);
            var tm = labelGo.AddComponent<TextMesh>();
            tm.text = DisplayTag;
            tm.fontSize = 36;
            tm.characterSize = 0.085f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = IsDistractor ? new Color(1f, 0.62f, 0.62f) : Color.white;
            var mr = labelGo.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 30;
        }

        public bool TryConsume()
        {
            if (resolved) return false;
            resolved = true;
            return true;
        }

        private void Update()
        {
            if (resolved) return;
            age += Time.deltaTime;
            Vector3 p = transform.position;

            switch (behavior)
            {
                case MovementBehavior.StraightFall:
                    p.y -= fallSpeed * Time.deltaTime;
                    break;

                case MovementBehavior.ZigZag:
                    p.y -= fallSpeed * Time.deltaTime;
                    p.x = Mathf.Clamp(spawnX + Mathf.Sin(age * horizontalFreq) * horizontalAmp, -6.6f, 6.6f);
                    break;

                case MovementBehavior.PatrolDescend:
                    p.x += patrolDir * (fallSpeed * 1.35f) * Time.deltaTime;
                    p.y -= fallSpeed * 0.80f * Time.deltaTime;
                    if (p.x > 6.5f) { p.x = 6.5f; patrolDir = -1f; }
                    if (p.x < -6.5f) { p.x = -6.5f; patrolDir = 1f; }
                    break;
            }

            transform.position = p;

            if (p.y < -3.9f)
            {
                resolved = true;
                OnReachedBottom?.Invoke(this);
                Destroy(gameObject);
            }
        }
    }

    /// <summary>
    /// Movable seed/sprout catcher that slides horizontally via Arrow keys, A/D,
    /// or Touch/Mouse drag and detects falling elements directly.
    /// </summary>
    public class PlantCatcherTrigger : MonoBehaviour
    {
        public Action<BotanicalTarget> OnCaughtTarget;

        private void OnTriggerEnter2D(Collider2D other)
        {
            var target = other.GetComponent<BotanicalTarget>();
            if (target == null) return;
            if (!target.TryConsume()) return;

            OnCaughtTarget?.Invoke(target);
            Destroy(target.gameObject);
        }
    }

    /// <summary>
    /// Optional upward root pulse fired with Space from the moving sprout
    /// so players can also intercept falling elements directly above them.
    /// </summary>
    public class RootProjectile : MonoBehaviour
    {
        public ElementKind ammoType;
        public float speed = 13.5f;
        public Action<RootProjectile, BotanicalTarget> OnHitTarget;
        public Action<RootProjectile> OnExpired;

        private bool consumed;

        private void Update()
        {
            if (consumed) return;
            transform.position += Vector3.up * (speed * Time.deltaTime);

            if (transform.position.y > 6.5f)
            {
                consumed = true;
                OnExpired?.Invoke(this);
                Destroy(gameObject);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (consumed) return;
            var target = other.GetComponent<BotanicalTarget>();
            if (target == null) return;
            if (!target.TryConsume()) return;

            consumed = true;
            OnHitTarget?.Invoke(this, target);
            Destroy(target.gameObject);
            Destroy(gameObject);
        }
    }
}
