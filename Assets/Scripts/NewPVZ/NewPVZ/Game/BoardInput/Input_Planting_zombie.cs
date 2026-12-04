using UnityEngine;

namespace NewPVZ.Game.BoardInput
{
    public class Input_Planting_zombie : InputItem
    {
        public Card theCardOnMouse;
        public RectTransform thePreviewFollowMouse;
        public GameObject thePreviewOnWorld;
        private PlacementPreview preview;

        public override InputType InputType => InputType.Planting_zombie;

        public override bool Check(object obj)
        {
            return obj is Card card && card != null && card.zombieCard && card.CanPick() &&
                   EntityManager.Instance != null && EntityManager.Instance.zombiePrefabs.ContainsKey(card.theZombieType);
        }

        public override void OnEnter(object obj)
        {
            theCardOnMouse = obj as Card;
            if (theCardOnMouse == null) return;

            theCardOnMouse.selected = true;
            theCardOnMouse.RefreshDisplay();
            GameAPP.audioManager?.PlaySound(SoundType.SeedLift, 0.5f);
            CreatePreview(theCardOnMouse.theZombieType);
        }

        private void CreatePreview(ZombieType zombieType)
        {
            if (EntityManager.Instance == null) return;
            EntityManager.Instance.zombiePreviews.TryGetValue(zombieType, out Sprite sprite);
            EntityManager.Instance.zombiePrefabs.TryGetValue(zombieType, out GameObject prefab);

            preview = new PlacementPreview(theCardOnMouse, sprite, prefab);
            thePreviewFollowMouse = preview.FollowMouse;
            thePreviewOnWorld = preview.OnWorld;
            preview.OnUpdate(InputManager.GetPointerScreenPosition());
        }

        public override void OnUpdate()
        {
            preview?.OnUpdate(InputManager.GetPointerScreenPosition());
        }

        public override void MouseLeftDown(BoardInput boardInput)
        {
            PlaceAtScreenPoint(boardInput, InputManager.GetPointerScreenPosition());
        }

        internal void PlaceAtScreenPoint(BoardInput boardInput, Vector2 screenPosition)
        {
            if (preview == null || theCardOnMouse == null || EntityManager.Instance == null || boardInput == null)
            {
                boardInput?.ChangeInputType(InputType.None);
                return;
            }

            Grid grid = preview.GetPlacementGrid(screenPosition);
            if (grid != null && grid.CanPlace(theCardOnMouse.theZombieType))
            {
                ZombieEntity spawned = EntityManager.Instance.CreateZombie(boardInput.board, theCardOnMouse.theZombieType, grid.theColumn, grid.theRow);
                if (spawned != null)
                {
                    if (theCardOnMouse.theStatus == CardStatus.InSeedBank)
                        theCardOnMouse.CD = theCardOnMouse.maxCD;
                    boardInput.board?.UseSun(theCardOnMouse.cost);
                    boardInput.ChangeInputType(InputType.None);
                }
            }
        }

        public override void MouseRightDown(BoardInput boardInput)
        {
            GameAPP.audioManager?.PlaySound(SoundType.Tap2, 0.5f);
            boardInput?.ChangeInputType(InputType.None);
        }

        public override void OnExit()
        {
            preview?.Dispose();
            preview = null;
            thePreviewFollowMouse = null;
            thePreviewOnWorld = null;
            if (theCardOnMouse != null)
            {
                theCardOnMouse.selected = false;
                theCardOnMouse.RefreshDisplay();
                theCardOnMouse = null;
            }
        }
    }
}
