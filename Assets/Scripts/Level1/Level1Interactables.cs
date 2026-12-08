using System;
using UnityEngine;
using MisionBotanica.Core;

namespace MisionBotanica.Level1
{
    public enum CollectibleType
    {
        Water,
        Sun
    }

    public class CollectibleItem : MonoBehaviour
    {
        public CollectibleType itemType;
        public int pointValue = 100;
        public Action<CollectibleItem> OnCollected;

        private Vector3 startPos;
        private float phase;
        private bool collected;

        private void Start()
        {
            startPos = transform.position;
            phase = UnityEngine.Random.Range(0f, 6.28f);
        }

        private void Update()
        {
            if (collected) return;
            float yOff = Mathf.Sin(Time.time * 2.8f + phase) * 0.16f;
            transform.position = startPos + Vector3.up * yOff;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (collected) return;
            if (other.GetComponent<SeedPlayerController>() == null) return;

            collected = true;
            Color fxColor = itemType == CollectibleType.Water ? UIFactory.BlueAccent : UIFactory.YellowAccent;
            string sfx = itemType == CollectibleType.Water ? "sfx_collect_water" : "sfx_collect_sun";
            GameAssets.SpawnBurst(transform.position, fxColor, 14, "circle_soft", 3.2f);
            AudioManager.EnsureInstance().PlaySfx(sfx);

            OnCollected?.Invoke(this);
            Destroy(gameObject);
        }
    }

    public class BounceMushroom : MonoBehaviour
    {
        public float bounceForce = 16.5f;
        public Action OnBounced;

        private Vector3 baseScale;
        private float squish;

        private void Start()
        {
            baseScale = transform.localScale;
        }

        private void Update()
        {
            if (squish > 0f)
            {
                squish = Mathf.Max(0f, squish - Time.deltaTime * 4f);
                float sx = 1f + squish * 0.25f;
                float sy = 1f - squish * 0.25f;
                transform.localScale = new Vector3(baseScale.x * sx, baseScale.y * sy, baseScale.z);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var player = other.GetComponent<SeedPlayerController>();
            if (player == null) return;
            squish = 1f;
            player.ApplyBounce(bounceForce);
            OnBounced?.Invoke();
        }
    }

    public class TutorialTriggerZone : MonoBehaviour
    {
        public string hintMessage;
        public Action<string> OnEntered;
        private bool triggeredOnce;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponent<SeedPlayerController>() == null) return;
            OnEntered?.Invoke(hintMessage);
            if (!triggeredOnce)
            {
                triggeredOnce = true;
            }
        }
    }

    public class FertileHoleGoal : MonoBehaviour
    {
        public Action OnReached;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponent<SeedPlayerController>() == null) return;
            OnReached?.Invoke();
        }
    }

    public class SafeRespawnZone : MonoBehaviour
    {
        public Action OnSoftFall;

        private void OnTriggerEnter2D(Collider2D other)
        {
            var player = other.GetComponent<SeedPlayerController>();
            if (player == null) return;
            player.RespawnAtSafePoint();
            OnSoftFall?.Invoke();
        }
    }

    public class ExceptionalDroughtZone : MonoBehaviour
    {
        public Action OnDroughtGameOver;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponent<SeedPlayerController>() == null) return;
            OnDroughtGameOver?.Invoke();
        }
    }
}
