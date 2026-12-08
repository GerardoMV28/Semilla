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
        public float horizontalAmp = 1.5f;
        public float horizontalFreq = 2.2f;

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
                case ElementKind.Agua: return "bug_agua";
                case ElementKind.Sol: return "bug_sol";
                case ElementKind.Tierra: return "bug_tierra";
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

            // Attach readable world-space label below sprite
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
            tm.color = IsDistractor ? new Color(1f, 0.65f, 0.65f) : Color.white;
            var mr = labelGo.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 30;
        }

        public void MarkResolved()
        {
            resolved = true;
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
                    p.x = Mathf.Clamp(spawnX + Mathf.Sin(age * horizontalFreq) * horizontalAmp, -6.5f, 6.5f);
                    break;

                case MovementBehavior.PatrolDescend:
                    p.x += patrolDir * (fallSpeed * 1.45f) * Time.deltaTime;
                    p.y -= fallSpeed * 0.78f * Time.deltaTime;
                    if (p.x > 6.4f) { p.x = 6.4f; patrolDir = -1f; }
                    if (p.x < -6.4f) { p.x = -6.4f; patrolDir = 1f; }
                    break;
            }

            transform.position = p;

            if (p.y < -3.6f)
            {
                resolved = true;
                OnReachedBottom?.Invoke(this);
                Destroy(gameObject);
            }
        }
    }

    public class RootProjectile : MonoBehaviour
    {
        public ElementKind ammoType;
        public Vector2 direction;
        public float speed = 13.5f;
        public Action<RootProjectile, BotanicalTarget> OnHitTarget;
        public Action<RootProjectile> OnExpired;

        private bool consumed;

        private void Update()
        {
            if (consumed) return;
            transform.position += (Vector3)(direction * speed * Time.deltaTime);

            if (Mathf.Abs(transform.position.x) > 10f || transform.position.y > 7f || transform.position.y < -6f)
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

            consumed = true;
            target.MarkResolved();
            OnHitTarget?.Invoke(this, target);
            Destroy(target.gameObject);
            Destroy(gameObject);
        }
    }
}
