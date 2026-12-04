using UnityEngine;

namespace NewPVZ.Game.BoardInput
{
    public class Input_Planting : InputItem
    {
        public Card theCardOnMouse;
        public RectTransform thePreviewFollowMouse;
        public GameObject thePreviewOnWorld;
        private PlacementPreview preview;

        public override InputType InputType => InputType.Planting;

        public override bool Check(object obj)
        {
            return obj is Card card && card != null && !card.zombieCard && card.CanPick() &&
                   EntityManager.Instance != null && EntityManager.Instance.plantPrefabs.ContainsKey(card.thePlantType);
        }

        public override void OnEnter(object obj)
        {
            theCardOnMouse = obj as Card;
            if (theCardOnMouse == null) return;

            theCardOnMouse.selected = true;
            theCardOnMouse.RefreshDisplay();
            GameAPP.audioManager?.PlaySound(SoundType.SeedLift, 0.5f);
            CreatePreview(theCardOnMouse.thePlantType);
        }

        private void CreatePreview(PlantType plantType)
        {
            if (EntityManager.Instance == null) return;
            EntityManager.Instance.plantPreviews.TryGetValue(plantType, out Sprite sprite);
            EntityManager.Instance.plantPrefabs.TryGetValue(plantType, out GameObject prefab);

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

        public override void MouseRightDown(BoardInput boardInput)
        {
            GameAPP.audioManager?.PlaySound(SoundType.Tap2, 0.5f);
            boardInput?.ChangeInputType(InputType.None);
        }

        internal void PlaceAtScreenPoint(BoardInput boardInput, Vector2 screenPosition)
        {
            if (preview == null || theCardOnMouse == null || EntityManager.Instance == null || boardInput == null)
            {
                boardInput?.ChangeInputType(InputType.None);
                return;
            }

            Grid grid = preview.GetPlacementGrid(screenPosition);
            if (grid != null)
            {
                PlantEntity planted = EntityManager.Instance.CreatePlant(boardInput.board, theCardOnMouse.thePlantType, grid.theColumn, grid.theRow);
                if (planted != null)
                {
                    if (theCardOnMouse.theStatus == CardStatus.InSeedBank)
                        theCardOnMouse.CD = theCardOnMouse.maxCD;
                    boardInput.board?.UseSun(theCardOnMouse.cost);
                    if (theCardOnMouse.theStatus == CardStatus.OnConveyor)
                        theCardOnMouse.inGameUI?.OnCardUsedInConveyBelt(theCardOnMouse);
                    boardInput.ChangeInputType(InputType.None);
                }
            }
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
