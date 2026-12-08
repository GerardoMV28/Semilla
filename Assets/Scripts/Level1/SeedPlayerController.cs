using System;
using UnityEngine;
using MisionBotanica.Core;

namespace MisionBotanica.Level1
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(CircleCollider2D))]
    public class SeedPlayerController : MonoBehaviour
    {
        public float moveSpeed = 6.2f;
        public float jumpForce = 12.2f;
        public float coyoteTime = 0.14f;
        public float jumpBufferTime = 0.14f;

        public Action OnMovedFirstTime;
        public Action OnJumpedFirstTime;

        private Rigidbody2D rb;
        private Transform visualTransform;
        private bool isGrounded;
        private float coyoteCounter;
        private float jumpBufferCounter;
        private bool hasMoved;
        private bool hasJumped;
        private bool controlEnabled = true;
        private float touchHorizontal;

        private Vector3 lastSafePosition;
        private Vector3 baseVisualScale = Vector3.one;
        private float visualSquashTimer;

        public void Initialize(Transform visual)
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 3.0f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            visualTransform = visual;
            if (visualTransform != null)
                baseVisualScale = visualTransform.localScale;

            lastSafePosition = transform.position;
        }

        public void SetTouchHorizontal(float dir)
        {
            touchHorizontal = Mathf.Clamp(dir, -1f, 1f);
        }

        public void RequestTouchJump()
        {
            if (!controlEnabled) return;
            jumpBufferCounter = jumpBufferTime;
        }

        public void SetControlEnabled(bool enabled)
        {
            controlEnabled = enabled;
            if (!enabled && rb != null)
            {
                rb.velocity = Vector2.zero;
            }
        }

        public void SetCheckpoint(Vector3 pos)
        {
            lastSafePosition = pos;
        }

        public void RespawnAtSafePoint()
        {
            transform.position = lastSafePosition + Vector3.up * 0.6f;
            if (rb != null) rb.velocity = Vector2.zero;
            GameAssets.SpawnBurst(transform.position, new Color(0.6f, 0.9f, 0.45f), 10, "leaf_particle", 2.4f);
            AudioManager.EnsureInstance().PlaySfx("sfx_bounce", 0.9f);
        }

        public void ApplyBounce(float force)
        {
            if (rb == null) return;
            rb.velocity = new Vector2(rb.velocity.x, force);
            coyoteCounter = 0f;
            TriggerSquash(new Vector3(0.76f, 1.30f, 1f));
            AudioManager.EnsureInstance().PlaySfx("sfx_bounce", 1.05f);
            GameAssets.SpawnBurst(transform.position + Vector3.down * 0.35f, UIFactory.YellowAccent, 12, "circle_soft", 3.4f);
        }

        private void Update()
        {
            if (!controlEnabled) return;

            float moveInput = Mathf.Clamp(Input.GetAxisRaw("Horizontal") + touchHorizontal, -1f, 1f);
            if (!hasMoved && Mathf.Abs(moveInput) > 0.1f)
            {
                hasMoved = true;
                OnMovedFirstTime?.Invoke();
            }

            if (isGrounded)
            {
                coyoteCounter = coyoteTime;
                if (rb.velocity.y <= 0.1f)
                    lastSafePosition = transform.position;
            }
            else
            {
                coyoteCounter -= Time.deltaTime;
            }

            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
            {
                jumpBufferCounter = jumpBufferTime;
            }
            else
            {
                jumpBufferCounter -= Time.deltaTime;
            }

            if (jumpBufferCounter > 0f && coyoteCounter > 0f)
            {
                rb.velocity = new Vector2(rb.velocity.x, jumpForce);
                jumpBufferCounter = 0f;
                coyoteCounter = 0f;
                isGrounded = false;
                TriggerSquash(new Vector3(0.82f, 1.24f, 1f));
                AudioManager.EnsureInstance().PlaySfx("sfx_jump");
                GameAssets.SpawnBurst(transform.position + Vector3.down * 0.4f, new Color(0.75f, 0.80f, 0.78f), 6, "circle_soft", 1.8f);

                if (!hasJumped)
                {
                    hasJumped = true;
                    OnJumpedFirstTime?.Invoke();
                }
            }

            // Rolling animation & squash recovery
            if (visualTransform != null)
            {
                if (Mathf.Abs(rb.velocity.x) > 0.15f)
                {
                    visualTransform.Rotate(0f, 0f, -rb.velocity.x * 95f * Time.deltaTime);
                }

                if (visualSquashTimer > 0f)
                {
                    visualSquashTimer -= Time.deltaTime;
                    visualTransform.localScale = Vector3.Lerp(visualTransform.localScale, baseVisualScale, Time.deltaTime * 10f);
                }
                else
                {
                    visualTransform.localScale = Vector3.Lerp(visualTransform.localScale, baseVisualScale, Time.deltaTime * 12f);
                }
            }
        }

        private void FixedUpdate()
        {
            if (!controlEnabled || rb == null) return;
            float moveInput = Mathf.Clamp(Input.GetAxisRaw("Horizontal") + touchHorizontal, -1f, 1f);
            float targetVx = moveInput * moveSpeed;
            float accel = isGrounded ? 18f : 11f;
            float newVx = Mathf.Lerp(rb.velocity.x, targetVx, Time.fixedDeltaTime * accel);
            rb.velocity = new Vector2(newVx, rb.velocity.y);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            for (int i = 0; i < collision.contactCount; i++)
            {
                if (collision.GetContact(i).normal.y > 0.55f)
                {
                    if (!isGrounded)
                    {
                        TriggerSquash(new Vector3(1.20f, 0.82f, 1f));
                    }
                    isGrounded = true;
                    return;
                }
            }
        }

        private void OnCollisionExit2D(Collision2D collision)
        {
            isGrounded = false;
        }

        private void TriggerSquash(Vector3 scaleFactor)
        {
            if (visualTransform == null) return;
            visualTransform.localScale = new Vector3(
                baseVisualScale.x * scaleFactor.x,
                baseVisualScale.y * scaleFactor.y,
                baseVisualScale.z
            );
            visualSquashTimer = 0.25f;
        }
    }
}
