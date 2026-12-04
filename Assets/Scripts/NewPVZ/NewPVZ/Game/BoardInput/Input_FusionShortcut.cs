using UnityEngine;

namespace NewPVZ.Game.BoardInput
{
    internal sealed class Input_FusionShortcut : InputItem
    {
        private PlacementPreview preview;
        internal FusionShortcut Shortcut { get; private set; }

        public override InputType InputType => InputType.FusionShortcut;

        public override bool Check(object obj)
        {
            return obj is FusionShortcut sc && sc.CanPick();
        }

        public override void OnEnter(object obj)
        {
            Shortcut = obj as FusionShortcut;
            if (Shortcut == null || EntityManager.Instance == null) return;

            EntityManager.Instance.plantPreviews.TryGetValue(Shortcut.Result, out Sprite sprite);
            EntityManager.Instance.plantPrefabs.TryGetValue(Shortcut.Result, out GameObject prefab);

            preview = new PlacementPreview(Shortcut, sprite, prefab);
            preview.OnUpdate(InputManager.GetPointerScreenPosition());
            GameAPP.audioManager?.PlaySound(SoundType.SeedLift, 0.5f);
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
            if (preview == null || Shortcut == null || EntityManager.Instance == null || boardInput == null)
            {
                boardInput?.ChangeInputType(InputType.None);
                return;
            }

            Grid grid = preview.GetPlacementGrid(screenPosition);
            if (grid != null && Shortcut.CanPlantOn(grid))
            {
                PlantEntity planted = EntityManager.Instance.CreatePlant(boardInput.board, Shortcut.Result, grid.theColumn, grid.theRow);
                if (planted != null)
                {
                    Shortcut.Consume();
                    boardInput.board?.UseSun(Shortcut.Cost);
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
            Shortcut = null;
        }
    }
}
