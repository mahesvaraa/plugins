using System.Collections; 
using System.Collections.Generic; 
using SDG.Unturned;
using UnityEngine;
using GrapplingRod;

namespace GrapplingRod.Components
{
    public class GrappleBobber : MonoBehaviour
    {
        public Player Owner { get; set; }
        public bool IsStuck { get; private set; } 
        private Rigidbody rb;
        private Vector3 stuckPosition;
        private Transform stuckTransform;
        private Vector3 localStuckPosition;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
        }

        private void FixedUpdate()
        {
            if (IsStuck)
            {
                if (stuckTransform != null)
                {
                    transform.position = stuckTransform.TransformPoint(localStuckPosition);
                }
                else
                {
                    transform.position = stuckPosition;
                }
                return;
            }

            // Ручная проверка коллизий, так как поплавок маленький и быстрый
            Collider[] hits = Physics.OverlapSphere(transform.position, 0.7f, RayMasks.DAMAGE_SERVER);
            foreach (var hit in hits)
            {
                if (hit.gameObject.CompareTag("Player") || hit.gameObject.name.Contains("Bob")) continue;
                if (hit.isTrigger && !hit.gameObject.name.Contains("Clip")) continue;

                HandleHit(hit, hit.gameObject);
                break;
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            HandleHit(collision.collider, collision.gameObject);
        }

        private void HandleHit(Collider collider, GameObject gameObject)
        {
            if (IsStuck) return;

            // Логируем столкновение
            GrapplingRodPlugin.Log($"!!! [Grapple] Bobber hit: {gameObject.name} (Tag: {gameObject.tag}, Layer: {gameObject.layer}) !!!");

            if (collider.isTrigger && !gameObject.name.Contains("Clip")) return; 
            if (gameObject.CompareTag("Player") || gameObject.name.Contains("Bob")) return;

            Stick(collider);
        }

        private void Stick(Collider collider)
        {
            IsStuck = true;
            stuckPosition = transform.position;
            stuckTransform = collider.transform;
            localStuckPosition = stuckTransform.InverseTransformPoint(stuckPosition);

            if (rb != null)
            {
                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.isKinematic = true;
                rb.useGravity = false;
            }

            // Визуально увеличиваем при зацепе
            transform.localScale = Vector3.one * 2f;
            
            GrapplingRodPlugin.Log($"!!! [Grapple] Bobber STUCK to {collider.gameObject.name} at {stuckPosition} !!!");
        }
    }
}
