using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NeonHarbor.Overworld
{
    /// <summary>Tile-by-tile movement with a solid-collider check and an interact button.</summary>
    public class GridPlayerController : MonoBehaviour
    {
        public static bool InputLocked; // set by dialogue/shop/duel UI

        [SerializeField] float moveSeconds = 0.18f;
        [SerializeField] LayerMask solidMask;
        [SerializeField] InputActionReference move;     // Vector2
        [SerializeField] InputActionReference interact; // Button

        Vector2 _facing = Vector2.down;
        bool _moving;

        void OnEnable() { move.action.Enable(); interact.action.Enable(); }

        void Update()
        {
            if (InputLocked || _moving) return;

            if (interact.action.WasPressedThisFrame()) { TryInteract(); return; }

            var v = move.action.ReadValue<Vector2>();
            if (v == Vector2.zero) return;
            // One axis at a time keeps movement tile-aligned.
            var dir = Mathf.Abs(v.x) > Mathf.Abs(v.y) ? new Vector2(Mathf.Sign(v.x), 0) : new Vector2(0, Mathf.Sign(v.y));
            _facing = dir;
            var target = (Vector2)transform.position + dir;
            if (!Physics2D.OverlapPoint(target, solidMask)) StartCoroutine(Step(target));
        }

        IEnumerator Step(Vector2 target)
        {
            _moving = true;
            Vector2 from = transform.position;
            for (float t = 0; t < 1f; t += Time.deltaTime / moveSeconds)
            {
                transform.position = Vector2.Lerp(from, target, t);
                yield return null;
            }
            transform.position = target;
            _moving = false;
        }

        void TryInteract()
        {
            var hit = Physics2D.OverlapPoint((Vector2)transform.position + _facing);
            if (hit && hit.TryGetComponent<IInteractable>(out var i)) i.Interact(this);
        }
    }

    public interface IInteractable { void Interact(GridPlayerController who); }
}
