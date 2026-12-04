using UnityEngine;

namespace NewPVZ.Game.BoardInput
{
    public sealed class Input_Glove : Input_Tool
    {
        private PlantEntity grabbedPlant;
        private PlacementPreview preview;
        private bool applyingMove;

        protected override string HeldIconName => "鼠标手套";
        public override InputType InputType => InputType.Glove;
        internal bool HasGrabbedPlant => grabbedPlant != null;

        protected override bool CanTarget(PlantEntity plant)
        {
            if (!base.CanTarget(plant) || EntityManager.Instance == null)
                return false;
            return EntityManager.Instance.CanMovePlant(plant) &&
                   EntityManager.Instance.plantPreviews.ContainsKey(plant.thePlantType);
        }

        protected override void UseOn(BoardInput boardInput, PlantEntity plant)
        {
            if (plant == null || EntityManager.Instance == null || OwnerBoard == null)
                return;

            grabbedPlant = plant;
            grabbedPlant.isBeingGrabbed = true;
            grabbedPlant.Removed += OnGrabbedPlantRemoved;

            EntityManager.Instance.plantPreviews.TryGetValue(grabbedPlant.thePlantType, out Sprite sprite);
            preview = new PlacementPreview(grabbedPlant, sprite);
            PutBackIcon();
            preview.OnUpdate(InputManager.GetPointerScreenPosition());
            GameAPP.audioManager?.PlaySound(SoundType.SeedLift, 0.5f);
        }

        internal override void UpdatePointer(Vector2 screenPosition)
        {
            if (grabbedPlant != null)
            {
                if (preview != null)
                    preview.OnUpdate(screenPosition);
                return;
            }
            base.UpdatePointer(screenPosition);
        }

        public override void MouseLeftDown(BoardInput boardInput)
        {
            Vector2 screenPosition = InputManager.GetPointerScreenPosition();
            // The tool button handles toggling the glove off through its pointer event.
            if (!IsOverUI(screenPosition))
                ClickAt(boardInput, screenPosition);
        }

        internal override void ClickAt(BoardInput boardInput, Vector2 screenPosition)
        {
            if (grabbedPlant == null)
            {
                base.ClickAt(boardInput, screenPosition);
                return;
            }

            if (IsOverUI(screenPosition) || preview == null || EntityManager.Instance == null)
            {
                boardInput?.ChangeInputType(InputType.None);
                return;
            }

            Grid targetGrid = preview.GetPlacementGrid(screenPosition);
            if (targetGrid != null && !applyingMove)
            {
                applyingMove = true;
                grabbedPlant.isBeingGrabbed = false;
                PlantEntity moved = EntityManager.Instance.MovePlant(grabbedPlant, targetGrid.theColumn, targetGrid.theRow);
                applyingMove = false;
                if (moved != null)
                {
                    Tool?.StartCooldown();
                    boardInput?.ChangeInputType(InputType.None);
                }
                else
                {
                    grabbedPlant.isBeingGrabbed = true;
                }
            }
        }

        private void OnGrabbedPlantRemoved(PlantEntity plant)
        {
            if (plant == grabbedPlant && !applyingMove)
                OwnerBoard?.boardInput?.ChangeInputType(InputType.None);
        }

        public override void OnExit()
        {
            if (grabbedPlant != null)
            {
                grabbedPlant.Removed -= OnGrabbedPlantRemoved;
                if (!applyingMove)
                    grabbedPlant.isBeingGrabbed = false;
                grabbedPlant = null;
            }
            preview?.Dispose();
            preview = null;
            base.OnExit();
        }
    }
}
