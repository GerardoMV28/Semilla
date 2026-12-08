using UnityEngine;

namespace MisionBotanica.Core
{
    /// <summary>
    /// World-space rising text popup for immediate visual feedback (+100, -50, ✓ ¡Listo!, etc.).
    /// </summary>
    public class FloatingPopup : MonoBehaviour
    {
        private TextMesh textMesh;
        private float lifetime = 0.95f;
        private float age;
        private Color baseColor;

        public static void Spawn(Vector3 worldPos, string text, Color color, float duration = 0.95f)
        {
            var go = new GameObject("FloatingPopup");
            go.transform.position = worldPos + Vector3.up * 0.45f;

            var popup = go.AddComponent<FloatingPopup>();
            popup.lifetime = duration;
            popup.baseColor = color;

            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 42;
            tm.characterSize = 0.085f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = color;
            popup.textMesh = tm;

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 60;
        }

        private void Update()
        {
            age += Time.deltaTime;
            transform.position += Vector3.up * (1.35f * Time.deltaTime);

            if (textMesh != null)
            {
                float alpha = 1f - Mathf.Clamp01(age / lifetime);
                textMesh.color = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);
            }

            if (age >= lifetime)
            {
                Destroy(gameObject);
            }
        }
    }
}
