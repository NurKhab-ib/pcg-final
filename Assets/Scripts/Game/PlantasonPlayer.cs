using UnityEngine;
using UnityEngine.EventSystems;
using World.Gen;

namespace Game {
    public class PlantasonPlayer : MonoBehaviour {
        [SerializeField] private float moveSpeed = 4.2f;
        [SerializeField, Min(1f)] private float sprintMultiplier = 1.65f;
        [SerializeField, Min(1f)] private float sprintAnimationMultiplier = 1.35f;
        [SerializeField] private float collisionRadius = 0.22f;

        private PlantasonGame game;
        private SpriteRenderer playerRenderer;
        private SpriteRenderer shadowRenderer;
        private Animator animator;
        private static readonly int MoveXId = Animator.StringToHash("MoveX");
        private static readonly int MoveYId = Animator.StringToHash("MoveY");
        private static readonly int IsMovingId = Animator.StringToHash("IsMoving");
        private Vector2 facing = Vector2.down;

        public void Setup(PlantasonGame owner, Vector2 position) {
            game = owner;
            playerRenderer = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();
            transform.position = new Vector3(position.x, position.y, -0.2f);
            game.SetPlayer(this);
            UpdateAnimation(Vector2.zero, false);

            if (shadowRenderer == null) {
                shadowRenderer = SpriteFactory.AddShadow(playerRenderer, 0.85f);
            }

            UpdateSorting();
        }

        private void Update() {
            if (game == null || game.World == null) return;
            if (game.ChestMode) {
                UpdateAnimation(Vector2.zero, false);
                game.HandleChestInput();
                return;
            }

            if (game.PuzzleActive) {
                UpdateAnimation(Vector2.zero, false);
                return;
            }

            Move();
            UpdateSorting();
            ReadActions();
        }

        private void Move() {
            Vector2 input = Vector2.zero;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) input.y += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) input.y -= 1f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) input.x -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) input.x += 1f;
            if (input.sqrMagnitude < 0.01f) {
                UpdateAnimation(Vector2.zero, false);
                return;
            }

            input.Normalize();
            facing = input;
            Vector2 current = transform.position;
            Vector2 start = current;
            bool sprinting = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            Vector2 step = input * moveSpeed * (sprinting ? sprintMultiplier : 1f) * Time.deltaTime;
            Vector2 nextX = new Vector2(current.x + step.x, current.y);
            Vector2 nextY = new Vector2(current.x, current.y + step.y);
            if (CanMoveTo(nextX)) current.x = nextX.x;
            if (CanMoveTo(nextY)) current.y = nextY.y;
            transform.position = new Vector3(current.x, current.y, -0.2f);
            bool moved = (current - start).sqrMagnitude > 0.000001f;
            UpdateAnimation(input, moved, sprinting);
        }

        private void UpdateAnimation(Vector2 movement, bool isMoving, bool sprinting = false) {
            if (animator == null) return;
            if (movement.sqrMagnitude > 0.001f) facing = movement;
            animator.SetFloat(MoveXId, facing.x);
            animator.SetFloat(MoveYId, facing.y);
            animator.SetBool(IsMovingId, isMoving);
            animator.speed = sprinting && isMoving ? sprintAnimationMultiplier : 1f;
        }

        private bool CanMoveTo(Vector2 position) {
            if (!game.World.IsWalkable(position)) return false;
            if (!game.World.IsWalkable(position + Vector2.right * collisionRadius)) return false;
            if (!game.World.IsWalkable(position + Vector2.left * collisionRadius)) return false;
            if (!game.World.IsWalkable(position + Vector2.up * collisionRadius)) return false;
            if (!game.World.IsWalkable(position + Vector2.down * collisionRadius)) return false;
            return true;
        }

        private void ReadActions() {
            if (Input.GetKeyDown(KeyCode.E)) game.InteractNearest(transform.position);
            if (Input.GetKeyDown(KeyCode.P)) game.TogglePlantingMode();
            if (Input.GetKeyDown(KeyCode.F1)) game.ToggleDebugView();

            for (int i = 0; i < PlantasonGame.HotbarSize; i++) {
                KeyCode key = (KeyCode)((int)KeyCode.Alpha1 + i);
                if (Input.GetKeyDown(key)) game.SelectHotbarSlot(i);
            }

            if (game.PlantingMode && !IsPointerOverUi() && Input.GetMouseButtonDown(0)) {
                if (Camera.main == null) return;
                Vector3 point = Camera.main.ScreenToWorldPoint(Input.mousePosition);
                game.TryPlantAt(game.World.WorldToCell(point));
            }

            if (game.PlantingMode && !IsPointerOverUi() && Input.GetMouseButtonDown(1)) {
                if (Camera.main == null) return;
                Vector3 point = Camera.main.ScreenToWorldPoint(Input.mousePosition);
                game.RemoveGardenPlant(game.World.WorldToCell(point));
            }
        }

        private void UpdateSorting() {
            if (!playerRenderer) {
                return;
            }

            playerRenderer.sortingOrder = 20 - Mathf.RoundToInt(transform.position.y * 10f);

            if (shadowRenderer) {
                shadowRenderer.sortingOrder = playerRenderer.sortingOrder - 1;
            }
        }

        private bool IsPointerOverUi() {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }
    }
}